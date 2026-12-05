using UnityEngine;

namespace Game
{
    /// <summary>Where a scout should look next: the nearest coarse sample of ground the team has never seen.</summary>
    public static class AiScouting
    {
        public static bool NextPoint(FogGrid grid, Rect map, Vector2 from, out Vector2 point)
        {
            point = default;
            float best = float.MaxValue;
            float step = AiTuning.ScoutStep;
            for (float x = map.xMin + step * 0.5f; x < map.xMax; x += step)
            for (float z = map.yMin + step * 0.5f; z < map.yMax; z += step)
            {
                if (grid.At(new Vector3(x, 0f, z)) != FogState.Unseen) continue;
                float d = (new Vector2(x, z) - from).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                point = new Vector2(x, z);
            }
            return best < float.MaxValue;
        }
    }
}
