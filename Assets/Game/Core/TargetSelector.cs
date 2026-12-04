using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    public struct TargetCandidate
    {
        public int Id;
        public Vector3 Pos;
        public bool IsAir;
        public float HpFraction;
    }

    public static class TargetSelector
    {
        /// <summary>
        /// Picks a target id, or -1. Only candidates the weapon can hit, inside range and outside
        /// min range (measured on the ground plane). The preferred id wins if valid; otherwise
        /// nearest, ties broken by lower health fraction.
        /// </summary>
        public static int Pick(Vector3 self, WeaponDef w, IReadOnlyList<TargetCandidate> cands, int preferredId)
        {
            int best = -1;
            float bestD = float.MaxValue, bestHp = float.MaxValue;
            for (int i = 0; i < cands.Count; i++)
            {
                var c = cands[i];
                if (!IsValid(self, w, c)) continue;
                if (c.Id == preferredId && preferredId != -1) return c.Id;
                float d = FlatDistance(self, c.Pos);
                if (d < bestD - 1e-4f || (Mathf.Abs(d - bestD) <= 1e-4f && c.HpFraction < bestHp))
                {
                    best = c.Id; bestD = d; bestHp = c.HpFraction;
                }
            }
            return best;
        }

        public static bool IsValid(Vector3 self, WeaponDef w, TargetCandidate c)
        {
            if (!DamageCalc.CanHit(w, c.IsAir)) return false;
            float d = FlatDistance(self, c.Pos);
            return d <= w.range && d >= w.minRange;
        }

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
