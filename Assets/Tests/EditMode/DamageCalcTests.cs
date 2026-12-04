using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class DamageCalcTests
    {
        static DamageTable Table()
        {
            var t = ScriptableObject.CreateInstance<DamageTable>();
            t.values = new float[DamageTable.Size];
            for (int i = 0; i < t.values.Length; i++) t.values[i] = 1f;
            t.Set(DamageType.AntiTank, ArmorType.HeavyVehicle, 1.5f);
            return t;
        }

        static WeaponDef Weapon(float dmg, DamageType type, float cooldown, bool ground = true, bool air = false)
        {
            var w = ScriptableObject.CreateInstance<WeaponDef>();
            w.damage = dmg; w.damageType = type; w.cooldown = cooldown;
            w.canHitGround = ground; w.canHitAir = air;
            return w;
        }

        static UnitDef Unit(WeaponDef w, ArmorType armor, float hp = 100, int cost = 100)
        {
            var u = ScriptableObject.CreateInstance<UnitDef>();
            u.weapon = w; u.armor = armor; u.maxHp = hp; u.cost = cost;
            return u;
        }

        [Test]
        public void PerHit_applies_multiplier() =>
            Assert.AreEqual(60f, DamageCalc.PerHit(Weapon(40, DamageType.AntiTank, 1.8f), ArmorType.HeavyVehicle, Table()), 1e-4);

        [Test]
        public void Dps_is_perhit_over_cooldown() =>
            Assert.AreEqual(37.5f, DamageCalc.Dps(Weapon(60, DamageType.Cannon, 1.6f), ArmorType.Infantry, Table()), 1e-4);

        [Test]
        public void CanHit_respects_air_flags()
        {
            var aa = Weapon(30, DamageType.AntiAir, 0.6f, ground: false, air: true);
            Assert.IsTrue(DamageCalc.CanHit(aa, targetIsAir: true));
            Assert.IsFalse(DamageCalc.CanHit(aa, targetIsAir: false));
            Assert.IsFalse(DamageCalc.CanHit(null, targetIsAir: false));
        }

        [Test]
        public void Missing_weapon_deals_no_damage()
        {
            var armed = Unit(Weapon(10, DamageType.Bullet, 1f), ArmorType.Infantry);
            var unarmed = Unit(null, ArmorType.Infantry);
            Assert.AreEqual(0, DuelMath.EqualCostWinner(armed, unarmed, Table(), 1000));
            Assert.AreEqual(-1, DuelMath.EqualCostWinner(unarmed, Unit(null, ArmorType.Air), Table(), 1000));
        }

        [Test]
        public void Table_with_wrong_length_throws()
        {
            var t = ScriptableObject.CreateInstance<DamageTable>();
            t.values = new float[3];
            Assert.Throws<System.InvalidOperationException>(() => t.Multiplier(DamageType.Bullet, ArmorType.Infantry));
        }
    }
}
