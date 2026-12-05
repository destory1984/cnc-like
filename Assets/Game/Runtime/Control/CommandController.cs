using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game
{
    /// <summary>Right-click orders for the current selection.</summary>
    public class CommandController : MonoBehaviour
    {
        public SelectionController selection;
        public Camera cam;

        /// <summary>F unfolds selected mobile HQs (D is taken by camera panning).</summary>
        public const Key DeployKey = Key.F;
        public const float AirSpacing = 3f;
        public const float GroundGap = 0.8f;

        void Awake()
        {
            if (cam == null) cam = Camera.main;
            if (selection == null) selection = FindAnyObjectByType<SelectionController>();
        }

        /// <summary>X arms a strike for the selected drones; the next left click picks the target.</summary>
        public const Key StrikeKey = Key.X;

        bool targeting;

        void OnEnable() => InputGate.ModeStarted += OnModeStarted;

        void OnDisable()
        {
            InputGate.ModeStarted -= OnModeStarted;
            CancelStrikeTargeting();
        }

        void OnModeStarted(object owner)
        {
            if (!ReferenceEquals(owner, this)) CancelStrikeTargeting();
        }

        /// <summary>Enters strike targeting if any selected unit is a drone. Plays a click or a refusal.</summary>
        public bool BeginStrikeTargeting()
        {
            bool any = false;
            if (selection != null)
                foreach (var u in selection.Selection.Items)
                    if (u != null && u.GetComponent<DroneStrike>() != null) any = true;
            UiSound.Play(any ? UiCue.Click : UiCue.Deny);
            if (any) InputGate.StartMode(this);
            targeting = any;
            InputGate.TargetingActive = any;
            return any;
        }

        public void CancelStrikeTargeting()
        {
            if (!targeting) return;
            targeting = false;
            InputGate.TargetingActive = false;
            InputGate.ConsumeClick();
        }

        void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null || cam == null || selection == null || InputGate.MatchOver) return;
            var kb = Keyboard.current;
            if (kb != null && kb[DeployKey].wasPressedThisFrame) DeploySelected();
            if (kb != null && kb[StrikeKey].wasPressedThisFrame) BeginStrikeTargeting();
            if (targeting)
            {
                UpdateTargeting(mouse, kb);
                return;
            }
            if (!mouse.rightButton.wasPressedThisFrame || selection.Selection.Items.Count == 0) return;
            if (InputGate.BlocksWorld(mouse.position.ReadValue())) return;
            if (!InputGate.RaycastWorld(cam.ScreenPointToRay(mouse.position.ReadValue()), out var hit)) return;
            OnRightClick(hit);
        }

        void UpdateTargeting(Mouse mouse, Keyboard kb)
        {
            if (selection.Selection.Items.Count == 0 || mouse.rightButton.wasPressedThisFrame
                || (kb != null && kb.escapeKey.wasPressedThisFrame))
            {
                CancelStrikeTargeting();
                return;
            }
            if (!mouse.leftButton.wasPressedThisFrame) return;
            var mp = mouse.position.ReadValue();
            if (InputGate.OverSidebar(mp) || InputGate.OverPanels(mp)) return;
            if (!InputGate.RaycastWorld(cam.ScreenPointToRay(mp), out var hit)) return;
            var target = TargetFor(hit.collider.GetComponentInParent<Unit>(), selection.LocalTeam);
            var point = target != null ? target.transform.position : hit.point;
            if (IssueStrike(selection.Selection.Items, target, point) == 0)
            {
                UiSound.Play(UiCue.Deny); // e.g. an aircraft: stay in targeting so another target can be picked
                InputGate.ConsumeClick();
                return;
            }
            if (target != null) CommandMarker.ShowAttack(target);
            else CommandMarker.ShowMove(point);
            CancelStrikeTargeting();
        }

        /// <summary>Sends every drone in the list on a strike run; other units ignore it. Returns how many went.</summary>
        public static int IssueStrike(IReadOnlyList<Unit> units, Unit target, Vector3 point)
        {
            int n = 0;
            foreach (var u in units)
            {
                if (u == null || u.Health.IsDead) continue;
                var s = u.GetComponent<DroneStrike>();
                if (s == null || s.Active) continue;
                if (target != null && !DamageCalc.CanHit(u.Def.special, target.IsAir)) continue; // charge cannot reach it
                s.Begin(target, point);
                n++;
            }
            return n;
        }

        void DeploySelected()
        {
            foreach (var u in new List<Unit>(selection.Selection.Items))
            {
                var d = u != null ? u.GetComponent<Deployer>() : null;
                if (d != null) d.TryDeploy();
            }
        }

        /// <summary>The unit a right-click attacks: a living enemy the team can see or remembers; otherwise null (move there).</summary>
        public static Unit TargetFor(Unit hit, int team)
        {
            if (hit == null || hit.Team == team || hit.Health.IsDead) return null;
            var fog = FogOfWar.Active;
            if (fog != null && !fog.IsUnitVisibleTo(team, hit) && !fog.IsRemembered(team, hit)) return null;
            return hit;
        }

        protected virtual void OnRightClick(RaycastHit hit)
        {
            var minerals = hit.collider.GetComponentInParent<MineralField>();
            if (minerals != null && IssueHarvest(selection.Selection.Items, minerals))
            {
                CommandMarker.ShowMove(minerals.transform.position);
                return;
            }
            var target = TargetFor(hit.collider.GetComponentInParent<Unit>(), selection.LocalTeam);
            if (target != null && AnyCanHit(selection.Selection.Items, target))
            {
                IssueAttack(selection.Selection.Items, target);
                CommandMarker.ShowAttack(target);
            }
            else
            {
                IssueMove(selection.Selection.Items, hit.point);
                CommandMarker.ShowMove(hit.point);
            }
        }

        /// <summary>Sends selected harvesters to the patch; other units move next to it. False if none are harvesters.</summary>
        public static bool IssueHarvest(IReadOnlyList<Unit> units, MineralField field)
        {
            bool any = false;
            foreach (var u in units)
            {
                var h = u != null ? u.GetComponent<Harvester>() : null;
                if (h == null) continue;
                h.OrderHarvest(field);
                any = true;
            }
            return any;
        }

        /// <summary>True when at least one unit in the list has a weapon that can hit this target.</summary>
        public static bool AnyCanHit(IReadOnlyList<Unit> units, Unit target)
        {
            if (target == null) return false;
            foreach (var u in units)
            {
                if (u == null || u.Def == null || u.Def.weapon == null || u.Health.IsDead) continue;
                if (DamageCalc.CanHit(u.Def.weapon, target.IsAir)) return true;
            }
            return false;
        }

        /// <summary>Units that can hit the target attack it; the order is ignored by the rest.</summary>
        public static void IssueAttack(IReadOnlyList<Unit> units, Unit target)
        {
            foreach (var u in units)
            {
                if (u == null) continue;
                var w = u.GetComponent<WeaponController>();
                if (w != null) w.SetCommandedTarget(target);
            }
        }

        /// <summary>Moves units to formation slots around dest; ground and air get separate formations.</summary>
        public static void IssueMove(IReadOnlyList<Unit> units, Vector3 dest)
        {
            var ground = new List<Unit>();
            var air = new List<Unit>();
            float maxSize = 0f;
            foreach (var u in units)
            {
                if (u == null || u.Mover == null) continue;
                var w = u.GetComponent<WeaponController>();
                if (w != null) w.ClearCommandedTarget();
                var h = u.GetComponent<Harvester>();
                if (h != null) h.StopHarvesting();
                var ammo = u.GetComponent<HeliAmmo>();
                if (ammo != null)
                {
                    ammo.OrderedMove(dest);
                    // Returning, landing or rearming: finish that first, then go there. A waiting heli has
                    // nowhere to rearm, so the player must still be able to move it.
                    if (ammo.State != RearmState.Ready && ammo.State != RearmState.Waiting) continue;
                }
                if (u.IsAir) air.Add(u);
                else { ground.Add(u); maxSize = Mathf.Max(maxSize, u.Def.size.x, u.Def.size.z); }
            }
            Assign(ground, dest, maxSize + GroundGap);
            Assign(air, dest, AirSpacing);
        }

        static void Assign(List<Unit> group, Vector3 dest, float spacing)
        {
            if (group.Count == 0) return;
            Vector3 avg = Vector3.zero;
            foreach (var u in group) avg += u.transform.position;
            avg /= group.Count;
            var slots = FormationPlanner.Slots(dest, dest - avg, group.Count, spacing);
            var free = new List<Unit>(group);
            foreach (var slot in slots)
            {
                int best = 0;
                float bestD = float.MaxValue;
                for (int i = 0; i < free.Count; i++)
                {
                    float d = (free[i].transform.position - slot).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = i; }
                }
                free[best].Mover.MoveTo(slot);
                free.RemoveAt(best);
            }
        }
    }
}
