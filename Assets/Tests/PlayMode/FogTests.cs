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

        FogPresenter AddPresenter() => fogGo.AddComponent<FogPresenter>();

        [UnityTest]
        public IEnumerator Hidden_enemy_moves_to_hidden_layer()
        {
            var pres = AddPresenter();
            var enemy = UnitFactory.Spawn(TestData.Unit("rifle"), 1, new Vector3(20, 0, -20));
            var mine = UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(-20, 0, -20));
            yield return null;
            fog.Refresh();
            Assert.AreEqual(FogPresenter.HiddenLayer, enemy.gameObject.layer);
            Assert.AreEqual(FogPresenter.HiddenLayer, enemy.GetComponentInChildren<Renderer>().gameObject.layer, "children too");
            Assert.AreNotEqual(FogPresenter.HiddenLayer, mine.gameObject.layer);
            Assert.IsFalse(FogPresenter.ShownToLocal(enemy));
            mine.transform.position = new Vector3(15, 0, -20);
            fog.Refresh();
            Assert.AreEqual(0, enemy.gameObject.layer);
            Assert.IsTrue(FogPresenter.ShownToLocal(enemy));
        }

        [UnityTest]
        public IEnumerator Fog_texture_marks_unseen_black()
        {
            var pres = AddPresenter();
            UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(-20, 0, -20));
            yield return null;
            fog.Refresh();
            var g = fog.Grid(0);
            Assert.IsTrue(g.TryCell(new Vector3(-20, 0, -20), out int x, out int z));
            Assert.Less(pres.FogTexture.GetPixel(x, z).a, 0.1f, "own unit's cell is clear");
            Assert.Greater(pres.FogTexture.GetPixel(g.Width - 1, g.Height - 1).a, 0.9f, "far corner is black");
        }

        [UnityTest]
        public IEnumerator Right_click_on_hidden_enemy_moves_instead()
        {
            AddPresenter();
            var enemy = UnitFactory.Spawn(TestData.Unit("rifle"), 1, new Vector3(20, 0, -20));
            var mine = UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(-20, 0, -20));
            yield return null;
            fog.Refresh();
            Assert.IsNull(CommandController.TargetFor(enemy, 0), "hidden enemy is not a target");
            Assert.IsNull(CommandController.TargetFor(mine, 0), "own unit is not a target");
            mine.transform.position = new Vector3(15, 0, -20);
            fog.Refresh();
            Assert.AreSame(enemy, CommandController.TargetFor(enemy, 0));
        }

        [UnityTest]
        public IEnumerator Hidden_enemy_shows_no_health_bar()
        {
            AddPresenter();
            var enemy = UnitFactory.Spawn(TestData.Unit("rifle"), 1, new Vector3(20, 0, -20));
            UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(-20, 0, -20));
            yield return null;
            fog.Refresh();
            enemy.Health.TakeDamage(30f);
            yield return null;
            Assert.IsFalse(enemy.GetComponent<HealthBar>().Visible);
        }

        [UnityTest]
        public IEnumerator Remembered_building_destroyed_while_unseen_no_exception()
        {
            AddPresenter();
            var power = BuildingFactory.Spawn(TestData.Building("power"), 1, new Vector3(10, 0, -15), false);
            var scout = UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(3, 0, -15));
            yield return null;
            fog.Refresh();
            scout.transform.position = new Vector3(-25, 0, -25);
            fog.Refresh();
            Assert.IsTrue(FogPresenter.ShownToLocal(power.Unit), "remembered building stays drawn");
            Assert.IsFalse(FogPresenter.BarAllowed(power.Unit), "but without a health bar");
            Object.Destroy(power.gameObject);
            yield return null;
            fog.Refresh();
            yield return null;
            fog.Refresh();
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Unexplored_minerals_are_hidden()
        {
            AddPresenter();
            var field = MineralField.Spawn(new Vector3(20, 0, -20));
            var mine = UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(-20, 0, -20));
            yield return null;
            fog.Refresh();
            Assert.AreEqual(FogPresenter.HiddenLayer, field.gameObject.layer);
            mine.transform.position = new Vector3(15, 0, -20);
            fog.Refresh();
            mine.transform.position = new Vector3(-20, 0, -20);
            fog.Refresh();
            Assert.AreEqual(0, field.gameObject.layer, "once explored the patch stays drawn");
            Object.Destroy(field.gameObject);
        }
    }
}
