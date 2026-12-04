using System;
using UnityEngine;

namespace Game
{
    /// <summary>Structure shell: registers with its team, adds power once complete, powers down towers.</summary>
    [RequireComponent(typeof(Unit))]
    public class Building : MonoBehaviour
    {
        public Unit Unit { get; private set; }
        public BuildingDef Def { get; private set; }
        public bool IsComplete { get; private set; }
        public event Action<Building> Completed;

        TeamState team;
        WeaponController weapon;
        bool removed;

        public void Init(Unit unit, BuildingDef def)
        {
            Unit = unit;
            Def = def;
            team = TeamState.Get(unit.Team);
            team.Register(this);
            weapon = GetComponent<WeaponController>();
            unit.Health.Died += Remove;
            UpdateWeapon();
        }

        public void Complete()
        {
            if (IsComplete || removed) return;
            IsComplete = true;
            team.Power.Add(Def.power);
            if (Def.freeUnit != null)
                UnitFactory.Spawn(Def.freeUnit, Unit.Team, ExitPoint);
            Completed?.Invoke(this);
        }

        public Vector3 ExitPoint => transform.position + transform.rotation * Def.exitOffset;

        void Update() => UpdateWeapon();

        void UpdateWeapon()
        {
            if (weapon == null) return;
            bool on = IsComplete && !team.Power.IsLow;
            if (weapon.enabled != on) weapon.enabled = on;
        }

        /// <summary>Takes the building off its team (power, registry) at once; safe to call more than once.</summary>
        internal void Remove()
        {
            if (removed) return;
            removed = true;
            if (IsComplete) team.Power.Remove(Def.power);
            team.Unregister(this);
        }

        void OnDestroy() => Remove();
    }
}
