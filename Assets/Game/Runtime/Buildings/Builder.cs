using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>Construction entry point shared by the player UI and the AI.</summary>
    public static class Builder
    {
        public static Rect MapBounds = new Rect(0, 0, 200, 200);

        static readonly List<Footprint> Own = new List<Footprint>();
        static readonly List<Footprint> All = new List<Footprint>();
        static readonly List<Footprint> Solid = new List<Footprint>();
        static readonly Collider[] Hits = new Collider[16];
        /// <summary>Width and depth of the clear pad kept in front of a building's exit (dock, factory door).</summary>
        public const float ExitPadSize = 3f;

        public static int ActiveSites(int team)
        {
            int n = 0;
            foreach (var b in TeamState.Get(team).Buildings) if (b != null && !b.IsComplete) n++;
            return n;
        }

        public static bool HasActiveSite(int team) => ActiveSites(team) > 0;

        /// <summary>Checks that do not depend on the spot: HQ, free site slot, prerequisites.</summary>
        public static PlacementResult CanStart(int team, BuildingDef def)
        {
            var state = TeamState.Get(team);
            int hqs = state.HqCount;
            if (hqs == 0) return PlacementResult.NoHq;
            if (ActiveSites(team) >= hqs) return PlacementResult.Busy;
            if (def.requires != null)
                foreach (var r in def.requires)
                    if (r != null && !state.Has(r)) return PlacementResult.MissingRequirement;
            return PlacementResult.Ok;
        }

        /// <summary>
        /// Full placement check. With previewForLocal, what the local player cannot see is left out,
        /// so the build ghost never gives away a hidden enemy; the real placement still checks everything.
        /// </summary>
        public static PlacementResult CanPlace(int team, BuildingDef def, Vector3 pos, bool previewForLocal = false)
        {
            var start = CanStart(team, def);
            return start != PlacementResult.Ok ? start : CheckFootprint(team, def, pos, needOwnNearby: true, ignore: null, previewForLocal);
        }

        static bool HiddenFromLocal(Unit u, int team) => u != null && u.Team != team && !FogPresenter.ShownToLocal(u);

        /// <summary>The site currently rising for this team, or null.</summary>
        public static Building ActiveSite(int team)
        {
            foreach (var b in TeamState.Get(team).Buildings) if (b != null && !b.IsComplete) return b;
            return null;
        }

        /// <summary>Map, overlap, base-radius (optional) and physical-obstacle checks.</summary>
        public static PlacementResult CheckFootprint(int team, BuildingDef def, Vector3 pos, bool needOwnNearby, Collider ignore, bool previewForLocal = false)
        {
            Own.Clear();
            All.Clear();
            Solid.Clear();
            foreach (var u in UnitRegistry.All)
            {
                if (u == null || !u.IsBuilding) continue;
                if (previewForLocal && HiddenFromLocal(u, team)) continue;
                var fp = Footprint.Of(u.transform.position, u.Def.size);
                All.Add(fp);
                Solid.Add(fp);
                if (u.Team == team) Own.Add(fp);
                // Exit pads count as occupied so nobody walls off a dock or a factory door.
                var b = u.GetComponent<Building>();
                if (b != null && HasExit(b.Def)) All.Add(Pad(b.ExitPoint));
            }
            // Sites still rising are registered with their team too (they are Units already, so covered above).
            var f = Footprint.Of(pos, def.size);
            var result = PlacementRules.Check(f, MapBounds, needOwnNearby ? (IReadOnlyList<Footprint>)Own : new[] { f }, All);
            if (result != PlacementResult.Ok) return result;
            if (HasExit(def))
            {
                var pad = Pad(pos + def.exitOffset);
                foreach (var s in Solid)
                    if (pad.EdgeDistance(s) < PlacementRules.MinGap) return PlacementResult.Overlap;
            }
            return Obstructed(pos, def.size, ignore, previewForLocal ? team : -1) ? PlacementResult.Blocked : PlacementResult.Ok;
        }

        static bool HasExit(BuildingDef d) => d != null && d.exitOffset != Vector3.zero;

        static Footprint Pad(Vector3 exit) => new Footprint(new Vector2(exit.x, exit.z), new Vector2(ExitPadSize, ExitPadSize));

        /// <param name="previewTeam">When 0 or more, units hidden from the local player do not count.</param>
        static bool Obstructed(Vector3 pos, Vector3 size, Collider ignore, int previewTeam)
        {
            Physics.SyncTransforms(); // units may have moved since the last physics step
            var center = new Vector3(pos.x, size.y * 0.5f, pos.z);
            int n = Physics.OverlapBoxNonAlloc(center, size * 0.5f, Hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = Hits[i];
                if (c == ignore) continue;
                if (previewTeam >= 0 && HiddenFromLocal(c.GetComponentInParent<Unit>(), previewTeam)) continue;
                // Minerals on ground never explored are drawn hidden; the ghost must not reveal them either.
                if (previewTeam >= 0 && c.gameObject.layer == FogPresenter.HiddenLayer && c.GetComponentInParent<MineralField>() != null) continue;
                // The ground's top sits at y = 0; anything rising above it is an obstacle.
                if (c.bounds.max.y > 0.1f) return true;
            }
            return false;
        }

        /// <summary>Cancels the team's rising site, refunding what it has paid so far.</summary>
        public static bool CancelSite(int team)
        {
            var site = ActiveSite(team);
            var cs = site != null ? site.GetComponent<ConstructionSite>() : null;
            return cs != null && cs.Cancel();
        }

        public static bool TryPlace(int team, BuildingDef def, Vector3 pos, out Building site)
        {
            site = null;
            if (CanPlace(team, def, pos) != PlacementResult.Ok) return false;
            site = BuildingFactory.Spawn(def, team, pos, underConstruction: true);
            site.gameObject.AddComponent<ConstructionSite>().Init(site);
            return true;
        }
    }
}
