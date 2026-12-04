using UnityEngine;

namespace Game.Tests
{
    /// <summary>Builds throwaway unit definitions and units for play mode tests.</summary>
    public static class TestUnits
    {
        public static UnitDef Def(string id = "test", bool air = false, float hp = 100, float speed = 4f, WeaponDef weapon = null)
        {
            var d = ScriptableObject.CreateInstance<UnitDef>();
            d.id = id; d.maxHp = hp; d.isAir = air; d.flyHeight = air ? 8 : 0; d.speed = speed;
            d.size = new Vector3(0.5f, 0.9f, 0.5f); d.shape = air ? PlaceholderShape.Box : PlaceholderShape.Capsule;
            d.armor = air ? ArmorType.Air : ArmorType.Infantry; d.weapon = weapon; d.sightRange = 10;
            return d;
        }

        public static Unit Spawn(UnitDef def, int team, Vector3 pos)
        {
            var go = new GameObject($"{def.id}-{team}");
            go.transform.position = pos;
            var u = go.AddComponent<Unit>();
            u.Init(def, team);
            return u;
        }

        public static void ClearAll()
        {
            foreach (var u in Object.FindObjectsByType<Unit>(FindObjectsSortMode.None)) Object.Destroy(u.gameObject);
        }
    }
}
