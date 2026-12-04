using UnityEngine;

namespace Game
{
    /// <summary>Decides when mouse clicks belong to the UI rather than the battlefield.</summary>
    public static class InputGate
    {
        public static bool PlacementActive;
        /// <summary>Width in pixels of the right-hand sidebar; 0 when there is none.</summary>
        public static float SidebarWidth;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            PlacementActive = false;
            SidebarWidth = 0f;
        }

        public static bool OverSidebar(Vector2 mouse) => SidebarWidth > 0f && mouse.x >= Screen.width - SidebarWidth;

        public static bool BlocksWorld(Vector2 mouse) => PlacementActive || OverSidebar(mouse);
    }
}
