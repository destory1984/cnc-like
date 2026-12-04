using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Creates the initial balance data. Existing assets are never overwritten,
    /// so hand tuning in the editor survives a rerun.
    /// </summary>
    public static class DefaultDataBuilder
    {
        public const string DataDir = "Assets/Game/Data";
        public const string UnitsDir = DataDir + "/Units";
        public const string WeaponsDir = DataDir + "/Weapons";
        public const string TablePath = DataDir + "/DamageTable.asset";
        public const string FeedbackPath = DataDir + "/FeedbackConfig.asset";

        public static void Build()
        {
            EnsureFolder("Assets/Game", "Data");
            EnsureFolder(DataDir, "Units");
            EnsureFolder(DataDir, "Weapons");

            BuildTable();
            if (AssetDatabase.LoadAssetAtPath<FeedbackConfig>(FeedbackPath) == null)
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<FeedbackConfig>(), FeedbackPath);

            var rifleGun = W("rifle_gun", 8, DamageType.Bullet, 7, 0, 0.5f, true, true, 0, 0, ImpactSize.Small);
            var atLauncher = W("at_launcher", 40, DamageType.AntiTank, 8, 0, 1.8f, true, false, 0, 25, ImpactSize.Medium);
            var tankCannon = W("tank_cannon", 60, DamageType.Cannon, 9, 0, 1.6f, true, false, 0, 40, ImpactSize.Medium);
            var heliMissile = W("heli_missile", 50, DamageType.AntiTank, 8, 0, 1.2f, true, false, 0, 30, ImpactSize.Medium);
            var artyShell = W("arty_shell", 80, DamageType.Artillery, 30, 8, 5.0f, true, false, 3, 20, ImpactSize.Large);
            var aaGun = W("aa_gun", 30, DamageType.AntiAir, 12, 0, 0.6f, false, true, 0, 0, ImpactSize.Small);

            U("rifle", "Rifle Infantry", 100, 100, ArmorType.Infantry, 3.5f, 9, false, 0, rifleGun,
                PlaceholderShape.Capsule, new Vector3(0.5f, 0.9f, 0.5f), ImpactSize.Small);
            U("at_inf", "AT Infantry", 200, 100, ArmorType.Infantry, 3.0f, 9, false, 0, atLauncher,
                PlaceholderShape.Capsule, new Vector3(0.55f, 0.9f, 0.55f), ImpactSize.Small);
            U("tank", "Main Battle Tank", 700, 600, ArmorType.HeavyVehicle, 5.0f, 10, false, 0, tankCannon,
                PlaceholderShape.Box, new Vector3(2.2f, 1.1f, 3.2f), ImpactSize.Medium);
            U("heli", "Attack Helicopter", 1000, 350, ArmorType.Air, 9.0f, 12, true, 8, heliMissile,
                PlaceholderShape.Box, new Vector3(1.4f, 1.0f, 3.4f), ImpactSize.Medium);
            U("arty", "Self-Propelled Artillery", 900, 250, ArmorType.LightVehicle, 3.5f, 7, false, 0, artyShell,
                PlaceholderShape.Box, new Vector3(2.2f, 1.3f, 3.6f), ImpactSize.Medium);
            U("drone", "Recon Drone", 400, 60, ArmorType.Air, 8.0f, 18, true, 6, null,
                PlaceholderShape.Sphere, new Vector3(0.8f, 0.3f, 0.8f), ImpactSize.Small);
            U("aa", "AA Vehicle", 600, 350, ArmorType.LightVehicle, 5.0f, 12, false, 0, aaGun,
                PlaceholderShape.Cylinder, new Vector3(2.0f, 0.8f, 2.0f), ImpactSize.Medium);

            AssetDatabase.SaveAssets();
            Debug.Log("DefaultDataBuilder: done");
        }

        static void BuildTable()
        {
            if (AssetDatabase.LoadAssetAtPath<DamageTable>(TablePath) != null) return;
            var t = ScriptableObject.CreateInstance<DamageTable>();
            // Columns: Infantry, LightVehicle, HeavyVehicle, Air, Building
            Row(t, DamageType.Bullet, 1.0f, 0.4f, 0.1f, 0.5f, 0.1f);
            Row(t, DamageType.AntiTank, 0.3f, 1.2f, 1.5f, 0.0f, 0.6f);
            Row(t, DamageType.Cannon, 1.0f, 1.0f, 0.8f, 0.0f, 0.8f);
            Row(t, DamageType.Artillery, 1.2f, 1.0f, 0.5f, 0.0f, 1.0f);
            Row(t, DamageType.AntiAir, 0.2f, 0.2f, 0.1f, 1.5f, 0.1f);
            Row(t, DamageType.Explosive, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f);
            AssetDatabase.CreateAsset(t, TablePath);
        }

        static void Row(DamageTable t, DamageType d, params float[] cols)
        {
            for (int a = 0; a < cols.Length; a++) t.Set(d, (ArmorType)a, cols[a]);
        }

        static WeaponDef W(string id, float dmg, DamageType type, float range, float minRange, float cooldown,
            bool ground, bool air, float splash, float projectileSpeed, ImpactSize impact)
        {
            string path = $"{WeaponsDir}/{id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<WeaponDef>(path);
            if (existing != null) return existing;
            var w = ScriptableObject.CreateInstance<WeaponDef>();
            w.id = id; w.damage = dmg; w.damageType = type; w.range = range; w.minRange = minRange;
            w.cooldown = cooldown; w.canHitGround = ground; w.canHitAir = air; w.splashRadius = splash;
            w.projectileSpeed = projectileSpeed; w.impactSize = impact;
            AssetDatabase.CreateAsset(w, path);
            return w;
        }

        static void U(string id, string name, int cost, float hp, ArmorType armor, float speed, float sight,
            bool isAir, float flyHeight, WeaponDef weapon, PlaceholderShape shape, Vector3 size, ImpactSize death)
        {
            string path = $"{UnitsDir}/{id}.asset";
            if (AssetDatabase.LoadAssetAtPath<UnitDef>(path) != null) return;
            var u = ScriptableObject.CreateInstance<UnitDef>();
            u.id = id; u.displayName = name; u.cost = cost; u.maxHp = hp; u.armor = armor; u.speed = speed;
            u.sightRange = sight; u.isAir = isAir; u.flyHeight = flyHeight; u.weapon = weapon;
            u.shape = shape; u.size = size; u.deathSize = death;
            AssetDatabase.CreateAsset(u, path);
        }

        static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}")) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
