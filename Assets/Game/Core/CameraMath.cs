using UnityEngine;

namespace Game
{
    public static class CameraMath
    {
        /// <summary>Clamps a ground focus point (x, z) into the map rect (x, y = world x, z).</summary>
        public static Vector3 ClampFocus(Vector3 focus, Rect mapBounds) =>
            new Vector3(Mathf.Clamp(focus.x, mapBounds.xMin, mapBounds.xMax), focus.y,
                Mathf.Clamp(focus.z, mapBounds.yMin, mapBounds.yMax));

        public static float ClampHeight(float h, float min, float max) => Mathf.Clamp(h, min, max);

        /// <summary>
        /// Direction to scroll when the mouse sits within borderPx of a screen edge.
        /// Mouse origin is bottom-left (Unity convention). Outside the screen gives zero.
        /// </summary>
        public static Vector2 EdgeScrollDir(Vector2 mouse, Vector2 screen, float borderPx)
        {
            if (mouse.x < 0 || mouse.y < 0 || mouse.x > screen.x || mouse.y > screen.y) return Vector2.zero;
            float x = mouse.x <= borderPx ? -1 : mouse.x >= screen.x - borderPx ? 1 : 0;
            float y = mouse.y <= borderPx ? -1 : mouse.y >= screen.y - borderPx ? 1 : 0;
            return new Vector2(x, y);
        }
    }
}
