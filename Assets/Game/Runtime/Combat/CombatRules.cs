using UnityEngine;

namespace Game
{
    /// <summary>Shared combat data. The scene sets Table at startup.</summary>
    public static class CombatRules
    {
        static DamageTable table;

        public static DamageTable Table
        {
            get
            {
                if (table == null)
                {
                    table = ScriptableObject.CreateInstance<DamageTable>();
                    for (int i = 0; i < table.values.Length; i++) table.values[i] = 1f;
                    Debug.LogWarning("CombatRules.Table not set; using all-1.0 multipliers");
                }
                return table;
            }
            set => table = value;
        }
    }
}
