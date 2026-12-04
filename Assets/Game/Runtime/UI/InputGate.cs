using UnityEngine;

namespace Game
{
    /// <summary>Decides when mouse clicks belong to the UI rather than the battlefield.</summary>
    public static class InputGate
    {
        public static bool PlacementActive;
        /// <summary>Width in pixels of the right-hand sidebar; 0 when there is none.</summary>
        public static float SidebarWidth;
        static int consumedFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            PlacementActive = false;
            SidebarWidth = 0f;
            consumedFrame = -1;
        }

        public static bool OverSidebar(Vector2 mouse) => SidebarWidth > 0f && mouse.x >= Screen.width - SidebarWidth;

        /// <summary>The UI used this frame's click (e.g. placing or cancelling a building); the world must ignore it.</summary>
        public static void ConsumeClick() => consumedFrame = Time.frameCount;

        public static bool BlocksWorld(Vector2 mouse) => PlacementActive || consumedFrame == Time.frameCount || OverSidebar(mouse);
    }
}
