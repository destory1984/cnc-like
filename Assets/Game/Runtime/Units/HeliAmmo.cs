using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Limited ammunition for aircraft: when empty, fly to an own airfield that produces this unit,
    /// land on a free spot, reload, take off and go back to where the ammo ran out.
    /// </summary>
    [RequireComponent(typeof(Unit))]
    public class HeliAmmo : MonoBehaviour
    {
        public const float LandHeight = 1.2f;
        const float PadArrive = 0.6f;
        const float SlotSpacing = 2.2f;
        static readonly Vector3[] SlotOffsets =
        {
            Vector3.zero,
            new Vector3(1, 0, 1), new Vector3(-1, 0, 1), new Vector3(1, 0, -1), new Vector3(-1, 0, -1),
        };
        static readonly List<HeliAmmo> All = new List<HeliAmmo>();

        /// <summary>Raised when an aircraft fires its last round.</summary>
        public static event Action<Unit> RanDry;

        public int Ammo { get; private set; }
        public int Max { get; private set; }
        public RearmState State { get; private set; } = RearmState.Ready;
        public bool HasAmmo => Ammo > 0;
        /// <summary>Only a ready aircraft with rounds left fights.</summary>
        public bool CanFire => State == RearmState.Ready && Ammo > 0;

        Unit unit;
        AirMover mover;
        Building pad;
        int slot;
        float reloadLeft;
        Vector3 home;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void Awake()
        {
            unit = GetComponent<Unit>();
            mover = GetComponent<AirMover>();
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            if (Max == 0 && unit.Def != null) Ammo = Max = unit.Def.ammo;
        }

        public void Init(UnitDef def) => Ammo = Max = def.ammo;

        public void Spend()
        {
            if (Ammo <= 0) return;
            Ammo--;
            if (Ammo > 0) return;
            home = transform.position;
            var w = GetComponent<WeaponController>();
            if (w != null) w.ClearCommandedTarget();
            FloatingText.Spawn("Rearming", transform.position + Vector3.up * 2f, new Color(1f, 0.8f, 0.3f));
            RanDry?.Invoke(unit);
        }

        /// <summary>A move order: a ready aircraft just goes; a rearming one comes back there afterwards.</summary>
        public void OrderedMove(Vector3 dest) => home = dest;

        void Update()
        {
            if (unit.Def == null || unit.Health.IsDead || Max <= 0) return;
            if (!PadValid(pad)) pad = State == RearmState.Ready && Ammo > 0 ? null : NearestPad();
            bool hasPad = pad != null;
            var spot = hasPad ? PadSpot() : transform.position;
            bool atPad = hasPad && Flat(transform.position, spot) <= PadArrive;
            float y = transform.position.y;
            bool landed = y <= LandHeight + 0.05f;
            bool airborne = y >= unit.Def.flyHeight - 0.1f;

            var next = RearmLogic.Next(State, Ammo, Max, hasPad, atPad, landed, airborne);
            if (next != State) Enter(next);

            switch (State)
            {
                case RearmState.Returning:
                    if (mover != null) mover.MoveTo(spot);
                    break;
                case RearmState.Rearming:
                    reloadLeft -= Time.deltaTime;
                    if (reloadLeft <= 0f && Ammo < Max)
                    {
                        Ammo++;
                        reloadLeft = unit.Def.rearmSecondsPerShot;
                    }
                    break;
            }
        }

        void Enter(RearmState next)
        {
            var prev = State;
            State = next;
            switch (next)
            {
                case RearmState.Returning:
                    pad = NearestPad(); // the closest airfield now, not the one used last time
                    slot = FreeSlot(pad);
                    break;
                case RearmState.Waiting:
                    pad = null;
                    if (mover != null) mover.Stop();
                    break;
                case RearmState.Landing:
                    if (mover != null) { mover.Stop(); mover.SetAltitude(LandHeight); }
                    break;
                case RearmState.Rearming:
                    reloadLeft = unit.Def.rearmSecondsPerShot;
                    break;
                case RearmState.TakingOff:
                    pad = null;
                    if (mover != null) mover.ResetAltitude();
                    break;
                case RearmState.Ready:
                    if (prev == RearmState.TakingOff && mover != null) mover.MoveTo(home);
                    break;
            }
        }

        Vector3 PadSpot() => pad.transform.position + SlotOffsets[slot % SlotOffsets.Length] * SlotSpacing;

        int FreeSlot(Building p)
        {
            for (int s = 0; s < SlotOffsets.Length; s++)
            {
                bool taken = false;
                foreach (var h in All)
                    if (h != this && h.pad == p && h.slot == s && h.State != RearmState.Ready && h.State != RearmState.Waiting) taken = true;
                if (!taken) return s;
            }
            return 0;
        }

        bool PadValid(Building b) => b != null && b.IsComplete && !b.Unit.Health.IsDead;

        Building NearestPad()
        {
            Building best = null;
            float bestD = float.MaxValue;
            foreach (var b in TeamState.Get(unit.Team).Buildings)
            {
                if (!PadValid(b) || b.Def.produces == null || Array.IndexOf(b.Def.produces, unit.Def) < 0) continue;
                float d = Flat(transform.position, b.transform.position);
                if (d < bestD) { bestD = d; best = b; }
            }
            return best;
        }

        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }
}
