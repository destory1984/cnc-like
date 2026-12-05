using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    public class AirDataTests
    {
        static UnitDef U(string id) => AssetDatabase.LoadAssetAtPath<UnitDef>($"Assets/Game/Data/Units/{id}.asset");

        [Test]
        public void Heli_has_eight_missiles()
        {
            Assert.AreEqual(8, U("heli").ammo);
            Assert.AreEqual(0.75f, U("heli").rearmSecondsPerShot, 1e-4f);
        }

        [Test]
        public void Drone_carries_a_charge()
        {
            var c = U("drone").special;
            Assert.IsNotNull(c);
            Assert.AreEqual("drone_charge", c.id);
            Assert.AreEqual(220f, c.damage, 1e-4f);
            Assert.AreEqual(3f, c.splashRadius, 1e-4f);
            Assert.AreEqual(DamageType.AntiTank, c.damageType);
            Assert.IsNull(U("drone").weapon, "the charge is never fired automatically");
        }

        [Test]
        public void Others_have_unlimited_ammo()
        {
            Assert.AreEqual(0, U("tank").ammo);
            Assert.IsNull(U("rifle").special);
        }
    }
}
