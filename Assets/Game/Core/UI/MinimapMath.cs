using UnityEngine;

namespace Game
{
    /// <summary>Maps the ground plane to the minimap rectangle. GUI coordinates: y grows downward, so north (+z) is up.</summary>
    public static class MinimapMath
    {
        public static Vector2 WorldToMinimap(Vector3 world, Rect map, Rect screenRect)
        {
            float u = Mathf.Clamp01((world.x - map.xMin) / map.width);
            float v = Mathf.Clamp01((world.z - map.yMin) / map.height);
            return new Vector2(screenRect.xMin + u * screenRect.width, screenRect.yMax - v * screenRect.height);
        }

        public static Vector3 MinimapToWorld(Vector2 gui, Rect map, Rect screenRect)
        {
            float u = Mathf.Clamp01((gui.x - screenRect.xMin) / screenRect.width);
            float v = Mathf.Clamp01((screenRect.yMax - gui.y) / screenRect.height);
            return new Vector3(map.xMin + u * map.width, 0f, map.yMin + v * map.height);
        }

        public static bool Contains(Rect screenRect, Vector2 gui) => screenRect.Contains(gui);
    }
}
