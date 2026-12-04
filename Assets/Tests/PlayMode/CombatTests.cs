using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class CombatTests
    {
        GameObject arena;

        class NeverVisible : IVisibilityQuery { public bool IsVisibleTo(int team, Vector3 p) => false; }

        [SetUp]
        public void SetUp()
        {
            arena = TestArena.Build();
            CombatRules.Table = TestData.Table;
        }

        [TearDown]
        public void TearDown()
        {
            TestUnits.ClearAll();
            Object.Destroy(arena);
            Visibility.Current = new AlwaysVisible();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Tank_kills_rifle_squad()
        {
            Time.timeScale = 3f;
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(0, 0, -20));
            var rifles = new List<Unit>();
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 0.25f;
                rifles.Add(UnitFactory.Spawn(TestData.Unit("rifle"), 1,
                    new Vector3(0, 0, -20) + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 6f));
            }
            float t = 0;
            while (t < 60f && rifles.Any(r => r != null) && tank != null) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(tank != null, "tank survived");
            Assert.IsFalse(rifles.Any(r => r != null), $"rifles left after {t:0}s");
        }

        [UnityTest]
        public IEnumerator Commanded_target_destroyed_falls_back_to_auto()
        {
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(0, 0, -20));
            var a = UnitFactory.Spawn(TestUnits.Def("a", hp: 10000), 1, new Vector3(4, 0, -20));
            var b = UnitFactory.Spawn(TestUnits.Def("b", hp: 10000), 1, new Vector3(-6, 0, -20));
            var wc = tank.GetComponent<WeaponController>();
            Unit lastShot = null;
            wc.Fired += t => lastShot = t;
            wc.SetCommandedTarget(b);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(b, lastShot);
            Object.Destroy(b.gameObject);
            lastShot = null;
            float t0 = 0;
            while (t0 < 2.2f && lastShot == null) { t0 += Time.deltaTime; yield return null; }
            Assert.AreEqual(a, lastShot);
        }

        [UnityTest]
        public IEnumerator Splash_hits_clustered_enemies()
        {
            var arty = UnitFactory.Spawn(TestData.Unit("arty"), 0, new Vector3(0, 0, -25));
            var rifles = new[]
            {
                UnitFactory.Spawn(TestData.Unit("rifle"), 1, new Vector3(0, 0, -5)),
                UnitFactory.Spawn(TestData.Unit("rifle"), 1, new Vector3(1, 0, -5)),
                UnitFactory.Spawn(TestData.Unit("rifle"), 1, new Vector3(0, 0, -6)),
            };
            yield return new WaitForSeconds(3f);
            foreach (var r in rifles)
                Assert.IsTrue(r == null || r.Health.Current < r.Health.Max, r == null ? "dead" : r.name);
        }

        [UnityTest]
        public IEnumerator Not_visible_means_no_fire()
        {
            Visibility.Current = new NeverVisible();
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(0, 0, -20));
            UnitFactory.Spawn(TestUnits.Def("x"), 1, new Vector3(4, 0, -20));
            int fired = 0;
            tank.GetComponent<WeaponController>().Fired += _ => fired++;
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(0, fired);
        }

        [UnityTest]
        public IEnumerator Attack_order_on_air_ignored_by_ground_only_weapon()
        {
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(0, 0, -20));
            var heli = UnitFactory.Spawn(TestData.Unit("heli"), 1, new Vector3(20, 0, -20));
            yield return null;
            CommandController.IssueAttack(new[] { tank }, heli);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(tank.Mover.IsMoving, "tank does not chase a target it cannot hit");
            Assert.IsNull(tank.GetComponent<WeaponController>().CommandedTarget);
        }

        [UnityTest]
        public IEnumerator Attack_order_out_of_range_moves_into_range_then_fires()
        {
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(-20, 0, -20));
            var target = UnitFactory.Spawn(TestUnits.Def("t", hp: 10000), 1, new Vector3(5, 0, -20));
            int fired = 0;
            tank.GetComponent<WeaponController>().Fired += _ => fired++;
            yield return null;
            CommandController.IssueAttack(new[] { tank }, target);
            yield return new WaitForSeconds(8f);
            Assert.Greater(fired, 0);
        }
    
        [UnityTest]
        public IEnumerator AA_ordered_onto_helicopter_fires()
        {
            var aa = UnitFactory.Spawn(TestData.Unit("aa"), 0, new Vector3(-10, 0, -20));
            var heli = UnitFactory.Spawn(TestData.Unit("heli"), 1, new Vector3(5, 0, -20));
            int fired = 0;
            aa.GetComponent<WeaponController>().Fired += _ => fired++;
            yield return null;
            CommandController.IssueAttack(new[] { aa }, heli);
            float t = 0;
            while (t < 6f && fired == 0) { t += Time.deltaTime; yield return null; }
            Assert.Greater(fired, 0, "AA engaged the helicopter");
        }

        [UnityTest]
        public IEnumerator Helicopter_kills_tank()
        {
            Time.timeScale = 3f;
            var heli = UnitFactory.Spawn(TestData.Unit("heli"), 0, new Vector3(-6, 0, -20));
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 1, new Vector3(0, 0, -20));
            float t = 0;
            while (t < 40f && tank != null) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(tank == null, "tank destroyed by helicopter");
        }
    }
}
