using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class DeployTests
    {
        GameObject arena;

        [SetUp]
        public void SetUp()
        {
            TeamState.ResetAll();
            arena = TestArena.Build();
            Builder.MapBounds = new Rect(-30, -30, 60, 60);
        }

        [TearDown]
        public void TearDown()
        {
            TestUnits.ClearAll();
            Object.Destroy(arena);
            TeamState.ResetAll();
        }

        [UnityTest]
        public IEnumerator Mcv_deploys_into_complete_hq()
        {
            var mcv = UnitFactory.Spawn(TestData.Unit("mcv"), 0, new Vector3(-15, 0, -15));
            yield return null;
            Assert.AreEqual(PlacementResult.Ok, mcv.GetComponent<Deployer>().TryDeploy());
            yield return null;
            Assert.IsTrue(mcv == null, "vehicle removed");
            Assert.AreEqual(1, TeamState.Get(0).HqCount);
        }

        [UnityTest]
        public IEnumerator Deploy_refused_on_top_of_building()
        {
            BuildingFactory.Spawn(TestData.Building("power"), 0, new Vector3(-15, 0, -15), false);
            var mcv = UnitFactory.Spawn(TestData.Unit("mcv"), 0, new Vector3(-11, 0, -15));
            yield return null;
            Assert.AreEqual(PlacementResult.Overlap, mcv.GetComponent<Deployer>().TryDeploy());
            yield return null;
            Assert.IsTrue(mcv != null, "vehicle stays");
            Assert.AreEqual(0, TeamState.Get(0).HqCount);
        }

        [UnityTest]
        public IEnumerator Hq_lost_then_mcv_restores_building()
        {
            var hq = BuildingFactory.Spawn(TestData.Building("hq"), 0, new Vector3(-15, 0, -15), false);
            yield return null;
            hq.Unit.Health.TakeDamage(99999);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(PlacementResult.NoHq, Builder.CanPlace(0, TestData.Building("power"), new Vector3(-8, 0, -15)));
            var mcv = UnitFactory.Spawn(TestData.Unit("mcv"), 0, new Vector3(-15, 0, -22));
            yield return null;
            Assert.AreEqual(PlacementResult.Ok, mcv.GetComponent<Deployer>().TryDeploy());
            yield return null;
            Assert.AreEqual(PlacementResult.Ok, Builder.CanPlace(0, TestData.Building("power"), new Vector3(-8, 0, -22)));
        }
    }
}
