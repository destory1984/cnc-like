using System;
using UnityEngine;

namespace Game
{
    /// <summary>Runs the mine-and-deliver loop. A manual move order pauses it until told to harvest again.</summary>
    [RequireComponent(typeof(Unit))]
    public class Harvester : MonoBehaviour
    {
        const float ArriveField = 3.2f;
        const float ArriveRefinery = 2.6f;
        const float StandOff = 1.8f;

        /// <summary>Raised on every delivery: team, credits added, refinery position.</summary>
        public static event Action<int, int, Vector3> Delivered;

        public HarvestState State { get; private set; } = HarvestState.Idle;
        public float Load { get; private set; }

        Unit unit;
        HarvesterDef def;
        MineralField field;
        Building refinery;
        bool active = true;
        float unloadLeft;
        Vector3 lastDest = new Vector3(float.NaN, 0, 0);

        void Awake() => unit = GetComponent<Unit>();

        public void OrderHarvest(MineralField f)
        {
            active = true;
            field = f;
            State = HarvestState.ToField;
            lastDest = new Vector3(float.NaN, 0, 0);
        }

        public void StopHarvesting()
        {
            active = false;
            State = HarvestState.Idle;
            lastDest = new Vector3(float.NaN, 0, 0);
        }

        void Update()
        {
            if (unit.Def == null || unit.Health.IsDead || !active) return;
            if (def == null) def = (HarvesterDef)unit.Def;

            // Keep mining the current patch until it is empty; only then look for a mineable one.
            if (field == null || field.Amount <= 0f || (State != HarvestState.Mining && !field.IsMineable)) field = NearestField();
            refinery = NearestRefinery();

            bool atField = field != null && Flat(field.transform.position) <= ArriveField;
            bool atRefinery = refinery != null && Flat(refinery.ExitPoint) <= ArriveRefinery;
            bool unloadDone = State == HarvestState.Unloading && unloadLeft <= 0f;

            var next = HarvesterLogic.Next(State, Load, def.capacity, field != null, atField, refinery != null, atRefinery, unloadDone);
            if (next != State)
            {
                if (next == HarvestState.Unloading) unloadLeft = def.unloadSeconds;
                State = next;
            }
            Act();
        }

        void Act()
        {
            switch (State)
            {
                case HarvestState.ToField:
                    Vector3 away = transform.position - field.transform.position;
                    away.y = 0f;
                    GoTo(field.transform.position + (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back) * StandOff);
                    break;
                case HarvestState.Mining:
                    Halt();
                    float want = Mathf.Min(def.mineRate * Time.deltaTime, def.capacity - Load);
                    float got = field.Take(want);
                    Load += got;
                    // A patch that can no longer fill a scoop is exhausted, even if it regrows a few crumbs.
                    if (got < want * 0.5f) field = null;
                    break;
                case HarvestState.ToRefinery:
                    GoTo(refinery.ExitPoint);
                    break;
                case HarvestState.Unloading:
                    Halt();
                    unloadLeft -= Time.deltaTime;
                    if (unloadLeft <= 0f && Load > 0f)
                    {
                        int credits = Mathf.FloorToInt(Load);
                        TeamState.Get(unit.Team).Wallet.Add(credits);
                        Load = 0f;
                        Delivered?.Invoke(unit.Team, credits, refinery.transform.position);
                    }
                    break;
                default:
                    Halt();
                    break;
            }
        }

        void GoTo(Vector3 dest)
        {
            if (unit.Mover == null) return;
            if (!float.IsNaN(lastDest.x) && (lastDest - dest).sqrMagnitude < 0.25f && unit.Mover.IsMoving) return;
            if (!float.IsNaN(lastDest.x) && (lastDest - dest).sqrMagnitude < 0.25f && Flat(dest) < 1f) return;
            lastDest = dest;
            unit.Mover.MoveTo(dest);
        }

        void Halt()
        {
            if (unit.Mover != null && unit.Mover.IsMoving) unit.Mover.Stop();
            lastDest = new Vector3(float.NaN, 0, 0);
        }

        MineralField NearestField()
        {
            MineralField best = null;
            float bestD = float.MaxValue;
            foreach (var f in MineralField.All)
            {
                if (f == null || !f.IsMineable) continue;
                float d = Flat(f.transform.position);
                if (d < bestD) { bestD = d; best = f; }
            }
            return best;
        }

        Building NearestRefinery()
        {
            Building best = null;
            float bestD = float.MaxValue;
            foreach (var b in TeamState.Get(unit.Team).Buildings)
            {
                if (b == null || !b.IsComplete || b.Def.kind != BuildingKind.Refinery || b.Unit.Health.IsDead) continue;
                float d = Flat(b.ExitPoint);
                if (d < bestD) { bestD = d; best = b; }
            }
            return best;
        }

        float Flat(Vector3 p) => TargetSelector.FlatDistance(transform.position, p);
    }
}
