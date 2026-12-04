using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class FogTests
    {
        GameObject arena;
        GameObject fogGo;
        FogOfWar fog;

        [SetUp]
        public void SetUp()
        {
            TeamState.ResetAll();
            arena = TestArena.Build();
            CombatRules.Table = TestData.Table;
            Builder.MapBounds = new Rect(-30, -30, 60, 60);
            fogGo = new GameObject("Fog");
            fog = fogGo.AddComponent<FogOfWar>();
            fog.Map = new Rect(-30, -30, 60, 60);
        }

        [TearDown]
        public void TearDown()
        {
            TestUnits.ClearAll();
            Object.Destroy(fogGo);
            Object.Destroy(arena);
            TeamState.ResetAll();
            Visibility.Current = new AlwaysVisible();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Far_enemy_is_not_visible_and_not_shot()
        {
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(-20, 0, -20));
            var rifle = UnitFactory.Spawn(TestData.Unit("rifle"), 1, new Vector3(20, 0, -20));
            yield return null;
            fog.Refresh();
            Assert.IsFalse(fog.IsUnitVisibleTo(0, rifle));
            Assert.IsTrue(fog.IsUnitVisibleTo(0, tank), "own units are always visible");
            CommandController.IssueAttack(new[] { tank }, rifle);
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(rifle.Def.maxHp, rifle.Health.Current, 0.01f, "nobody shoots what nobody sees");
        }

        [UnityTest]
        public IEnumerator Approaching_reveals_and_explored_stays()
        {
            var enemy = UnitFactory.Spawn(TestData.Unit("rifle"), 1, new Vector3(10, 0, -15));
            var scout = UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(4, 0, -15));
            yield return null;
            fog.Refresh();
            Assert.IsTrue(fog.IsUnitVisibleTo(0, enemy));
            scout.transform.position = new Vector3(-25, 0, -25);
            fog.Refresh();
            Assert.IsFalse(fog.IsVisibleTo(0, enemy.transform.position));
            Assert.IsTrue(fog.Grid(0).IsExplored(enemy.transform.position));
        }

        [UnityTest]
        public IEnumerator Tank_at_max_range_can_hit_enemy_hq()
        {
            Time.timeScale = 3f;
            var hq = BuildingFactory.Spawn(TestData.Building("hq"), 1, new Vector3(10, 0, -15), false);
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(-12, 0, -15));
            yield return null;
            fog.Refresh();
            Assert.IsFalse(fog.IsUnitVisibleTo(0, hq.Unit), "hq starts in the fog");
            CommandController.IssueAttack(new[] { tank }, hq.Unit);
            float t = 0;
            while (t < 15f && hq.Unit.Health.Current >= hq.Def.maxHp) { t += Time.deltaTime; yield return null; }
            Assert.Less(hq.Unit.Health.Current, hq.Def.maxHp, "tank closed in, saw and hit the hq");
        }

        [UnityTest]
        public IEnumerator Teams_have_separate_fog()
        {
            var enemy = UnitFactory.Spawn(TestData.Unit("rifle"), 1, new Vector3(15, 0, -15));
            UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(-20, 0, -20));
            yield return null;
            fog.Refresh();
            Assert.IsTrue(fog.IsVisibleTo(1, enemy.transform.position));
            Assert.IsFalse(fog.IsVisibleTo(0, enemy.transform.position));
        }

        [UnityTest]
        public IEnumerator Remembers_seen_enemy_building()
        {
            var power = BuildingFactory.Spawn(TestData.Building("power"), 1, new Vector3(10, 0, -15), false);
            var scout = UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(3, 0, -15));
            yield return null;
            fog.Refresh();
            Assert.IsTrue(fog.IsUnitVisibleTo(0, power.Unit));
            scout.transform.position = new Vector3(-25, 0, -25);
            fog.Refresh();
            Assert.IsFalse(fog.IsUnitVisibleTo(0, power.Unit));
            Assert.IsTrue(fog.IsRemembered(0, power.Unit));
        }

        [UnityTest]
        public IEnumerator Fog_replaces_global_visibility_while_enabled()
        {
            yield return null;
            Assert.AreSame(fog, Visibility.Current);
            Assert.AreSame(fog, FogOfWar.Active);
            Object.Destroy(fogGo);
            yield return null;
            Assert.IsInstanceOf<AlwaysVisible>(Visibility.Current);
            Assert.IsNull(FogOfWar.Active);
        }
    }
}
