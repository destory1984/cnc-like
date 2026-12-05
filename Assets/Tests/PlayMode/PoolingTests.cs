#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class PoolingTests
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
            if (ImpactEffects.Instance != null) Object.Destroy(ImpactEffects.Instance.gameObject);
            TeamState.ResetAll();
            Visibility.Current = new AlwaysVisible();
            Time.timeScale = 1f;
        }

        static Unit Dummy(int team, Vector3 pos) => UnitFactory.Spawn(TestUnits.Def("dummy", hp: 1e7f), team, pos);

        [UnityTest]
        public IEnumerator Projectiles_are_reused()
        {
            var a = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(-3, 0, -15));
            var b = UnitFactory.Spawn(TestData.Unit("tank"), 0, new Vector3(3, 0, -15));
            Dummy(1, new Vector3(0, 0, -8));
            int shots = 0;
            a.GetComponent<WeaponController>().Fired += _ => shots++;
            b.GetComponent<WeaponController>().Fired += _ => shots++;
            int before = Projectile.Pool.Created;
            Time.timeScale = 4f;
            float t = 0f;
            while (shots < 20 && t < 30f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.GreaterOrEqual(shots, 20, "tanks kept firing");
            Assert.LessOrEqual(Projectile.Pool.Created - before, 4, "shells come back to the pool");
        }

        [UnityTest]
        public IEnumerator Reused_projectile_starts_clean()
        {
            var fogGo = new GameObject("Fog");
            var fog = fogGo.AddComponent<FogOfWar>();
            fog.Map = new Rect(-30, -30, 60, 60);
            fogGo.AddComponent<FogPresenter>();
            try
            {
                var tank = TestData.Unit("tank").weapon;
                UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(-20, 0, -15));
                var hiddenTarget = Dummy(1, new Vector3(20, 0, -20));
                var seenTarget = Dummy(1, new Vector3(-20, 0, -9));
                yield return null;
                fog.Refresh();
                Assert.IsFalse(FogPresenter.PositionShownToLocal(new Vector3(20, 0, -24)), "setup: far corner is in the fog");
                Assert.IsTrue(FogPresenter.PositionShownToLocal(new Vector3(-20, 0, -13)), "setup: next to the rifle is in sight");

                var first = Projectile.Launch(tank, 1, new Vector3(20, 1, -24), hiddenTarget);
                Assert.AreEqual(FogPresenter.HiddenLayer, first.gameObject.layer, "shell in the fog is hidden");
                float t = 0f;
                while (first.gameObject.activeSelf && t < 5f) { t += Time.unscaledDeltaTime; yield return null; }
                Assert.IsFalse(first.gameObject.activeSelf, "landed shell goes back to the pool");

                int created = Projectile.Pool.Created;
                var second = Projectile.Launch(tank, 1, new Vector3(-20, 1, -13), seenTarget);
                Assert.AreSame(first, second, "the pooled shell is reused");
                Assert.AreEqual(created, Projectile.Pool.Created);
                Assert.AreEqual(0, second.gameObject.layer, "shell in sight is drawn");
                foreach (Transform c in second.transform) Assert.AreEqual(0, c.gameObject.layer, "and its visual too");
                Assert.AreSame(seenTarget, second.Target);
                float d0 = Vector3.Distance(second.transform.position, seenTarget.AimPoint);
                yield return null;
                yield return null;
                Assert.Less(Vector3.Distance(second.transform.position, seenTarget.AimPoint), d0, "flies at the new target");
            }
            finally { Object.Destroy(fogGo); }
        }

        [UnityTest]
        public IEnumerator Muzzle_effects_are_reused()
        {
            var r1 = UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(-2, 0, -15));
            var r2 = UnitFactory.Spawn(TestData.Unit("rifle"), 0, new Vector3(2, 0, -15));
            Dummy(1, new Vector3(0, 0, -11));
            int shots = 0;
            bool lit = false;
            System.Action<Unit> onFired = _ =>
            {
                shots++;
                var flash = GameObject.Find("MuzzleFlash");
                if (flash != null && flash.GetComponent<Light>() != null && flash.GetComponent<Light>().enabled) lit = true;
            };
            r1.GetComponent<WeaponController>().Fired += onFired;
            r2.GetComponent<WeaponController>().Fired += onFired;
            int before = MuzzleFlash.FlashPool.Created;
            Time.timeScale = 4f;
            float t = 0f;
            while (shots < 30 && t < 30f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.GreaterOrEqual(shots, 30, "rifles kept firing");
            Assert.LessOrEqual(MuzzleFlash.FlashPool.Created - before, 3, "flashes come back to the pool");
            Assert.IsFalse(lit, "rifle flashes carry no light");
        }

        [UnityTest]
        public IEnumerator Debris_is_reused()
        {
            int before = ImpactEffects.DebrisPool.Created;
            var fx = new GameObject("FX").AddComponent<ImpactEffects>();
            for (int i = 0; i < 4; i++)
            {
                var u = UnitFactory.Spawn(TestData.Unit("tank"), 1, new Vector3(0, 0, -15));
                yield return null;
                u.Health.TakeDamage(1e6f);
                yield return new WaitForSeconds(2.3f);
            }
            Assert.LessOrEqual(ImpactEffects.DebrisPool.Created - before, 7, "one batch of debris, reused");
            Object.Destroy(fx.gameObject);
        }
    }
}
#endif
