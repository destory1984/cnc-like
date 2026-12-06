using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>Judges one rendered frame of the built game: broken shaders show magenta, a dead camera a flat picture.</summary>
    public static class ShotCheck
    {
        /// <summary>The colour Unity draws for a shader it cannot use.</summary>
        public static readonly Color32 Magenta = new Color32(255, 0, 255, 255);
        /// <summary>More magenta than this share of the screen is a broken shader, not a real colour.</summary>
        const float MaxMagentaShare = 0.01f;
        /// <summary>A drawn map, even dark under fog, has at least this many colours (5 bits a channel).</summary>
        const int MinColours = 16;

        /// <summary>Null when the picture looks drawn; otherwise a short reason.</summary>
        public static string Judge(Color32[] pixels)
        {
            if (pixels == null || pixels.Length == 0) return "no pixels";
            int magenta = 0;
            var colours = new HashSet<int>();
            foreach (var p in pixels)
            {
                if (p.r >= 200 && p.b >= 200 && p.g <= 60) magenta++;
                if (colours.Count < MinColours) colours.Add((p.r >> 3) << 10 | (p.g >> 3) << 5 | (p.b >> 3));
            }
            float share = magenta / (float)pixels.Length;
            if (share > MaxMagentaShare) return $"magenta (broken shader) {share * 100f:0.0}%";
            if (colours.Count < MinColours) return $"flat picture ({colours.Count} colours)";
            return null;
        }
    }
}
