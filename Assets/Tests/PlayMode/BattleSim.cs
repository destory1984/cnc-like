#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Runs a battle between two armies in an open, fogless arena: every unit attacks the nearest enemy
    /// it can hit, and units that can hit nothing walk toward the enemy. Reports the cost each side has left.
    /// </summary>
    public static class BattleSim
    {
        public const float TimeScale = 8f;
        public const float MaxSeconds = 90f;

        public class Result
        {
            public float CostA, CostB, SurvivingA, SurvivingB, Seconds;
            public override string ToString() =>
                $"A {SurvivingA:F0}/{CostA:F0} vs B {SurvivingB:F0}/{CostB:F0} after {Seconds:F0} s";
        }

        public class Options
        {
            /// <summary>Fog of war on: units shoot only what their team sees, as in a match.</summary>
            public bool Fog;
            /// <summary>Side A gets an airfield behind its army, so its helicopters can rearm.</summary>
            public bool AirfieldForA;
            /// <summary>Drones dive on the nearest ground enemy instead of spotting from a distance.</summary>
            public bool DronesStrike;
        }

        public static string[] Army(string id, int credits) =>
            Enumerable.Repeat(id, credits / TestData.Unit(id).cost).ToArray();

        public static string[] Mix(params string[][] parts) => parts.SelectMany(p => p).ToArray();

        /// <param name="gap">Distance between the two army centres.</param>
        public static IEnumerator Run(string[] sideA, string[] sideB, Result result, float gap = 30f, Options opts = null)
        {
            opts = opts ?? new Options();
            options = opts;
            TeamState.ResetAll();
            TestArena.ClearLeftovers();
            CombatRules.Table = TestData.Table;
            Builder.MapBounds = new Rect(-40, -40, 80, 80);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "BattleFloor";
            floor.transform.position = new Vector3(0, -0.5f, 0);
            floor.transform.localScale = new Vector3(80, 1, 80);
            var surface = floor.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.size = new Vector3(80, 4, 80);
            surface.center = new Vector3(0, 1.5f, 0);
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            GameObject fogGo = null;
            if (opts.Fog)
            {
                fogGo = new GameObject("BattleFog");
                fogGo.AddComponent<FogOfWar>().Map = new Rect(-40, -40, 80, 80);
            }
            try
            {
                if (opts.AirfieldForA)
                {
                    BuildingFactory.Spawn(TestData.Building("hq"), 0, new Vector3(-12, 0, -gap * 0.5f - 14), false);
                    BuildingFactory.Spawn(TestData.Building("power"), 0, new Vector3(12, 0, -gap * 0.5f - 14), false);
                    BuildingFactory.Spawn(TestData.Building("airfield"), 0, new Vector3(0, 0, -gap * 0.5f - 14), false);
                }
                var a = Place(sideA, 0, new Vector3(0, 0, -gap * 0.5f));
                var b = Place(sideB, 1, new Vector3(0, 0, gap * 0.5f));
                result.CostA = Cost(a);
                result.CostB = Cost(b);
                yield return null;
                Time.timeScale = TimeScale;
                float t = 0f, orderLeft = 0f;
                while (t < MaxSeconds && Alive(a).Any() && Alive(b).Any())
                {
                    orderLeft -= Time.deltaTime;
                    if (orderLeft <= 0f)
                    {
                        orderLeft = 1f;
                        Order(a, b);
                        Order(b, a);
                    }
                    t += Time.deltaTime;
                    yield return null;
                }
                result.Seconds = t;
                result.SurvivingA = Cost(Alive(a));
                result.SurvivingB = Cost(Alive(b));
            }
            finally
            {
                Time.timeScale = 1f;
                TestUnits.ClearAll();
                Object.Destroy(floor);
                if (fogGo != null) Object.Destroy(fogGo);
                Visibility.Current = new AlwaysVisible();
                TeamState.ResetAll();
            }
            yield return null;
        }

        static List<Unit> Place(string[] ids, int team, Vector3 centre)
        {
            var list = new List<Unit>();
            int cols = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(ids.Length)));
            for (int i = 0; i < ids.Length; i++)
            {
                var off = new Vector3((i % cols - (cols - 1) * 0.5f) * 2.5f, 0, (i / cols) * 2.5f * (team == 0 ? -1 : 1));
                list.Add(UnitFactory.Spawn(TestData.Unit(ids[i]), team, centre + off));
            }
            return list;
        }

        static Options options = new Options();

        static IEnumerable<Unit> Alive(List<Unit> side) => side.Where(u => u != null && !u.Health.IsDead && !u.IsBuilding);

        static float Cost(IEnumerable<Unit> side) => side.Sum(u => (float)u.Def.cost);

        static bool Sees(int team, Unit e) => FogOfWar.Active == null || FogOfWar.Active.IsUnitVisibleTo(team, e);

        /// <summary>
        /// Attack the nearest seen enemy it can hit. Drones either dive on the nearest ground enemy or
        /// hover just outside rifle range to spot; anything else with nothing to hit closes in.
        /// </summary>
        static void Order(List<Unit> mine, List<Unit> theirs)
        {
            var enemies = Alive(theirs).ToList();
            if (enemies.Count == 0) return;
            var centre = enemies.Aggregate(Vector3.zero, (s, e) => s + e.transform.position) / enemies.Count;
            foreach (var u in Alive(mine))
            {
                var strike = u.GetComponent<DroneStrike>();
                if (strike != null && u.Def.weapon == null)
                {
                    if (strike.Active) continue;
                    var near = Nearest(u, enemies, e => !e.IsAir);
                    if (near == null) continue;
                    if (options.DronesStrike) strike.Begin(near, near.transform.position);
                    else
                    {
                        // Spot from just inside our sight, beyond the rifles' reach.
                        var away = u.transform.position - near.transform.position;
                        away.y = 0f;
                        if (away.sqrMagnitude < 0.01f) away = Vector3.back;
                        u.Mover.MoveTo(near.transform.position + away.normalized * (u.Def.sightRange - 4f));
                    }
                    continue;
                }
                var w = u.GetComponent<WeaponController>();
                if (w != null && w.CommandedTarget != null && !w.CommandedTarget.Health.IsDead) continue;
                Unit best = w != null ? Nearest(u, enemies, e => DamageCalc.CanHit(u.Def.weapon, e.IsAir) && Sees(u.Team, e)) : null;
                if (best != null) w.SetCommandedTarget(best);
                else if (u.Mover != null) u.Mover.MoveTo(centre);
            }
        }

        static Unit Nearest(Unit from, List<Unit> enemies, System.Func<Unit, bool> ok)
        {
            Unit best = null;
            float bestD = float.MaxValue;
            foreach (var e in enemies)
            {
                if (!ok(e)) continue;
                float d = TargetSelector.FlatDistance(from.transform.position, e.transform.position);
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }
    }
}
#endif
