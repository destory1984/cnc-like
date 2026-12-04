using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class ConstructionTests
    {
        GameObject arena;
        Building hq;

        [SetUp]
        public void SetUp()
        {
            TeamState.ResetAll();
            arena = TestArena.Build();
            Builder.MapBounds = new Rect(-30, -30, 60, 60);
            hq = BuildingFactory.Spawn(TestData.Building("hq"), 0, new Vector3(-15, 0, -15), false);
            TeamState.Get(0).Wallet.Add(5000);
        }

        [TearDown]
        public void TearDown()
        {
            TestUnits.ClearAll();
            Object.Destroy(arena);
            TeamState.ResetAll();
            Time.timeScale = 1f;
        }

        static readonly Vector3 PowerSpot = new Vector3(-8, 0, -15);

        [UnityTest]
        public IEnumerator Placed_building_rises_and_completes()
        {
            yield return null;
            Assert.IsTrue(Builder.TryPlace(0, TestData.Building("power"), PowerSpot, out var site));
            yield return null;
            var visual = site.transform.Find("Visual");
            Assert.Less(visual.localPosition.y, 0f, "starts below ground");
            Time.timeScale = 4f;
            float t = 0;
            while (t < 12f && !site.IsComplete) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(site.IsComplete);
            Assert.AreEqual(1.5f, visual.localPosition.y, 0.05f);
            Assert.AreEqual(5000 - 300, TeamState.Get(0).Wallet.Credits);
        }

        [UnityTest]
        public IEnumerator Cancelled_site_refunds_paid_and_frees_slot()
        {
            yield return null;
            Assert.IsTrue(Builder.TryPlace(0, TestData.Building("power"), PowerSpot, out var site));
            var cs = site.GetComponent<ConstructionSite>();
            Time.timeScale = 4f;
            float t = 0;
            while (t < 2f) { t += Time.deltaTime; yield return null; }
            Assert.Greater(cs.Progress.Paid, 0);
            Assert.Less(TeamState.Get(0).Wallet.Credits, 5000);
            Assert.IsTrue(Builder.CancelSite(0));
            Assert.IsFalse(Builder.HasActiveSite(0), "slot free at once");
            Assert.IsFalse(Builder.CancelSite(0), "second cancel does nothing");
            Assert.AreEqual(5000, TeamState.Get(0).Wallet.Credits);
            yield return null;
            Assert.IsTrue(site == null, "site removed");
            Assert.AreEqual(5000, TeamState.Get(0).Wallet.Credits, "no payment after cancel");
        }

        [UnityTest]
        public IEnumerator Buildings_cannot_block_an_exit_pad()
        {
            yield return null;
            BuildingFactory.Spawn(TestData.Building("refinery"), 0, new Vector3(10, 0, 10), false);
            yield return null;
            var power = TestData.Building("power");
            // Refinery spans z 7.5..12.5 and docks trucks at z 5.5: a power plant just below covers the dock.
            Assert.AreEqual(PlacementResult.Overlap, Builder.CheckFootprint(0, power, new Vector3(10, 0, 5), false, null));
            Assert.AreEqual(PlacementResult.Ok, Builder.CheckFootprint(0, power, new Vector3(16, 0, 10), false, null));
            // A new refinery may not put its own dock inside an existing building.
            Assert.AreEqual(PlacementResult.Overlap,
                Builder.CheckFootprint(0, TestData.Building("refinery"), new Vector3(10, 0, 18.5f), false, null));
        }

        [UnityTest]
        public IEnumerator Second_site_rejected_while_first_builds()
        {
            yield return null;
            Assert.IsTrue(Builder.TryPlace(0, TestData.Building("power"), PowerSpot, out _));
            Assert.AreEqual(PlacementResult.Busy, Builder.CanPlace(0, TestData.Building("power"), new Vector3(-15, 0, -8)));
        }

        [UnityTest]
        public IEnumerator No_hq_means_no_building()
        {
            Object.Destroy(hq.gameObject);
            yield return null;
            Assert.AreEqual(PlacementResult.NoHq, Builder.CanPlace(0, TestData.Building("power"), PowerSpot));
        }

        [UnityTest]
        public IEnumerator Missing_requirement_rejected()
        {
            yield return null;
            Assert.AreEqual(PlacementResult.MissingRequirement, Builder.CanPlace(0, TestData.Building("barracks"), PowerSpot));
        }

        [UnityTest]
        public IEnumerator Unit_in_the_way_blocks_placement()
        {
            UnitFactory.Spawn(TestUnits.Def(), 0, PowerSpot);
            yield return null;
            Assert.AreEqual(PlacementResult.Blocked, Builder.CanPlace(0, TestData.Building("power"), PowerSpot));
        }

        [UnityTest]
        public IEnumerator Destroyed_site_frees_hq_slot()
        {
            yield return null;
            Builder.TryPlace(0, TestData.Building("power"), PowerSpot, out var site);
            yield return null;
            site.Unit.Health.TakeDamage(99999);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(Builder.HasActiveSite(0));
            Assert.AreEqual(PlacementResult.Ok, Builder.CanPlace(0, TestData.Building("power"), new Vector3(-15, 0, -8)));
        }

        [UnityTest]
        public IEnumerator Site_health_grows_with_progress()
        {
            yield return null;
            Builder.TryPlace(0, TestData.Building("power"), PowerSpot, out var site);
            float start = site.Unit.Health.Current;
            yield return new WaitForSeconds(4f);
            Assert.Greater(site.Unit.Health.Fraction, 0.4f);
            Assert.Greater(site.Unit.Health.Current, start);
        }
    }
}
