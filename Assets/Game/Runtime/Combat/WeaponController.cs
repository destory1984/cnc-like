using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>Picks targets, chases commanded targets into range, and fires.</summary>
    [RequireComponent(typeof(Unit))]
    public class WeaponController : MonoBehaviour
    {
        const float RetargetInterval = 0.2f;
        const float ChaseRepathInterval = 0.5f;
        const float ChaseRangeFactor = 0.9f;
        const float TurnDegreesPerSecond = 360f;

        Unit self;
        WeaponDef weapon;
        float cooldownLeft;
        float retargetLeft;
        float repathLeft;
        readonly List<Unit> enemies = new List<Unit>();
        readonly List<TargetCandidate> cands = new List<TargetCandidate>();

        public Unit CurrentTarget { get; private set; }
        public Unit CommandedTarget { get; private set; }
        public event Action<Unit> Fired;

        HeliAmmo ammo;

        void Awake() => self = GetComponent<Unit>();

        void Start() => ammo = GetComponent<HeliAmmo>();

        WeaponDef Weapon => weapon != null ? weapon : (weapon = self.Def != null ? self.Def.weapon : null);

        public void SetCommandedTarget(Unit t)
        {
            if (t == null || Weapon == null || !DamageCalc.CanHit(Weapon, t.IsAir) || t.Team == self.Team) return;
            if (ammo != null && !ammo.CanFire) return; // empty aircraft keep heading home
            CommandedTarget = t;
            retargetLeft = 0f;
            repathLeft = 0f;
        }

        public void ClearCommandedTarget() => CommandedTarget = null;

        void Update()
        {
            if (Weapon == null || self.Health == null || self.Health.IsDead) return;
            float dt = Time.deltaTime;
            cooldownLeft -= dt;

            // Unity's overloaded == also treats destroyed objects as null.
            if (CommandedTarget == null || CommandedTarget.Health.IsDead) CommandedTarget = null;

            retargetLeft -= dt;
            if (retargetLeft <= 0f)
            {
                retargetLeft = RetargetInterval;
                CurrentTarget = PickTarget();
            }
            if (CurrentTarget == null || CurrentTarget.Health.IsDead) CurrentTarget = null;

            ChaseCommanded(dt);
            FaceTarget(dt);

            if (CurrentTarget != null && cooldownLeft <= 0f && (ammo == null || ammo.CanFire) && InRange(CurrentTarget)
                && Sees(CurrentTarget))
            {
                cooldownLeft = Weapon.cooldown;
                Fired?.Invoke(CurrentTarget);
                Projectile.Launch(Weapon, self.Team, MuzzlePoint, CurrentTarget);
                if (ammo != null) ammo.Spend();
            }
        }

        public Vector3 MuzzlePoint => self.AimPoint + transform.forward * (self.Def.size.z * 0.5f);

        Unit PickTarget()
        {
            UnitRegistry.EnemiesInRange(self.Team, transform.position, Weapon.range + 1f, enemies);
            cands.Clear();
            // Only what the team can see is a candidate, so a hidden enemy never blocks a visible one.
            for (int i = enemies.Count - 1; i >= 0; i--) if (!Sees(enemies[i])) enemies.RemoveAt(i);
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                cands.Add(new TargetCandidate { Id = i, Pos = e.transform.position, IsAir = e.IsAir, HpFraction = e.Health.Fraction });
            }
            int preferred = CommandedTarget != null ? enemies.IndexOf(CommandedTarget) : -1;
            int id = TargetSelector.Pick(transform.position, Weapon, cands, preferred);
            return id >= 0 ? enemies[id] : null;
        }

        /// <summary>Team sight, counting any corner of a building's footprint.</summary>
        bool Sees(Unit t)
        {
            var fog = FogOfWar.Active;
            return fog != null ? fog.IsUnitVisibleTo(self.Team, t) : Visibility.Current.IsVisibleTo(self.Team, t.transform.position);
        }

        bool InRange(Unit t) => TargetSelector.IsValid(transform.position, Weapon,
            new TargetCandidate { Pos = t.transform.position, IsAir = t.IsAir });

        /// <summary>A unit standing still turns toward what it shoots; while moving the mover steers.</summary>
        void FaceTarget(float dt)
        {
            if (CurrentTarget == null || self.IsBuilding || (self.Mover != null && self.Mover.IsMoving)) return;
            var to = CurrentTarget.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), TurnDegreesPerSecond * dt);
        }

        void ChaseCommanded(float dt)
        {
            if (CommandedTarget == null || self.Mover == null) return;
            float d = TargetSelector.FlatDistance(transform.position, CommandedTarget.transform.position);
            if (Weapon.minRange > 0f && d < Weapon.minRange)
            {
                // Too close for an indirect weapon: back off to a firing distance.
                repathLeft -= dt;
                if (repathLeft > 0f) return;
                repathLeft = ChaseRepathInterval;
                Vector3 away = transform.position - CommandedTarget.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = -transform.forward;
                self.Mover.MoveTo(CommandedTarget.transform.position + away.normalized * Weapon.range * 0.8f);
                return;
            }
            if (d <= Weapon.range * ChaseRangeFactor)
            {
                if (self.Mover.IsMoving) self.Mover.Stop();
                return;
            }
            repathLeft -= dt;
            if (repathLeft > 0f) return;
            repathLeft = ChaseRepathInterval;
            Vector3 from = CommandedTarget.transform.position;
            Vector3 dir = transform.position - from;
            dir.y = 0f;
            self.Mover.MoveTo(from + dir.normalized * Weapon.range * 0.8f);
        }
    }
}
