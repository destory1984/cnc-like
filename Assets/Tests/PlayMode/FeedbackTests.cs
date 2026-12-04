using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class FeedbackTests
    {
        [TearDown]
        public void TearDown()
        {
            TestUnits.ClearAll();
            if (ImpactEffects.Instance != null) Object.Destroy(ImpactEffects.Instance.gameObject);
        }

        static Color BlockColor(Unit u)
        {
            var mpb = new MaterialPropertyBlock();
            u.GetComponentInChildren<Renderer>().GetPropertyBlock(mpb);
            return mpb.GetColor("_BaseColor");
        }

        static float Diff(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

        [UnityTest]
        public IEnumerator Hit_flash_restores_color()
        {
            var u = UnitFactory.Spawn(TestUnits.Def(hp: 1000), 1, Vector3.zero);
            yield return null;
            u.Health.TakeDamage(10);
            yield return null;
            Assert.Less(Diff(BlockColor(u), Color.white), 0.05f, "flashes white");
            yield return new WaitForSeconds(0.2f);
            Assert.Less(Diff(BlockColor(u), TeamColors.For(1)), 0.05f, "back to team color");
        }

        [UnityTest]
        public IEnumerator Effect_pool_reuses_objects()
        {
            for (int i = 0; i < 30; i++)
            {
                ImpactEffects.Play(ImpactSize.Medium, new Vector3(i, 0, 0));
                yield return new WaitForSeconds(0.1f);
            }
            Assert.Less(ImpactEffects.Instance.PooledCount(ImpactSize.Medium), 30);
        }

        [UnityTest]
        public IEnumerator Health_bar_shows_only_when_damaged_or_selected()
        {
            var u = UnitFactory.Spawn(TestUnits.Def(hp: 100), 0, Vector3.zero);
            yield return null;
            var bar = u.GetComponentInChildren<HealthBar>(true);
            Assert.IsFalse(bar.Visible);
            u.Selected = true;
            yield return null;
            Assert.IsTrue(bar.Visible);
            u.Selected = false;
            u.Health.TakeDamage(20);
            yield return null;
            Assert.IsTrue(bar.Visible);
        }

        [UnityTest]
        public IEnumerator Large_impact_shakes_camera_small_does_not()
        {
            var camGo = new GameObject("Cam", typeof(Camera));
            var shake = camGo.AddComponent<CameraShake>();
            try
            {
                ImpactEffects.Play(ImpactSize.Small, camGo.transform.position);
                yield return null;
                Assert.AreEqual(0f, shake.CurrentAmplitude);
                ImpactEffects.Play(ImpactSize.Large, camGo.transform.position);
                yield return null;
                Assert.Greater(shake.CurrentAmplitude, 0f);
            }
            finally { Object.Destroy(camGo); }
        }
    }
}
