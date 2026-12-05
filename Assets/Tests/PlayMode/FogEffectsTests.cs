#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>Explosions inside the fog would give away where the enemy is fighting.</summary>
    public class FogEffectsTests
    {
        GameObject arena, fogGo;
        FogOfWar fog;
        readonly List<Vector3> played = new List<Vector3>();
        void OnPlayed(ImpactSize s, Vector3 p) => played.Add(p);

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
            new GameObject("FX").AddComponent<ImpactEffects>();
            played.Clear();
            ImpactEffects.Played += OnPlayed;
        }

        [TearDown]
        public void TearDown()
        {
            ImpactEffects.Played -= OnPlayed;
            TestUnits.ClearAll();
            Object.Destroy(fogGo);
            Object.Destroy(arena);
            // At once: the next SetUp adds a fresh one, which would give way to a not-yet-destroyed old one.
            if (ImpactEffects.Instance != null) Object.DestroyImmediate(ImpactEffects.Instance.gameObject);
            TeamState.ResetAll();
            Visibility.Current = new AlwaysVisible();
        }

        [UnityTest]
        public IEnumerator Hidden_death_shows_no_effects()
        {
            UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(-20, 0, -20));
            var hidden = UnitFactory.Spawn(TestData.Unit("tank"), 1, new Vector3(20, 0, -20));
            var seen = UnitFactory.Spawn(TestData.Unit("tank"), 1, new Vector3(-20, 0, -14));
            yield return null;
            fog.Refresh();
            Assert.IsFalse(FogPresenter.ShownToLocal(hidden), "setup: hidden tank");
            Assert.IsTrue(FogPresenter.ShownToLocal(seen), "setup: seen tank");
            int debrisBefore = ImpactEffects.DebrisPool.Created;

            hidden.Health.TakeDamage(1e6f);
            yield return null;
            Assert.IsEmpty(played, "no explosion for a death in the fog");
            Assert.AreEqual(debrisBefore, ImpactEffects.DebrisPool.Created, "no debris either");

            seen.Health.TakeDamage(1e6f);
            yield return null;
            Assert.AreEqual(1, played.Count, "a death in sight explodes");
        }

        [UnityTest]
        public IEnumerator Remembered_building_dying_in_fog_shows_no_effects()
        {
            var power = BuildingFactory.Spawn(TestData.Building("power"), 1, new Vector3(10, 0, -15), false);
            var scout = UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(3, 0, -15));
            yield return null;
            fog.Refresh();
            scout.transform.position = new Vector3(-25, 0, -25);
            fog.Refresh();
            Assert.IsTrue(FogPresenter.ShownToLocal(power.Unit), "setup: the building is remembered");
            Assert.IsFalse(fog.IsUnitVisibleTo(0, power.Unit), "setup: but not in sight");
            power.Unit.Health.TakeDamage(1e7f);
            yield return null;
            Assert.IsEmpty(played, "no explosion where the player cannot see");
        }

        [UnityTest]
        public IEnumerator Hidden_impact_shows_no_effects()
        {
            UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(-20, 0, -20));
            var target = UnitFactory.Spawn(TestUnits.Def("dummy", hp: 1e7f), 1, new Vector3(20, 0, -20));
            yield return null;
            fog.Refresh();
            var shell = Projectile.Launch(TestData.Unit("tank").weapon, 1, new Vector3(20, 1, -24), target);
            float t = 0f;
            while (shell.gameObject.activeSelf && t < 5f) { t += Time.deltaTime; yield return null; }
            Assert.IsFalse(shell.gameObject.activeSelf, "the shell landed");
            Assert.IsEmpty(played, "no explosion for a hit in the fog");

            Projectile.Detonate(TestData.Unit("tank").weapon, 1, new Vector3(-20, 0, -17), null);
            Assert.AreEqual(1, played.Count, "a hit in sight explodes");
        }
    }
}
#endif
