using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class ProducerTests
    {
        GameObject arena;

        [SetUp]
        public void SetUp()
        {
            TeamState.ResetAll();
            arena = TestArena.Build();
            BuildingFactory.Spawn(TestData.Building("hq"), 0, new Vector3(-15, 0, -15), false);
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

        static int Rifles() => UnitRegistry.All.Count(u => u != null && u.Team == 0 && u.Def.id == "rifle");

        [UnityTest]
        public IEnumerator Barracks_produces_rifle_at_exit_and_moves_to_rally()
        {
            var barracks = BuildingFactory.Spawn(TestData.Building("barracks"), 0, new Vector3(-6, 0, -15), false);
            yield return null;
            Assert.IsTrue(Production.TryQueue(0, TestData.Unit("rifle")));
            Time.timeScale = 3f;
            float t = 0;
            while (t < 8f && Rifles() == 0) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(1, Rifles());
            var rifle = UnitRegistry.All.First(u => u.Def.id == "rifle");
            var producer = barracks.GetComponent<Producer>();
            t = 0;
            while (t < 6f && rifle.Mover.IsMoving) { t += Time.deltaTime; yield return null; }
            Assert.Less(Vector3.Distance(rifle.transform.position, producer.RallyPoint), 1.5f);
        }

        [UnityTest]
        public IEnumerator Production_TryQueue_picks_shortest_queue()
        {
            var a = BuildingFactory.Spawn(TestData.Building("barracks"), 0, new Vector3(-6, 0, -15), false);
            var b = BuildingFactory.Spawn(TestData.Building("barracks"), 0, new Vector3(-15, 0, -6), false);
            yield return null;
            for (int i = 0; i < 3; i++) Assert.IsTrue(Production.TryQueue(0, TestData.Unit("rifle")));
            var counts = new[] { a, b }.Select(x => x.GetComponent<Producer>().Queue.Items.Count).OrderBy(c => c).ToArray();
            CollectionAssert.AreEqual(new[] { 1, 2 }, counts);
        }

        [UnityTest]
        public IEnumerator TryQueue_fails_without_a_producer()
        {
            yield return null;
            Assert.IsFalse(Production.TryQueue(0, TestData.Unit("tank")));
        }

        [UnityTest]
        public IEnumerator Producer_destroyed_mid_build_no_exception()
        {
            var barracks = BuildingFactory.Spawn(TestData.Building("barracks"), 0, new Vector3(-6, 0, -15), false);
            yield return null;
            Production.TryQueue(0, TestData.Unit("rifle"));
            yield return new WaitForSeconds(1f);
            barracks.Unit.Health.TakeDamage(99999);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0, Rifles());
        }

        [UnityTest]
        public IEnumerator Incomplete_building_does_not_produce()
        {
            var barracks = BuildingFactory.Spawn(TestData.Building("barracks"), 0, new Vector3(-6, 0, -15), true);
            yield return null;
            Assert.IsFalse(Production.TryQueue(0, TestData.Unit("rifle")), "unfinished barracks is not offered");
            var producer = barracks.GetComponent<Producer>();
            producer.Enqueue(TestData.Unit("rifle"));
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0f, producer.Queue.CurrentFraction);
        }
    }
}
