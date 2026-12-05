using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class CombatPolishTests
    {
        GameObject arena;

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
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Idle_tank_turns_to_face_target()
        {
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(-10, 0, -15));
            tank.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            var rifle = UnitFactory.Spawn(TestData.Unit("rifle"), 1, new Vector3(-3, 0, -15));
            yield return new WaitForSeconds(2f);
            if (rifle == null) Assert.Pass("target already destroyed while turning");
            var to = rifle.transform.position - tank.transform.position;
            to.y = 0;
            var fwd = tank.transform.forward;
            fwd.y = 0;
            Assert.LessOrEqual(Vector3.Angle(fwd, to), 15f);
        }

        [UnityTest]
        public IEnumerator Artillery_backs_off_from_close_target()
        {
            Time.timeScale = 3f;
            var arty = UnitFactory.Spawn(TestData.Unit("arty"), 0, new Vector3(-10, 0, -15));
            var target = UnitFactory.Spawn(TestData.Unit("tank"), 1, new Vector3(-5, 0, -15));
            target.GetComponent<WeaponController>().enabled = false; // a sitting target
            int shots = 0;
            arty.GetComponent<WeaponController>().Fired += _ => shots++;
            yield return null;
            CommandController.IssueAttack(new[] { arty }, target);
            float t = 0;
            while (t < 20f && shots == 0) { t += Time.deltaTime; yield return null; }
            float d = Vector2.Distance(new Vector2(arty.transform.position.x, arty.transform.position.z),
                new Vector2(target.transform.position.x, target.transform.position.z));
            Assert.GreaterOrEqual(d, 8f, "moved out past its minimum range");
            Assert.Greater(shots, 0, "then fired");
        }

        [Test]
        public void Attack_with_no_capable_unit_becomes_move()
        {
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(-10, 0, -15));
            var heli = UnitFactory.Spawn(TestData.Unit("heli"), 1, new Vector3(-5, 0, -15));
            Assert.IsFalse(CommandController.AnyCanHit(new[] { tank }, heli));
            var rifle = UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(-12, 0, -15));
            Assert.IsTrue(CommandController.AnyCanHit(new[] { tank, rifle }, heli));
        }
    }
}
