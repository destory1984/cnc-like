using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The AI's eyes and orders. Enemy positions are read only when the team can see them right now;
    /// buildings seen once go into Intel and stay there until the team sees their spot empty.
    /// </summary>
    public partial class AiController
    {
        public AiIntel Intel { get; } = new AiIntel();
        public int Wave { get; private set; }
        public Vector3? ScoutDestination { get; private set; }

        readonly Dictionary<int, Unit> knownUnits = new Dictionary<int, Unit>();
        int homePeak;
        float homeGrewAt;
        readonly Dictionary<int, (int kind, float time)> seenMobiles = new Dictionary<int, (int, float)>();
        readonly HashSet<Unit> attackers = new HashSet<Unit>();
        readonly List<Unit> home = new List<Unit>();
        readonly List<Unit> drones = new List<Unit>();
        readonly List<int> forget = new List<int>();
        readonly List<Unit> one = new List<Unit>(1);
        Unit scout;
        int patrolIndex;

        Vector3 Rally => basePos + TowardCenter * AiTuning.RallyDistance;

        bool Sees(Unit u)
        {
            var fog = FogOfWar.Active;
            return fog != null ? fog.IsUnitVisibleTo(team, u) : Visibility.Current.IsVisibleTo(team, u.transform.position);
        }

        bool SeesSpot(Vector3 p)
        {
            var fog = FogOfWar.Active;
            return fog != null ? fog.IsVisibleTo(team, p) : Visibility.Current.IsVisibleTo(team, p);
        }

        /// <summary>Updates what the AI knows from what its team can see this moment.</summary>
        void Look()
        {
            float now = Clock;
            foreach (var u in UnitRegistry.All)
            {
                if (u == null || u.Team == team || u.Team < 0 || u.Health.IsDead || !Sees(u)) continue;
                int id = u.GetInstanceID();
                if (u.IsBuilding)
                {
                    Intel.SawBuilding(id, u.transform.position, u.Def.id, now);
                    knownUnits[id] = u;
                }
                else if (u.GetComponent<Harvester>() == null)
                {
                    int kind = u.IsAir ? 2 : u.Def.armor == ArmorType.Infantry ? 0 : 1;
                    seenMobiles[id] = (kind, now);
                }
            }

            forget.Clear();
            foreach (var (id, pos) in Intel.Known)
            {
                knownUnits.TryGetValue(id, out var b);
                bool standing = b != null && !b.Health.IsDead;
                if (!standing && SeesSpot(pos)) forget.Add(id);
            }
            foreach (var id in forget) { Intel.SpotSeenEmpty(id); knownUnits.Remove(id); }

            threat = default;
            forget.Clear();
            foreach (var kv in seenMobiles)
            {
                if (now - kv.Value.time > AiTuning.ThreatMemorySeconds) { forget.Add(kv.Key); continue; }
                if (kv.Value.kind == 0) threat.Infantry++;
                else if (kv.Value.kind == 1) threat.Armor++;
                else threat.Air++;
            }
            foreach (var id in forget) seenMobiles.Remove(id);
        }

        void Command()
        {
            Scout();
            home.Clear();
            attackers.RemoveWhere(u => u == null || u.Health.IsDead);
            foreach (var u in army) if (u != scout && !attackers.Contains(u)) home.Add(u);

            Leash();
            Defend();
            Attack();
            Strike();
            GatherHome();
        }

        const float UnreachableMargin = 6f;
        readonly HashSet<Vector2> unreachable = new HashSet<Vector2>();

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }

        void Scout()
        {
            if (scout == null || scout.Health.IsDead)
            {
                scout = null;
                // A new scout starts fresh: the old one's point was not proven unreachable.
                ScoutDestination = null;
                drones.Clear();
                foreach (var u in UnitRegistry.All)
                    if (u != null && u.Team == team && !u.Health.IsDead && u.GetComponent<DroneStrike>() != null) drones.Add(u);
                if (drones.Count > 0) scout = drones[0];
                else foreach (var u in army) if (u.Def.id == "rifle" && !attackers.Contains(u)) { scout = u; break; }
            }
            if (scout == null || scout.Mover == null || scout.Mover.IsMoving) return;
            var fog = FogOfWar.Active;
            if (fog == null) return;
            // Stopped well short of the last point: it cannot be reached (a rock, a cliff). Never send it there again.
            if (ScoutDestination.HasValue && FlatDistance(scout.transform.position, ScoutDestination.Value) > UnreachableMargin)
                unreachable.Add(new Vector2(ScoutDestination.Value.x, ScoutDestination.Value.z));
            var grid = fog.Grid(team);
            var p = scout.transform.position;
            Vector3 dest;
            // The map is mirrored, so the enemy most likely started opposite our base: look there first.
            var c = fog.Map.center;
            var guess = new Vector3(2f * c.x - basePos.x, 0f, 2f * c.y - basePos.z);
            if (Intel.Count == 0 && grid.At(guess) == FogState.Unseen && !unreachable.Contains(new Vector2(guess.x, guess.z))) dest = guess;
            else if (AiScouting.NextPoint(grid, fog.Map, new Vector2(p.x, p.z), unreachable, out var next)) dest = new Vector3(next.x, 0f, next.y);
            else
            {
                // Everything has been seen once: patrol ground nobody is watching, so new buildings get found.
                var patrol = AiScouting.PatrolPoint(grid, fog.Map, patrolIndex++);
                if (!patrol.HasValue) return;
                dest = new Vector3(patrol.Value.x, 0f, patrol.Value.y);
            }
            ScoutDestination = dest;
            one.Clear();
            one.Add(scout);
            CommandController.IssueMove(one, dest);
        }

        void Defend()
        {
            Unit raider = null;
            float best = float.MaxValue;
            foreach (var u in UnitRegistry.All)
            {
                if (u == null || u.Team == team || u.Team < 0 || u.Health.IsDead || !Sees(u)) continue;
                if (!Guarded(u.transform.position, 0f)) continue;
                float d = (u.transform.position - basePos).sqrMagnitude;
                if (d < best) { best = d; raider = u; }
            }
            if (raider == null) return;
            foreach (var u in home)
            {
                var w = u.GetComponent<WeaponController>();
                if (w != null && w.CommandedTarget == null) w.SetCommandedTarget(raider);
            }
        }

        void Attack()
        {
            // Track how long the army at home has gone without growing.
            if (home.Count > homePeak) { homePeak = home.Count; homeGrewAt = Clock; }
            if (AiPlanner.ShouldAttack(Clock, home.Count, Wave, Clock - homeGrewAt) && Intel.Count > 0)
            {
                foreach (var u in home) attackers.Add(u);
                home.Clear();
                Wave++;
                homePeak = 0;
                homeGrewAt = Clock;
            }
            if (attackers.Count == 0) return;
            var lead = Centroid(attackers);
            if (!Intel.TryTarget(lead, out int id, out var pos))
            {
                // Nothing known left: the wave comes home.
                foreach (var u in attackers) home.Add(u);
                attackers.Clear();
                return;
            }
            knownUnits.TryGetValue(id, out var target);
            var list = new List<Unit>(attackers);
            if (target != null && !target.Health.IsDead)
            {
                var escorts = new List<Unit>();
                foreach (var u in list)
                {
                    var w = u.GetComponent<WeaponController>();
                    if (w != null && w.CommandedTarget == null) w.SetCommandedTarget(target);
                    // Anti-air (cannot hit ground) and empty helis refuse the order: they escort the wave instead.
                    if ((w == null || w.CommandedTarget == null) && u.Mover != null && !u.Mover.IsMoving
                        && (u.transform.position - pos).sqrMagnitude > 64f) escorts.Add(u);
                }
                if (escorts.Count > 0) CommandController.IssueMove(escorts, pos);
            }
            else
            {
                // Believed standing but not in sight: go and look.
                list.RemoveAll(u => u.Mover == null || u.Mover.IsMoving);
                if (list.Count > 0) CommandController.IssueMove(list, pos);
            }
        }

        void Strike()
        {
            foreach (var u in UnitRegistry.All)
            {
                if (u == null || u.Team != team || u == scout || u.Health.IsDead) continue;
                var s = u.GetComponent<DroneStrike>();
                if (s == null || s.Active) continue;
                foreach (var e in UnitRegistry.All)
                {
                    if (e == null || e.Team == team || e.Team < 0 || e.Health.IsDead || e.Def.id != "arty" || !Sees(e)) continue;
                    if ((e.transform.position - u.transform.position).sqrMagnitude > AiTuning.DroneStrikeRange * AiTuning.DroneStrikeRange) continue;
                    one.Clear();
                    one.Add(u);
                    CommandController.IssueStrike(one, e, e.transform.position);
                    break;
                }
            }
        }

        void GatherHome()
        {
            var rally = Rally;
            var idle = new List<Unit>();
            foreach (var u in home)
            {
                var w = u.GetComponent<WeaponController>();
                if (w != null && w.CommandedTarget != null) continue;
                if (u.Mover == null || u.Mover.IsMoving) continue;
                if ((u.transform.position - rally).sqrMagnitude > 100f) idle.Add(u);
            }
            if (idle.Count > 0) CommandController.IssueMove(idle, rally);
        }

        /// <summary>Near the base, or near any own building or harvester (plus margin).</summary>
        bool Guarded(Vector3 p, float margin)
        {
            float r = AiTuning.DefendRadius + margin;
            if ((p - basePos).sqrMagnitude < r * r) return true;
            float g = (AiTuning.GuardRadius + margin) * (AiTuning.GuardRadius + margin);
            foreach (var u in UnitRegistry.All)
            {
                if (u == null || u.Team != team || u.Health.IsDead) continue;
                if (!u.IsBuilding && u.GetComponent<Harvester>() == null) continue;
                if ((u.transform.position - p).sqrMagnitude < g) return true;
            }
            return false;
        }

        /// <summary>
        /// Commanded targets are chased by their true position, so a mobile target that slipped out of sight
        /// is dropped; defenders also let go of a raider that left the guarded area.
        /// </summary>
        void Leash()
        {
            foreach (var u in army)
            {
                var w = u.GetComponent<WeaponController>();
                var t = w != null ? w.CommandedTarget : null;
                if (t == null || t.IsBuilding) continue;
                bool defender = !attackers.Contains(u);
                if (!Sees(t) || (defender && !Guarded(t.transform.position, AiTuning.LeashMargin)))
                {
                    w.ClearCommandedTarget();
                    if (u.Mover != null) u.Mover.Stop();
                }
            }
        }

        static Vector3 Centroid(HashSet<Unit> units)
        {
            var c = Vector3.zero;
            foreach (var u in units) c += u.transform.position;
            return units.Count > 0 ? c / units.Count : c;
        }
    }
}
