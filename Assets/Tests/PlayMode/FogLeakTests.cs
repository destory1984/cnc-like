#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>Nothing the player cannot see may show, not for one frame and not through the build ghost.</summary>
    public class FogLeakTests
    {
        GameObject arena, fogGo;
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
            fogGo.AddComponent<FogPresenter>();
        }

        [TearDown]
        public void TearDown()
        {
            TestUnits.ClearAll();
            // Minerals are not Units: a leftover patch would pull later tests' harvesters to it.
            foreach (var f in new System.Collections.Generic.List<MineralField>(MineralField.All)) Object.Destroy(f.gameObject);
            Object.Destroy(fogGo);
            Object.Destroy(arena);
            TeamState.ResetAll();
            Visibility.Current = new AlwaysVisible();
        }

        [UnityTest]
        public IEnumerator Unit_spawned_in_fog_is_hidden_on_its_first_frame()
        {
            UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(-20, 0, -20));
            yield return null;
            fog.Refresh();
            var enemy = UnitFactory.Spawn(TestData.Unit("tank"), 1, new Vector3(20, 0, -20));
            Assert.AreEqual(FogPresenter.HiddenLayer, enemy.gameObject.layer, "hidden before it is ever drawn");
            Assert.AreEqual(FogPresenter.HiddenLayer, enemy.GetComponentInChildren<Renderer>().gameObject.layer, "children too");
            var near = UnitFactory.Spawn(TestData.Unit("tank"), 1, new Vector3(-20, 0, -16));
            Assert.AreNotEqual(FogPresenter.HiddenLayer, near.gameObject.layer, "an enemy in sight shows at once");
        }

        [UnityTest]
        public IEnumerator Ghost_stays_green_over_hidden_enemy()
        {
            // A short-sighted HQ: the spot next to it is in build range but out of sight.
            var hq = Object.Instantiate(TestData.Building("hq"));
            hq.sightRange = 1f;
            BuildingFactory.Spawn(hq, 0, new Vector3(-15, 0, -15), false);
            UnitFactory.Spawn(TestData.Unit("tank"), 1, new Vector3(-5, 0, -15));
            yield return null;
            fog.Refresh();
            var power = Object.Instantiate(TestData.Building("power"));
            power.requires = null; // our HQ is a test copy, so the real requirement would not count
            var spot = new Vector3(-5, 0, -15);
            Assert.IsFalse(FogPresenter.ShownToLocal(UnitRegistryFirstEnemy()), "setup: the tank is hidden");
            Assert.AreEqual(PlacementResult.Ok, Builder.CanPlace(0, power, spot, previewForLocal: true));
            Assert.AreEqual(PlacementResult.Blocked, Builder.CanPlace(0, power, spot), "the real check still sees it");
            Assert.IsFalse(Builder.TryPlace(0, power, spot, out _), "and placing there still fails");
        }


        [UnityTest]
        public IEnumerator Ghost_stays_green_over_unexplored_minerals()
        {
            var hq = Object.Instantiate(TestData.Building("hq"));
            hq.sightRange = 1f;
            BuildingFactory.Spawn(hq, 0, new Vector3(-15, 0, -15), false);
            MineralField.Spawn(new Vector3(-5, 0, -15));
            yield return null;
            fog.Refresh();
            var power = Object.Instantiate(TestData.Building("power"));
            power.requires = null;
            Assert.AreEqual(PlacementResult.Ok, Builder.CanPlace(0, power, new Vector3(-5, 0, -15), previewForLocal: true),
                "minerals on ground never seen do not show through the ghost");
        }
        static Unit UnitRegistryFirstEnemy()
        {
            foreach (var u in UnitRegistry.All) if (u != null && u.Team == 1) return u;
            return null;
        }
    }
}
#endif
