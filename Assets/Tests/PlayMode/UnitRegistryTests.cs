using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class UnitRegistryTests
    {
        [TearDown] public void TearDown() => TestUnits.ClearAll();

        [UnityTest]
        public IEnumerator EnemiesInRange_filters_team_and_distance()
        {
            var def = TestUnits.Def();
            TestUnits.Spawn(def, 0, Vector3.zero);
            TestUnits.Spawn(def, 0, new Vector3(3, 0, 0));
            var near = TestUnits.Spawn(def, 1, new Vector3(5, 0, 0));
            TestUnits.Spawn(def, 1, new Vector3(20, 0, 0));
            yield return null;
            var found = new List<Unit>();
            UnitRegistry.EnemiesInRange(0, Vector3.zero, 10, found);
            CollectionAssert.AreEqual(new[] { near }, found);
        }

        [UnityTest]
        public IEnumerator Destroyed_unit_leaves_registry()
        {
            var u = TestUnits.Spawn(TestUnits.Def(), 1, Vector3.zero);
            yield return null;
            Assert.Contains(u, (ICollection)UnitRegistry.All);
            Object.Destroy(u.gameObject);
            yield return null;
            Assert.IsFalse(((ICollection<Unit>)UnitRegistry.All).Contains(u));
        }

        [UnityTest]
        public IEnumerator Unit_dies_and_is_removed_when_health_hits_zero()
        {
            var u = TestUnits.Spawn(TestUnits.Def(hp: 50), 1, Vector3.zero);
            yield return null;
            u.Health.TakeDamage(60);
            Assert.IsFalse(((ICollection<Unit>)UnitRegistry.All).Contains(u), "dead units leave the registry at once");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(u == null, "dead unit object destroyed");
        }

        [UnityTest]
        public IEnumerator Placeholder_visual_has_collider_and_team_color()
        {
            var u = TestUnits.Spawn(TestUnits.Def(), 1, Vector3.zero);
            yield return null;
            Assert.IsNotNull(u.GetComponentInChildren<Collider>());
            var r = u.GetComponentInChildren<Renderer>();
            var c = r.sharedMaterial.GetColor("_BaseColor");
            var want = TeamColors.For(1);
            Assert.Less(Mathf.Abs(c.r - want.r) + Mathf.Abs(c.g - want.g) + Mathf.Abs(c.b - want.b), 0.01f);
        }
    
        [UnityTest]
        public IEnumerator EnemiesInRange_uses_ground_distance()
        {
            var heli = TestUnits.Spawn(TestUnits.Def("h", air: true), 1, new Vector3(3, 0, 0));
            yield return null;
            Assert.AreEqual(8f, heli.transform.position.y, 0.01f);
            var found = new List<Unit>();
            UnitRegistry.EnemiesInRange(0, Vector3.zero, 5, found);
            CollectionAssert.AreEqual(new[] { heli }, found);
        }

        [UnityTest]
        public IEnumerator Health_bar_materials_are_shared_between_units()
        {
            var a = TestUnits.Spawn(TestUnits.Def(), 0, Vector3.zero);
            var b = TestUnits.Spawn(TestUnits.Def(), 1, new Vector3(5, 0, 0));
            yield return null;
            var ra = a.transform.Find("HealthBar/Fill").GetComponent<Renderer>().sharedMaterial;
            var rb = b.transform.Find("HealthBar/Fill").GetComponent<Renderer>().sharedMaterial;
            Assert.AreSame(ra, rb);
        }
    }
}
