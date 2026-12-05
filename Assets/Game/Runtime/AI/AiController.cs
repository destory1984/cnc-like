using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The computer opponent. Ticks once a second; spends money only through Builder and Production,
    /// the same entry points the player's sidebar uses.
    /// </summary>
    public partial class AiController : MonoBehaviour
    {
        public int team = 1;
        public Vector3 basePos;
        public BuildingDef[] buildings;
        public UnitDef[] units;
        /// <summary>Added to the AI's clock (tests use it to skip the opening).</summary>
        public float timeOffset;

        readonly Dictionary<string, BuildingDef> buildingById = new Dictionary<string, BuildingDef>();
        readonly Dictionary<string, UnitDef> unitById = new Dictionary<string, UnitDef>();
        readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        readonly List<Unit> army = new List<Unit>();
        readonly List<Producer> producers = new List<Producer>();

        float startTime;
        float tickLeft;
        AiThreat threat;

        public IReadOnlyList<Unit> Army => army;
        public float Clock => Time.time - startTime + timeOffset;
        TeamState State => TeamState.Get(team);
        Vector3 TowardCenter
        {
            get
            {
                var c = Builder.MapBounds.center;
                var d = new Vector3(c.x, 0f, c.y) - basePos;
                d.y = 0f;
                return d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
            }
        }

        void OnEnable()
        {
            startTime = Time.time;
            buildingById.Clear();
            unitById.Clear();
            if (buildings != null) foreach (var b in buildings) if (b != null) buildingById[b.id] = b;
            if (units != null) foreach (var u in units) if (u != null) unitById[u.id] = u;
        }

        void Update()
        {
            tickLeft -= Time.deltaTime;
            if (tickLeft > 0f) return;
            tickLeft = AiTuning.TickSeconds;
            Tick();
        }

        public void Tick()
        {
            if (buildingById.Count == 0 && unitById.Count == 0) OnEnable();
            var view = View();
            Look();
            Build(view);
            RefreshArmy();
            Produce(view);
            Command();
        }

        AiBaseView View()
        {
            counts.Clear();
            foreach (var b in State.Buildings)
            {
                if (b == null || b.Unit.Health.IsDead) continue;
                counts.TryGetValue(b.Def.id, out int n);
                counts[b.Def.id] = n + 1;
            }
            int harvesters = 0, drones = 0;
            foreach (var u in UnitRegistry.All)
            {
                if (u == null || u.Team != team || u.Health.IsDead) continue;
                if (u.GetComponent<Harvester>() != null) harvesters++;
                if (u.Def.id == "drone") drones++;
            }
            return new AiBaseView
            {
                Credits = State.Wallet.Credits,
                PowerProduced = State.Power.Produced,
                PowerConsumed = State.Power.Consumed,
                Harvesters = harvesters,
                Drones = drones,
                Count = id => counts.TryGetValue(id, out int c) ? c : 0,
            };
        }

        void Build(AiBaseView view)
        {
            var id = AiPlanner.NextBuilding(view);
            if (id == null || !buildingById.TryGetValue(id, out var def)) return;
            def = Prerequisite(def, view);
            if (def == null || Builder.CanStart(team, def) != PlacementResult.Ok) return;
            if (State.Wallet.Credits < def.cost) return; // wait for the money instead of starting a stalled site
            foreach (var spot in AiPlanner.Spots(basePos, TowardCenter))
                if (Builder.TryPlace(team, def, spot, out _)) return;
        }

        /// <summary>The building to start so that def becomes buildable: def itself, a missing requirement, or null while one is rising.</summary>
        BuildingDef Prerequisite(BuildingDef def, AiBaseView view)
        {
            for (int depth = 0; depth < 8 && def != null; depth++)
            {
                BuildingDef missing = null;
                if (def.requires != null)
                    foreach (var r in def.requires)
                        if (r != null && !State.Has(r)) { missing = r; break; }
                if (missing == null) return def;
                if (view.Count(missing.id) > 0) return null; // already rising: wait for it
                def = buildingById.TryGetValue(missing.id, out var known) ? known : missing;
            }
            return null;
        }

        void RefreshArmy()
        {
            army.Clear();
            foreach (var u in UnitRegistry.All)
            {
                if (u == null || u.Team != team || u.IsBuilding || u.Health.IsDead || u.Def.weapon == null) continue;
                if (u.GetComponent<Harvester>() != null) continue;
                army.Add(u);
            }
        }

        void Produce(AiBaseView view)
        {
            producers.Clear();
            int queued = 0;
            foreach (var b in State.Buildings)
            {
                if (b == null || !b.IsComplete || b.Unit.Health.IsDead) continue;
                var p = b.GetComponent<Producer>();
                if (p == null) continue;
                producers.Add(p);
                queued += p.Queue.Items.Count;
            }
            if (producers.Count == 0) return;

            foreach (var p in producers)
                foreach (var item in p.Queue.Items)
                {
                    if (item != null && item.id == "harvester") view.Harvesters++;
                    if (item != null && item.id == "drone") view.Drones++;
                }

            int budget = State.Wallet.Credits;
            int reserve = Reserve(view);
            if (unitById.TryGetValue("harvester", out var truck)) reserve = Mathf.Max(reserve, AiPlanner.HarvesterReserve(view, truck.cost));
            int tries = producers.Count * AiTuning.QueueDepth;
            for (int n = 0; n < tries; n++)
            {
                UnitDef def = null;
                Producer room = null;
                // Walk the mix until a unit fits a producer with queue room.
                for (int k = 0; k < 9 && room == null; k++)
                {
                    var id = AiPlanner.NextUnit(view, threat, army.Count + queued + k);
                    if (id == null || !unitById.TryGetValue(id, out def)) continue;
                    room = RoomFor(def);
                    // No producer can take a harvester now: let the rest of the mix through this tick.
                    if (room == null && id == "harvester") view.Harvesters = int.MaxValue / 4;
                }
                if (room == null) return;
                // Save up for the next core building; harvesters pay for themselves and are exempt.
                int keep = def.id == "harvester" ? 0 : reserve;
                if (budget - def.cost < keep || !room.Enqueue(def)) return;
                budget -= def.cost;
                queued++;
                if (def.id == "harvester") view.Harvesters++;
                if (def.id == "drone") view.Drones++;
            }
        }

        static readonly string[] CoreBuildings = { "power", "refinery", "barracks", "factory", "airfield" };

        /// <summary>Money kept back for the next core building, when it could be started right now.</summary>
        int Reserve(AiBaseView view)
        {
            var id = AiPlanner.NextBuilding(view);
            if (id == null || System.Array.IndexOf(CoreBuildings, id) < 0 || !buildingById.TryGetValue(id, out var def)) return 0;
            def = Prerequisite(def, view);
            if (def == null || Builder.CanStart(team, def) != PlacementResult.Ok) return 0;
            return def.cost;
        }

        Producer RoomFor(UnitDef def)
        {
            foreach (var p in producers)
                if (p.CanProduce(def) && p.Queue.Items.Count < AiTuning.QueueDepth) return p;
            return null;
        }
    }
}
