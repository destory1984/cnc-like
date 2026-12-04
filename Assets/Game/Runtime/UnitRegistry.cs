using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>Living units. A linear scan is fine for the 300-unit target.</summary>
    public static class UnitRegistry
    {
        static readonly List<Unit> Units = new List<Unit>();

        public static IReadOnlyList<Unit> All => Units;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnLoad() => Units.Clear();

        public static void Register(Unit u)
        {
            if (u != null && !Units.Contains(u)) Units.Add(u);
        }

        public static void Unregister(Unit u) => Units.Remove(u);

        /// <summary>Enemies within range measured on the ground plane, so flying units count by map position.</summary>
        public static void EnemiesInRange(int team, Vector3 pos, float range, List<Unit> results)
        {
            results.Clear();
            float r2 = range * range;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u == null || u.Team == team || u.Health.IsDead) continue;
                Vector3 d = u.transform.position - pos;
                if (d.x * d.x + d.z * d.z <= r2) results.Add(u);
            }
        }
    }
}
