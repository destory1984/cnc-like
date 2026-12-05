using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>Enemy buildings the AI has seen. Kept until the AI sees their spot empty.</summary>
    public class AiIntel
    {
        struct Entry
        {
            public Vector3 Pos;
            public string DefId;
            public float LastSeen;
        }

        readonly Dictionary<int, Entry> known = new Dictionary<int, Entry>();

        public int Count => known.Count;

        public bool Knows(int id) => known.ContainsKey(id);

        public void SawBuilding(int id, Vector3 pos, string defId, float time) =>
            known[id] = new Entry { Pos = pos, DefId = defId, LastSeen = time };

        public void SpotSeenEmpty(int id) => known.Remove(id);

        public IEnumerable<(int id, Vector3 pos)> Known
        {
            get { foreach (var kv in known) yield return (kv.Key, kv.Value.Pos); }
        }

        public bool TryTarget(Vector3 from, out int id, out Vector3 pos)
        {
            id = 0;
            pos = default;
            float best = float.MaxValue;
            foreach (var kv in known)
            {
                float d = (kv.Value.Pos - from).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                id = kv.Key;
                pos = kv.Value.Pos;
            }
            return best < float.MaxValue;
        }
    }
}
