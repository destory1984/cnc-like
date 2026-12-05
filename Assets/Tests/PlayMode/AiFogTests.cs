using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class AiFogTests
    {
        GameObject arena, fogGo, aiGo;
        FogOfWar fog;
        static readonly Vector3 Base = new Vector3(20, 0, 20);
        static readonly string[] BuildingIds = { "hq", "power", "refinery", "barracks", "factory", "airfield", "tower" };
        static readonly string[] UnitIds = { "rifle", "at_inf", "tank", "heli", "arty", "drone", "aa", "harvester", "mcv" };

        [SetUp]
        public void SetUp()
        {
            TeamState.ResetAll();
            arena = TestArena.Build();
            CombatRules.Table = TestData.Table;
            Builder.MapBounds = new Rect(-30, -30, 60, 60);
            fogGo = new GameObject("Fog");
            fogGo.SetActive(false);
            fog = fogGo.AddComponent<FogOfWar>();
            fog.Map = new Rect(-30, -30, 60, 60);
            fogGo.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (aiGo != null) Object.Destroy(aiGo);
            Object.Destroy(fogGo);
            TestUnits.ClearAll();
            Object.Destroy(arena);
            TeamState.ResetAll();
            Time.timeScale = 1f;
        }

        AiController MakeAi(float timeOffset = 0f)
        {
            aiGo = new GameObject("AI");
            aiGo.SetActive(false);
            var ai = aiGo.AddComponent<AiController>();
            ai.team = 1;
            ai.basePos = Base;
            ai.timeOffset = timeOffset;
            ai.buildings = BuildingIds.Select(TestData.Building).ToArray();
            ai.units = UnitIds.Select(TestData.Unit).ToArray();
            ai.enabled = false; // tests drive Tick() themselves
            aiGo.SetActive(true);
            return ai;
        }

        static List<Unit> Squad(string id, int n, Vector3 at, int team = 1)
        {
            var list = new List<Unit>();
            for (int i = 0; i < n; i++) list.Add(UnitFactory.Spawn(TestData.Unit(id), team, at + new Vector3(i % 5 * 1.5f, 0, i / 5 * 1.5f)));
            return list;
        }

        [UnityTest]
        public IEnumerator Hidden_building_is_not_targeted()
        {
            BuildingFactory.Spawn(TestData.Building("barracks"), 0, new Vector3(-20, 0, -20), false);
            var tanks = Squad("tank", 10, Base + new Vector3(-4, 0, -4));
            var ai = MakeAi(1000f);
            yield return null;
            fog.Refresh();
            for (int i = 0; i < 5; i++) ai.Tick();
            Assert.AreEqual(0, ai.Intel.Count, "never saw it");
            Assert.IsTrue(tanks.All(t => t.GetComponent<WeaponController>().CommandedTarget == null), "nobody sent at it");
            Assert.AreEqual(0, ai.Wave);
        }

        [UnityTest]
        public IEnumerator Seen_building_is_remembered_and_attacked()
        {
            var barracks = BuildingFactory.Spawn(TestData.Building("barracks"), 0, new Vector3(-20, 0, -20), false);
            var tanks = Squad("tank", 10, Base + new Vector3(-4, 0, -4));
            var ai = MakeAi(1000f);
            var spotter = UnitFactory.Spawn(TestData.Unit("rifle"), 1, new Vector3(-20, 0, -14));
            yield return null;
            fog.Refresh();
            ai.Tick();
            Object.Destroy(spotter.gameObject);
            yield return null;
            fog.Refresh();
            Assert.AreEqual(1, ai.Intel.Count, "remembers the barracks");
            ai.Tick();
            Assert.AreEqual(1, ai.Wave);
            Assert.IsTrue(tanks.All(t => t.GetComponent<WeaponController>().CommandedTarget == barracks.Unit), "the wave goes for it");
        }

        [UnityTest]
        public IEnumerator Forgets_destroyed_building_after_seeing_spot()
        {
            var spot = new Vector3(-20, 0, -20);
            var barracks = BuildingFactory.Spawn(TestData.Building("barracks"), 0, spot, false);
            var ai = MakeAi();
            var spotter = UnitFactory.Spawn(TestData.Unit("rifle"), 1, spot + new Vector3(0, 0, 6));
            yield return null;
            fog.Refresh();
            ai.Tick();
            Object.Destroy(spotter.gameObject);
            yield return null;
            barracks.Unit.Health.TakeDamage(99999f);
            yield return new WaitForSeconds(0.3f);
            fog.Refresh();
            ai.Tick();
            Assert.AreEqual(1, ai.Intel.Count, "still believed standing: nobody saw it go");
            UnitFactory.Spawn(TestData.Unit("rifle"), 1, spot + new Vector3(0, 0, 6));
            yield return null;
            fog.Refresh();
            ai.Tick();
            Assert.AreEqual(0, ai.Intel.Count, "saw the empty spot");
        }

        [UnityTest]
        public IEnumerator Scout_heads_for_unseen_ground()
        {
            var drone = UnitFactory.Spawn(TestData.Unit("drone"), 1, Base);
            var ai = MakeAi();
            yield return null;
            fog.Refresh();
            ai.Tick();
            ai.Tick();
            Assert.IsTrue(ai.ScoutDestination.HasValue, "a scout was sent");
            Assert.AreEqual(FogState.Unseen, fog.Grid(1).At(ai.ScoutDestination.Value));
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(drone.Mover.IsMoving, "the drone is on its way");
        }

        [UnityTest]
        public IEnumerator Defends_base_against_visible_raid()
        {
            var rifles = Squad("rifle", 3, Base);
            var ai = MakeAi();
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 0, Base + new Vector3(-6, 0, -2));
            yield return null;
            fog.Refresh();
            for (int i = 0; i < 3; i++) ai.Tick();
            int defenders = rifles.Count(r => r.GetComponent<WeaponController>().CommandedTarget == tank);
            Assert.GreaterOrEqual(defenders, 2, "home guard goes for the raider");
        }

        [UnityTest]
        public IEnumerator Defenders_drop_raider_that_slips_into_fog()
        {
            var rifles = Squad("rifle", 3, Base);
            var ai = MakeAi();
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 0, Base + new Vector3(-6, 0, -2));
            yield return null;
            fog.Refresh();
            ai.Tick();
            Assert.IsTrue(rifles.Any(r => r.GetComponent<WeaponController>().CommandedTarget == tank), "chased while seen");
            tank.transform.position = new Vector3(-25, 0, -25);
            Physics.SyncTransforms();
            yield return null;
            fog.Refresh();
            Assert.IsFalse(fog.IsUnitVisibleTo(1, tank));
            ai.Tick();
            Assert.IsTrue(rifles.All(r => r.GetComponent<WeaponController>().CommandedTarget == null), "no chase into the fog");
        }

        [UnityTest]
        public IEnumerator Defends_harvester_far_from_base()
        {
            var rifles = Squad("rifle", 3, Base);
            var ai = MakeAi();
            var harv = UnitFactory.Spawn(TestData.Unit("harvester"), 1, new Vector3(-15, 0, 25));
            harv.GetComponent<Harvester>().StopHarvesting();
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(-12, 0, 22));
            yield return null;
            fog.Refresh();
            Assert.Greater(Vector3.Distance(tank.transform.position, Base), AiTuning.DefendRadius);
            for (int i = 0; i < 3; i++) ai.Tick();
            Assert.IsTrue(rifles.Any(r => r.GetComponent<WeaponController>().CommandedTarget == tank), "the harvester is guarded too");
        }

        [UnityTest]
        public IEnumerator Scout_first_heads_for_mirrored_start()
        {
            UnitFactory.Spawn(TestData.Unit("drone"), 1, Base);
            var ai = MakeAi();
            yield return null;
            fog.Refresh();
            ai.Tick();
            Assert.IsTrue(ai.ScoutDestination.HasValue);
            var mirror = new Vector3(-20, 0, -20);
            Assert.Less(Vector3.Distance(ai.ScoutDestination.Value, mirror), AiTuning.ScoutStep, "looks where the enemy most likely started");
        }

        [UnityTest]
        public IEnumerator Wave_units_that_cannot_hit_target_still_advance()
        {
            BuildingFactory.Spawn(TestData.Building("barracks"), 0, new Vector3(-20, 0, -20), false);
            Squad("tank", 8, Base + new Vector3(-4, 0, -4));
            var aa = Squad("aa", 2, Base + new Vector3(0, 0, 4));
            var ai = MakeAi(1000f);
            var spotter = UnitFactory.Spawn(TestData.Unit("rifle"), 1, new Vector3(-20, 0, -14));
            yield return null;
            fog.Refresh();
            ai.Tick();
            Assert.AreEqual(1, ai.Wave);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(aa.All(a => a.Mover.IsMoving), "anti-air escorts the wave instead of idling");
        }

        [UnityTest]
        public IEnumerator Scout_gives_up_on_unreachable_point()
        {
            var drone = UnitFactory.Spawn(TestData.Unit("drone"), 1, Base);
            var ai = MakeAi();
            yield return null;
            fog.Refresh();
            ai.Tick();
            var first = ai.ScoutDestination.Value;
            // The scout gets stuck far short of the point (as on a rock it cannot reach).
            drone.Mover.Stop();
            Assert.Greater(Vector3.Distance(drone.transform.position, first), 6f, "setup: stopped far from the point");
            ai.Tick();
            ai.Tick();
            Assert.Greater(Vector3.Distance(ai.ScoutDestination.Value, first), 1f, "the scout tries somewhere else");
        }

        [UnityTest]
        public IEnumerator Scout_replacement_does_not_write_off_the_dead_scouts_point()
        {
            var first = UnitFactory.Spawn(TestData.Unit("drone"), 1, Base);
            var ai = MakeAi();
            yield return null;
            fog.Refresh();
            ai.Tick();
            var target = ai.ScoutDestination.Value;
            first.Health.TakeDamage(1e6f);
            yield return null;
            UnitFactory.Spawn(TestData.Unit("drone"), 1, Base);
            yield return null;
            ai.Tick();
            Assert.Less(Vector3.Distance(ai.ScoutDestination.Value, target), 1f, "the new scout goes where the old one was heading");
        }
    }
}
