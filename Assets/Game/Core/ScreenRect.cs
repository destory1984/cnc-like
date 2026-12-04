using UnityEngine;

namespace Game
{
    public static class ScreenRect
    {
        /// <summary>Drags shorter than this are treated as clicks.</summary>
        public const float ClickThresholdPx = 4f;

        public static bool IsClick(Vector2 a, Vector2 b) => (b - a).magnitude < ClickThresholdPx;

        public static Rect FromCorners(Vector2 a, Vector2 b) =>
            Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }
}
