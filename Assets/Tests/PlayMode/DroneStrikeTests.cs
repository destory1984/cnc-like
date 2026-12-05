using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class DroneStrikeTests
    {
        GameObject arena;
        readonly List<Vector3> impacts = new List<Vector3>();
        void OnImpact(WeaponDef w, Vector3 at) { if (w.id == "drone_charge") impacts.Add(at); }

        [SetUp]
        public void SetUp()
        {
            arena = TestArena.Build();
            CombatRules.Table = TestData.Table;
            impacts.Clear();
            Projectile.Impact += OnImpact;
        }

        [TearDown]
        public void TearDown()
        {
            Projectile.Impact -= OnImpact;
            TestUnits.ClearAll();
            Object.Destroy(arena);
            Time.timeScale = 1f;
        }

        static Unit Drone(Vector3 at) => UnitFactory.Spawn(TestData.Unit("drone"), 0, at);
        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        [UnityTest]
        public IEnumerator Strike_kills_artillery_and_drone_is_gone()
        {
            var drone = Drone(new Vector3(-15, 0, -15));
            var arty = UnitFactory.Spawn(TestData.Unit("arty"), 1, new Vector3(0, 0, -15));
            yield return null;
            Assert.AreEqual(1, CommandController.IssueStrike(new[] { drone }, arty, arty.transform.position));
            float t = 0;
            while (t < 10f && (arty != null && !arty.Health.IsDead)) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(arty == null || arty.Health.IsDead, "artillery destroyed");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(drone == null, "drone is spent");
            Assert.AreEqual(1, impacts.Count);
        }

        [UnityTest]
        public IEnumerator Strike_target_dies_first_explodes_at_last_spot()
        {
            var drone = Drone(new Vector3(-15, 0, -15));
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 1, new Vector3(5, 0, -15));
            yield return null;
            CommandController.IssueStrike(new[] { drone }, tank, tank.transform.position);
            yield return new WaitForSeconds(0.3f);
            var lastSpot = tank.transform.position;
            tank.Health.TakeDamage(9999f);
            float t = 0;
            while (t < 10f && impacts.Count == 0) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(1, impacts.Count);
            Assert.Less(Flat(impacts[0], lastSpot), 2f);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(drone == null, "drone is spent");
        }

        [UnityTest]
        public IEnumerator Strike_on_ground_point()
        {
            var drone = Drone(new Vector3(-15, 0, -15));
            yield return null;
            var spot = new Vector3(0, 0, -20);
            CommandController.IssueStrike(new[] { drone }, null, spot);
            float t = 0;
            while (t < 10f && impacts.Count == 0) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(1, impacts.Count);
            Assert.Less(Flat(impacts[0], spot), 2f);
            Assert.Less(impacts[0].y, 0.5f, "charge goes off at ground level");
        }

        [UnityTest]
        public IEnumerator Strike_refuses_air_target()
        {
            var drone = Drone(new Vector3(-15, 0, -15));
            var heli = UnitFactory.Spawn(TestData.Unit("heli"), 1, new Vector3(0, 0, -15));
            yield return null;
            Assert.AreEqual(0, CommandController.IssueStrike(new[] { drone }, heli, heli.transform.position),
                "the charge cannot hit aircraft, so the drone is not wasted");
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(drone != null && !drone.Health.IsDead);
            Assert.IsFalse(drone.GetComponent<DroneStrike>().Active);
        }

        [UnityTest]
        public IEnumerator Strike_ignores_non_drones()
        {
            var drone = Drone(new Vector3(-15, 0, -15));
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(-15, 0, -20));
            yield return null;
            var before = tank.transform.position;
            Assert.AreEqual(1, CommandController.IssueStrike(new[] { drone, tank }, null, new Vector3(0, 0, -20)));
            yield return new WaitForSeconds(1f);
            Assert.Less(Flat(tank.transform.position, before), 0.3f);
            Assert.IsFalse(tank.Health.IsDead);
        }

        [UnityTest]
        public IEnumerator Drone_does_not_shoot_on_its_own()
        {
            Drone(new Vector3(-15, 0, -15));
            UnitFactory.Spawn(TestData.Unit("arty"), 1, new Vector3(-12, 0, -15));
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(0, impacts.Count);
        }

        [UnityTest]
        public IEnumerator Strike_mode_blocks_world_clicks()
        {
            var go = new GameObject("Game");
            var sel = go.AddComponent<SelectionController>();
            var cmd = go.AddComponent<CommandController>();
            cmd.selection = sel;
            var drone = Drone(new Vector3(-15, 0, -15));
            yield return null;
            Assert.IsFalse(cmd.BeginStrikeTargeting(), "nothing selected");
            Assert.IsFalse(InputGate.TargetingActive);
            sel.Selection.Replace(new[] { drone });
            Assert.IsTrue(cmd.BeginStrikeTargeting());
            Assert.IsTrue(InputGate.TargetingActive);
            Assert.IsTrue(InputGate.BlocksWorld(new Vector2(Screen.width * 0.4f, Screen.height * 0.6f)));
            cmd.CancelStrikeTargeting();
            Assert.IsFalse(InputGate.TargetingActive);
            Object.Destroy(go);
        }
    }
}
