using Game.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>Pins the counter directions from the design doc (section 5.4) against the real data assets.</summary>
    public class CounterTableTests
    {
        const int Budget = 4200;

        static UnitDef U(string id)
        {
            var u = AssetDatabase.LoadAssetAtPath<UnitDef>($"{DefaultDataBuilder.UnitsDir}/{id}.asset");
            Assert.IsNotNull(u, $"missing unit asset {id}");
            return u;
        }

        static DamageTable Table => AssetDatabase.LoadAssetAtPath<DamageTable>(DefaultDataBuilder.TablePath);

        [TestCase("at_inf", "tank")]
        [TestCase("tank", "rifle")]
        [TestCase("rifle", "at_inf")]
        [TestCase("heli", "tank")]
        [TestCase("aa", "heli")]
        [TestCase("tank", "aa")]
        [TestCase("tank", "arty")]
        [TestCase("rifle", "drone")]
        [TestCase("aa", "drone")]
        public void Strong_side_wins_equal_cost_duel(string strong, string weak) =>
            Assert.AreEqual(0, DuelMath.EqualCostWinner(U(strong), U(weak), Table, Budget));

        [Test]
        public void Arty_shell_hits_buildings_full() =>
            Assert.GreaterOrEqual(Table.Multiplier(DamageType.Artillery, ArmorType.Building), 1.0f);

        [Test]
        public void Only_rifle_and_aa_hit_air_among_ground_units()
        {
            foreach (var id in new[] { "rifle", "at_inf", "tank", "arty", "aa" })
            {
                bool expected = id == "rifle" || id == "aa";
                Assert.AreEqual(expected, DamageCalc.CanHit(U(id).weapon, targetIsAir: true), id);
            }
        }
    }
}
