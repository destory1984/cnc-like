using System.Collections.Generic;

namespace Game
{
    /// <summary>Groups a selection by unit type for the info panel.</summary>
    public static class SelectionSummary
    {
        /// <summary>Most numerous first, ties by display name; nulls are skipped.</summary>
        public static List<(UnitDef def, int count)> Group(IEnumerable<UnitDef> defs)
        {
            var counts = new Dictionary<UnitDef, int>();
            foreach (var d in defs)
            {
                if (d == null) continue;
                counts.TryGetValue(d, out int n);
                counts[d] = n + 1;
            }
            var list = new List<(UnitDef def, int count)>();
            foreach (var kv in counts) list.Add((kv.Key, kv.Value));
            list.Sort((a, b) => a.count != b.count ? b.count.CompareTo(a.count)
                : string.CompareOrdinal(a.def.displayName ?? "", b.def.displayName ?? ""));
            return list;
        }
    }
}
