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
        public const string BuildingsDir = DataDir + "/Buildings";

        public static void Build()
        {
            EnsureFolder("Assets/Game", "Data");
            EnsureFolder(DataDir, "Units");
            EnsureFolder(DataDir, "Weapons");
            EnsureFolder(DataDir, "Buildings");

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

            BuildEconomy();
            BuildAir();

            AssetDatabase.SaveAssets();
            Debug.Log("DefaultDataBuilder: done");
        }

        static readonly (string id, float seconds)[] UnitBuildSeconds =
        {
            ("rifle", 4), ("at_inf", 6), ("tank", 12), ("aa", 10), ("arty", 15), ("heli", 15), ("drone", 8),
        };

        static void BuildEconomy()
        {
            // Fill buildSeconds on plan-1 unit assets only while they still hold the default.
            foreach (var (id, seconds) in UnitBuildSeconds)
            {
                var u = Unit(id);
                if (u != null && Mathf.Approximately(u.buildSeconds, 5f)) { u.buildSeconds = seconds; EditorUtility.SetDirty(u); }
            }

            var towerGun = W("tower_gun", 40, DamageType.Cannon, 11, 0, 1.2f, true, false, 0, 40, ImpactSize.Medium);

            var harvester = Make<HarvesterDef>($"{UnitsDir}/harvester.asset", h =>
            {
                SetUnit(h, "harvester", "Harvester", 800, 500, ArmorType.LightVehicle, 4f, 7, null,
                    PlaceholderShape.Box, new Vector3(2f, 1.2f, 3f), ImpactSize.Medium, 12);
                h.capacity = 200; h.mineRate = 25f; h.unloadSeconds = 1f;
            });

            var hq = Make<BuildingDef>($"{BuildingsDir}/hq.asset", b =>
                SetBuilding(b, "hq", "Headquarters", 3000, 2000, 20, 0, new Vector3(6, 3, 6), 12, BuildingKind.HQ));
            var mcv = Make<DeployableDef>($"{UnitsDir}/mcv.asset", m =>
            {
                SetUnit(m, "mcv", "Mobile HQ", 2500, 800, ArmorType.HeavyVehicle, 3f, 8, null,
                    PlaceholderShape.Box, new Vector3(2.4f, 1.6f, 3.6f), ImpactSize.Medium, 20);
                m.deploysTo = hq;
            });

            var power = Make<BuildingDef>($"{BuildingsDir}/power.asset", b =>
            {
                SetBuilding(b, "power", "Power Plant", 300, 600, 100, 8, new Vector3(4, 3, 4), 6, BuildingKind.Generic);
                b.requires = new[] { hq };
            });
            var refinery = Make<BuildingDef>($"{BuildingsDir}/refinery.asset", b =>
            {
                SetBuilding(b, "refinery", "Refinery", 1500, 1000, -30, 15, new Vector3(6, 2.5f, 5), 6, BuildingKind.Refinery);
                b.requires = new[] { power };
                b.freeUnit = harvester;
                b.exitOffset = new Vector3(0, 0, -4.5f);
            });
            var barracks = Make<BuildingDef>($"{BuildingsDir}/barracks.asset", b =>
            {
                SetBuilding(b, "barracks", "Barracks", 400, 700, -20, 10, new Vector3(4, 2.5f, 4), 6, BuildingKind.Producer);
                b.requires = new[] { power };
                b.produces = new[] { Unit("rifle"), Unit("at_inf") };
                b.exitOffset = new Vector3(0, 0, -3.5f);
            });
            var factory = Make<BuildingDef>($"{BuildingsDir}/factory.asset", b =>
            {
                SetBuilding(b, "factory", "War Factory", 1500, 1200, -40, 18, new Vector3(7, 3, 6), 6, BuildingKind.Producer);
                b.requires = new[] { refinery };
                b.produces = new UnitDef[] { Unit("tank"), Unit("aa"), Unit("arty"), harvester, mcv };
                b.exitOffset = new Vector3(0, 0, -5f);
            });
            Make<BuildingDef>($"{BuildingsDir}/airfield.asset", b =>
            {
                SetBuilding(b, "airfield", "Airfield", 1200, 800, -40, 15, new Vector3(6, 1, 6), 6, BuildingKind.Producer);
                b.requires = new[] { factory };
                b.produces = new[] { Unit("heli"), Unit("drone") };
                b.exitOffset = Vector3.zero;
            });
            Make<BuildingDef>($"{BuildingsDir}/tower.asset", b =>
            {
                SetBuilding(b, "tower", "Defense Tower", 600, 900, -25, 10, new Vector3(2, 4, 2), 11, BuildingKind.Defense);
                b.requires = new[] { barracks };
                b.weapon = towerGun;
            });
        }

        static void BuildAir()
        {
            var charge = W("drone_charge", 220, DamageType.AntiTank, 0, 0, 1f, true, false, 3, 0, ImpactSize.Large);
            var heli = Unit("heli");
            if (heli != null && heli.ammo == 0) { heli.ammo = 8; heli.rearmSecondsPerShot = 0.75f; EditorUtility.SetDirty(heli); }
            var drone = Unit("drone");
            if (drone != null && drone.special == null) { drone.special = charge; EditorUtility.SetDirty(drone); }
        }

        static UnitDef Unit(string id) => AssetDatabase.LoadAssetAtPath<UnitDef>($"{UnitsDir}/{id}.asset");

        static T Make<T>(string path, System.Action<T> init) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var a = ScriptableObject.CreateInstance<T>();
            init(a);
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static void SetUnit(UnitDef u, string id, string name, int cost, float hp, ArmorType armor, float speed, float sight,
            WeaponDef weapon, PlaceholderShape shape, Vector3 size, ImpactSize death, float buildSeconds)
        {
            u.id = id; u.displayName = name; u.cost = cost; u.maxHp = hp; u.armor = armor; u.speed = speed;
            u.sightRange = sight; u.weapon = weapon; u.shape = shape; u.size = size; u.deathSize = death;
            u.buildSeconds = buildSeconds;
        }

        static void SetBuilding(BuildingDef b, string id, string name, int cost, float hp, int power, float buildSeconds,
            Vector3 size, float sight, BuildingKind kind)
        {
            SetUnit(b, id, name, cost, hp, ArmorType.Building, 0f, sight, null, PlaceholderShape.Box, size, ImpactSize.Large, buildSeconds);
            b.power = power;
            b.kind = kind;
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
