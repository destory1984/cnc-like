#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>Loads the real balance assets for play mode tests (editor only).</summary>
    public static class TestData
    {
        public static UnitDef Unit(string id)
        {
            var u = AssetDatabase.LoadAssetAtPath<UnitDef>($"Assets/Game/Data/Units/{id}.asset");
            Assert.IsNotNull(u, id);
            return u;
        }

        public static BuildingDef Building(string id)
        {
            var b = AssetDatabase.LoadAssetAtPath<BuildingDef>($"Assets/Game/Data/Buildings/{id}.asset");
            Assert.IsNotNull(b, id);
            return b;
        }

        public static DamageTable Table => AssetDatabase.LoadAssetAtPath<DamageTable>("Assets/Game/Data/DamageTable.asset");
    }
}
#endif
