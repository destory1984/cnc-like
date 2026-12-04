using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Sight for both teams. Repaints each team's grid a few times a second and answers
    /// "can this team see that spot?" for weapons, the UI and (plan 5) the AI.
    /// </summary>
    public class FogOfWar : MonoBehaviour, IVisibilityQuery
    {
        public const float TickSeconds = 0.2f;
        /// <summary>Added to every sight range so cell rounding never hides a target at the edge of sight.</summary>
        public const float SightMargin = 1.5f;
        public const int TeamCount = 2;

        public static FogOfWar Active { get; private set; }

        public Rect Map = new Rect(0, 0, 200, 200);

        public event Action Refreshed;

        FogGrid[] grids;
        readonly HashSet<Unit>[] remembered = { new HashSet<Unit>(), new HashSet<Unit>() };
        float tickLeft;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active = null;

        void OnEnable()
        {
            Active = this;
            Visibility.Current = this;
        }

        void OnDisable()
        {
            if (Active == this) Active = null;
            if (ReferenceEquals(Visibility.Current, this)) Visibility.Current = new AlwaysVisible();
        }

        public FogGrid Grid(int team)
        {
            EnsureGrids();
            return grids[Mathf.Clamp(team, 0, TeamCount - 1)];
        }

        void EnsureGrids()
        {
            if (grids != null && grids[0].Map == Map) return;
            grids = new FogGrid[TeamCount];
            for (int t = 0; t < TeamCount; t++) grids[t] = new FogGrid(Map, FogGrid.DefaultCellSize);
        }

        void Update()
        {
            tickLeft -= Time.deltaTime;
            if (tickLeft > 0f) return;
            tickLeft = TickSeconds;
            Refresh();
        }

        /// <summary>Repaints both teams' sight right now.</summary>
        public void Refresh()
        {
            EnsureGrids();
            foreach (var g in grids) g.BeginTick();
            var all = UnitRegistry.All;
            for (int i = 0; i < all.Count; i++)
            {
                var u = all[i];
                if (u == null || u.Def == null || u.Health.IsDead || u.Team < 0 || u.Team >= TeamCount) continue;
                var p = u.transform.position;
                grids[u.Team].Reveal(new Vector2(p.x, p.z), u.Def.sightRange + SightMargin);
            }
            for (int t = 0; t < TeamCount; t++)
            {
                remembered[t].RemoveWhere(b => b == null);
                for (int i = 0; i < all.Count; i++)
                {
                    var u = all[i];
                    if (u != null && u.IsBuilding && u.Team != t && IsUnitVisibleTo(t, u)) remembered[t].Add(u);
                }
            }
            Refreshed?.Invoke();
        }

        public bool IsVisibleTo(int team, Vector3 pos) => team >= 0 && team < TeamCount && Grid(team).IsVisible(pos);

        /// <summary>Own units always; buildings when any corner or the center of their footprint is in sight.</summary>
        public bool IsUnitVisibleTo(int team, Unit u)
        {
            if (u == null) return false;
            if (u.Team == team) return true;
            var p = u.transform.position;
            if (IsVisibleTo(team, p)) return true;
            if (!u.IsBuilding) return false;
            var h = u.Def.size * 0.5f;
            return IsVisibleTo(team, p + new Vector3(h.x, 0, h.z)) || IsVisibleTo(team, p + new Vector3(-h.x, 0, h.z))
                || IsVisibleTo(team, p + new Vector3(h.x, 0, -h.z)) || IsVisibleTo(team, p + new Vector3(-h.x, 0, -h.z));
        }

        /// <summary>True for an enemy building this team has seen at least once and that still stands.</summary>
        public bool IsRemembered(int team, Unit building) =>
            building != null && team >= 0 && team < TeamCount && remembered[team].Contains(building);
    }
}
