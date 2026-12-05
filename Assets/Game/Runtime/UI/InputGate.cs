using UnityEngine;

namespace Game
{
    /// <summary>Decides when mouse clicks belong to the UI rather than the battlefield.</summary>
    public static class InputGate
    {
        public static bool PlacementActive;
        /// <summary>A unit order is waiting for a target click (drone strike).</summary>
        public static bool TargetingActive;
        /// <summary>The match has ended; the battlefield and build menu take no more orders.</summary>
        public static bool MatchOver;
        /// <summary>Width in pixels of the right-hand sidebar; 0 when there is none.</summary>
        public static float SidebarWidth;
        static int consumedFrame = -1;

        /// <summary>
        /// Raised when a click mode (placing, aiming) starts or the minimap cancels them; the owner is the starter.
        /// Every other mode cancels itself, so two modes are never active together.
        /// </summary>
        public static event System.Action<object> ModeStarted;

        public static void StartMode(object owner) => ModeStarted?.Invoke(owner);

        /// <summary>A click this frame already went to the UI (for example it ended placing or aiming).</summary>
        public static bool ClickConsumedThisFrame => consumedFrame == Time.frameCount;
        /// <summary>On-screen panels in GUI coordinates (y down); empty when absent.</summary>
        public static Rect MinimapRect, PanelRect;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            PlacementActive = false;
            TargetingActive = false;
            MatchOver = false;
            ModeStarted = null;
            SidebarWidth = 0f;
            consumedFrame = -1;
            MinimapRect = PanelRect = Rect.zero;
        }

        public static bool OverSidebar(Vector2 mouse) => SidebarWidth > 0f && mouse.x >= Screen.width - SidebarWidth;

        /// <summary>The UI used this frame's click (e.g. placing or cancelling a building); the world must ignore it.</summary>
        public static void ConsumeClick() => consumedFrame = Time.frameCount;

        /// <summary>True when the screen-space mouse (y up) is over the minimap or the info panel.</summary>
        public static bool OverPanels(Vector2 mouse)
        {
            var gui = new Vector2(mouse.x, Screen.height - mouse.y);
            return MinimapRect.Contains(gui) || PanelRect.Contains(gui);
        }

        /// <summary>Raycast for mouse clicks on the battlefield; things hidden by the fog are not clickable.</summary>
        public static bool RaycastWorld(Ray ray, out RaycastHit hit) =>
            Physics.Raycast(ray, out hit, 500f, ~(1 << FogPresenter.HiddenLayer), QueryTriggerInteraction.Ignore);

        public static bool BlocksWorld(Vector2 mouse) =>
            MatchOver || PlacementActive || TargetingActive || consumedFrame == Time.frameCount || OverSidebar(mouse) || OverPanels(mouse);
    }
}
