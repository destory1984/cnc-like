using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    public static class FormationPlanner
    {
        /// <summary>
        /// Near-square grid of slots around center. Row 0 is the front (toward facing).
        /// Each row is centered, including a partly filled last row.
        /// </summary>
        public static List<Vector3> Slots(Vector3 center, Vector3 facing, int count, float spacing)
        {
            var result = new List<Vector3>(count);
            if (count <= 0) return result;
            facing.y = 0f;
            if (facing.sqrMagnitude < 1e-6f) facing = Vector3.forward;
            facing.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, facing);

            int cols = Mathf.CeilToInt(Mathf.Sqrt(count));
            int rows = Mathf.CeilToInt(count / (float)cols);
            for (int r = 0; r < rows; r++)
            {
                int inRow = Mathf.Min(cols, count - r * cols);
                float forward = ((rows - 1) * 0.5f - r) * spacing;
                for (int c = 0; c < inRow; c++)
                {
                    float side = (c - (inRow - 1) * 0.5f) * spacing;
                    result.Add(center + facing * forward + right * side);
                }
            }
            return result;
        }
    }
}
