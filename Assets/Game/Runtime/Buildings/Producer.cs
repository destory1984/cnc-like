using UnityEngine;

namespace Game
{
    /// <summary>Runs a building's production queue and sends finished units to the rally point.</summary>
    [RequireComponent(typeof(Building))]
    public class Producer : MonoBehaviour
    {
        public const float RallyDistance = 4f;

        public ProductionQueue Queue { get; } = new ProductionQueue();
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
    }
}
