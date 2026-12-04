using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>Building footprint on the ground plane (x, z).</summary>
    public readonly struct Footprint
    {
        public readonly Vector2 Center;
        public readonly Vector2 Size;

        public Footprint(Vector2 center, Vector2 size)
        {
            Center = center;
            Size = size;
        }

        public static Footprint Of(Vector3 pos, Vector3 size) => new Footprint(new Vector2(pos.x, pos.z), new Vector2(size.x, size.z));

        public Rect ToRect() => new Rect(Center - Size * 0.5f, Size);

        /// <summary>Distance between the two rectangles' edges; 0 when they touch or overlap.</summary>
        public float EdgeDistance(Footprint o)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(Center.x - o.Center.x) - (Size.x + o.Size.x) * 0.5f);
            float dz = Mathf.Max(0f, Mathf.Abs(Center.y - o.Center.y) - (Size.y + o.Size.y) * 0.5f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }

    public enum PlacementResult { Ok, OutOfMap, TooFar, Overlap, Blocked, NoHq, Busy, MissingRequirement, NoMoney }

    public static class PlacementRules
    {
        /// <summary>New buildings must be within this distance of an own building's edge.</summary>
        public const float BuildRadius = 10f;
        /// <summary>Minimum gap between buildings. Narrower than any unit, so paths go around a block of buildings, not between them.</summary>
        public const float MinGap = 0.5f;

        public static PlacementResult Check(Footprint f, Rect map, IReadOnlyList<Footprint> ownBuildings, IReadOnlyList<Footprint> allBuildings)
        {
            var r = f.ToRect();
            if (r.xMin < map.xMin || r.yMin < map.yMin || r.xMax > map.xMax || r.yMax > map.yMax) return PlacementResult.OutOfMap;
            for (int i = 0; i < allBuildings.Count; i++)
                if (f.EdgeDistance(allBuildings[i]) < MinGap) return PlacementResult.Overlap;
            for (int i = 0; i < ownBuildings.Count; i++)
                if (f.EdgeDistance(ownBuildings[i]) <= BuildRadius) return PlacementResult.Ok;
            return PlacementResult.TooFar;
        }
    }
}
