using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class BuildingTests
    {
        GameObject arena;

        [SetUp]
        public void SetUp()
        {
            TeamState.ResetAll();
            arena = TestArena.Build();
            CombatRules.Table = TestData.Table;
        }

        [TearDown]
        public void TearDown()
        {
            TestUnits.ClearAll();
            Object.Destroy(arena);
            TeamState.ResetAll();
        }

        [UnityTest]
        public IEnumerator Complete_building_adds_power()
        {
            BuildingFactory.Spawn(TestData.Building("power"), 0, new Vector3(-15, 0, -15), underConstruction: false);
            yield return null;
            Assert.AreEqual(100, TeamState.Get(0).Power.Produced);
            Assert.IsTrue(TeamState.Get(0).Has(TestData.Building("power")));
        }

        [UnityTest]
        public IEnumerator Incomplete_building_adds_no_power_and_does_not_count()
        {
            var b = BuildingFactory.Spawn(TestData.Building("power"), 0, new Vector3(-15, 0, -15), underConstruction: true);
            yield return null;
            Assert.AreEqual(0, TeamState.Get(0).Power.Produced);
            Assert.IsFalse(TeamState.Get(0).Has(TestData.Building("power")));
            CollectionAssert.Contains(TeamState.Get(0).Buildings.ToList(), b);
            Assert.Less(b.Unit.Health.Current, b.Unit.Health.Max * 0.1f);
        }

        [UnityTest]
        public IEnumerator Destroyed_plant_removes_power()
        {
            var b = BuildingFactory.Spawn(TestData.Building("power"), 0, new Vector3(-15, 0, -15), false);
            yield return null;
            b.Unit.Health.TakeDamage(99999);
            yield return null;
            Assert.AreEqual(0, TeamState.Get(0).Power.Produced);
            Assert.AreEqual(0, TeamState.Get(0).Buildings.Count);
        }

        [UnityTest]
        public IEnumerator Building_is_targetable_and_takes_damage()
        {
            var b = BuildingFactory.Spawn(TestData.Building("power"), 1, new Vector3(0, 0, -15), false);
            UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(0, 0, -23));
            yield return new WaitForSeconds(3f);
            Assert.Less(b.Unit.Health.Current, b.Unit.Health.Max);
        }

        [UnityTest]
        public IEnumerator Building_blocks_ground_path()
        {
            var b = BuildingFactory.Spawn(TestData.Building("factory"), 0, new Vector3(0, 0, -15), false);
            yield return null;
            yield return null;
            var u = UnitFactory.Spawn(TestUnits.Def(speed: 5f), 0, new Vector3(0, 0, -24));
            yield return null;
            u.Mover.MoveTo(new Vector3(0, 0, -6));
            var half = new Vector2(b.Def.size.x, b.Def.size.z) * 0.5f;
            float t = 0;
            while (t < 12f && u.Mover.IsMoving)
            {
                var p = u.transform.position;
                bool inside = Mathf.Abs(p.x) < half.x - 0.1f && Mathf.Abs(p.z + 15f) < half.y - 0.1f;
                Assert.IsFalse(inside, $"unit walked into the building at {p}");
                t += Time.deltaTime;
                yield return null;
            }
            Assert.Less(Vector3.Distance(u.transform.position, new Vector3(0, 0, -6)), 1.5f);
        }

        [UnityTest]
        public IEnumerator Tower_goes_dark_on_low_power()
        {
            var tower = BuildingFactory.Spawn(TestData.Building("tower"), 0, new Vector3(-15, 0, -15), false);
            yield return null;
            Assert.IsTrue(TeamState.Get(0).Power.IsLow);
            Assert.IsFalse(tower.GetComponent<WeaponController>().enabled);
            BuildingFactory.Spawn(TestData.Building("power"), 0, new Vector3(-22, 0, -15), false);
            yield return null;
            Assert.IsTrue(tower.GetComponent<WeaponController>().enabled);
        }

        [UnityTest]
        public IEnumerator Refinery_spawns_harvester_on_complete()
        {
            BuildingFactory.Spawn(TestData.Building("refinery"), 0, new Vector3(-15, 0, -15), false);
            yield return null;
            Assert.AreEqual(1, UnitRegistry.All.Count(u => u.Team == 0 && u.Def.id == "harvester"));
        }
    
        [UnityTest]
        public IEnumerator Powered_tower_shoots_enemy()
        {
            BuildingFactory.Spawn(TestData.Building("power"), 0, new Vector3(-22, 0, -15), false);
            var tower = BuildingFactory.Spawn(TestData.Building("tower"), 0, new Vector3(-15, 0, -15), false);
            Assert.AreEqual(1, tower.GetComponents<Unit>().Length, "exactly one Unit component");
            var enemy = UnitFactory.Spawn(TestUnits.Def("e", hp: 10000), 1, new Vector3(-8, 0, -15));
            yield return new WaitForSeconds(2f);
            Assert.Less(enemy.Health.Current, enemy.Health.Max);
        }
    }
}
