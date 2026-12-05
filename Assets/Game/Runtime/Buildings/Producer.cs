using UnityEngine;

namespace Game
{
    /// <summary>Runs a building's production queue and sends finished units to the rally point.</summary>
    [RequireComponent(typeof(Building))]
    public class Producer : MonoBehaviour
    {
        public const float RallyDistance = 4f;

        public ProductionQueue Queue { get; } = new ProductionQueue();
        /// <summary>Raised for every unit a producer finishes.</summary>
        public static event System.Action<Unit> Produced;
        public Vector3 RallyPoint { get; set; }

        Building building;
        TeamState team;

        public void Init(Building b)
        {
            building = b;
            team = TeamState.Get(b.Unit.Team);
            Vector3 dir = b.Def.exitOffset.sqrMagnitude > 0.01f ? b.Def.exitOffset.normalized : Vector3.back;
            RallyPoint = b.ExitPoint + transform.rotation * dir * RallyDistance;
            Queue.Completed += Spawn;
        }

        public bool CanProduce(UnitDef u)
        {
            if (building == null || u == null || building.Def.produces == null) return false;
            foreach (var p in building.Def.produces) if (p == u) return true;
            return false;
        }

        public bool Enqueue(UnitDef u) => CanProduce(u) && Queue.Enqueue(u);

        void Update()
        {
            if (building == null || !building.IsComplete || building.Unit.Health.IsDead) return;
            Queue.Tick(Time.deltaTime, team.Power.SpeedFactor, team.Wallet);
        }

        void Spawn(UnitDef def)
        {
            var u = UnitFactory.Spawn(def, building.Unit.Team, building.ExitPoint);
            if (u.Mover != null) u.Mover.MoveTo(RallyPoint);
            Produced?.Invoke(u);
        }
    }

    /// <summary>Production entry point shared by the player UI and the AI.</summary>
    public static class Production
    {
        /// <summary>Queues at the completed producer of this unit with the shortest queue.</summary>
        public static bool TryQueue(int team, UnitDef u)
        {
            Producer best = null;
            foreach (var b in TeamState.Get(team).Buildings)
            {
                if (b == null || !b.IsComplete) continue;
                var p = b.GetComponent<Producer>();
                if (p == null || !p.CanProduce(u) || p.Queue.Items.Count >= ProductionQueue.MaxItems) continue;
                if (best == null || p.Queue.Items.Count < best.Queue.Items.Count) best = p;
            }
            return best != null && best.Enqueue(u);
        }

        /// <summary>True when a completed building of this team can make the unit.</summary>
        public static bool Available(int team, UnitDef u)
        {
            foreach (var b in TeamState.Get(team).Buildings)
            {
                if (b == null || !b.IsComplete) continue;
                var p = b.GetComponent<Producer>();
                if (p != null && p.CanProduce(u)) return true;
            }
            return false;
        }

        /// <summary>Queued count and the front item's progress (0 if this unit is not at a front).</summary>
        public static (int queued, float progress) Status(int team, UnitDef u)
        {
            int n = 0;
            float progress = 0f;
            foreach (var b in TeamState.Get(team).Buildings)
            {
                var p = b != null ? b.GetComponent<Producer>() : null;
                if (p == null) continue;
                var items = p.Queue.Items;
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] != u) continue;
                    n++;
                    if (i == 0) progress = Mathf.Max(progress, p.Queue.CurrentFraction);
                }
            }
            return (n, progress);
        }

        /// <summary>Cancels the last queued copy of the unit, refunding what was paid.</summary>
        public static bool CancelLast(int team, UnitDef u)
        {
            var state = TeamState.Get(team);
            foreach (var b in state.Buildings)
            {
                var p = b != null ? b.GetComponent<Producer>() : null;
                if (p == null || p.Queue.Items.Count == 0 || p.Queue.Items[p.Queue.Items.Count - 1] != u) continue;
                return p.Queue.CancelLast(state.Wallet);
            }
            return false;
        }
    }
}
