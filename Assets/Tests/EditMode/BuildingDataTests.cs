using System.Collections.Generic;
using System.Linq;
using Game.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    public class BuildingDataTests
    {
        static readonly string[] BuildingIds = { "hq", "power", "refinery", "barracks", "factory", "airfield", "tower" };

        static BuildingDef B(string id)
        {
            var b = AssetDatabase.LoadAssetAtPath<BuildingDef>($"{DefaultDataBuilder.BuildingsDir}/{id}.asset");
            Assert.IsNotNull(b, id);
            return b;
        }

        static UnitDef U(string id)
        {
            var u = AssetDatabase.LoadAssetAtPath<UnitDef>($"{DefaultDataBuilder.UnitsDir}/{id}.asset");
            Assert.IsNotNull(u, id);
            return u;
        }

        [Test]
        public void Every_building_except_hq_requires_something()
        {
            foreach (var id in BuildingIds)
                Assert.AreEqual(id == "hq", B(id).requires == null || B(id).requires.Length == 0, id);
        }

        [Test]
        public void Requirement_chain_has_no_cycles()
        {
            var state = new Dictionary<BuildingDef, int>();
            void Visit(BuildingDef b)
            {
                if (state.TryGetValue(b, out int s)) { Assert.AreNotEqual(1, s, $"cycle at {b.id}"); return; }
                state[b] = 1;
                foreach (var r in b.requires ?? new BuildingDef[0]) Visit(r);
                state[b] = 2;
            }
            foreach (var id in BuildingIds) Visit(B(id));
        }

        [Test]
        public void Starting_base_has_power_for_first_three()
        {
            int produced = B("hq").power + B("power").power;
            int consumed = -(B("refinery").power + B("barracks").power + B("tower").power);
            Assert.GreaterOrEqual(produced, consumed);
        }

        [Test]
        public void Each_combat_unit_is_produced_somewhere()
        {
            var produced = BuildingIds.SelectMany(id => B(id).produces ?? new UnitDef[0]).Select(u => u.id).ToList();
            foreach (var id in new[] { "rifle", "at_inf", "tank", "aa", "arty", "heli", "drone", "harvester", "mcv" })
                CollectionAssert.Contains(produced, id);
        }

        [Test]
        public void Refinery_grants_a_harvester() => Assert.AreEqual("harvester", B("refinery").freeUnit.id);

        [Test]
        public void Mcv_deploys_to_hq() => Assert.AreEqual("hq", ((DeployableDef)U("mcv")).deploysTo.id);

        [Test]
        public void Unit_build_times_match_table()
        {
            Assert.AreEqual(4f, U("rifle").buildSeconds);
            Assert.AreEqual(12f, U("tank").buildSeconds);
            Assert.AreEqual(20f, U("mcv").buildSeconds);
        }

        [Test]
        public void Buildings_use_building_armor() =>
            Assert.IsTrue(BuildingIds.All(id => B(id).armor == ArmorType.Building));
    }
}
