using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class HarvestTests
    {
        GameObject arena;

        [SetUp]
        public void SetUp()
        {
            TeamState.ResetAll();
            arena = TestArena.Build();
        }

        [TearDown]
        public void TearDown()
        {
            TestUnits.ClearAll();
            foreach (var f in MineralField.All.ToList()) Object.Destroy(f.gameObject);
            Object.Destroy(arena);
            TeamState.ResetAll();
            Time.timeScale = 1f;
        }

        static Harvester TheHarvester() =>
            UnitRegistry.All.Select(u => u.GetComponent<Harvester>()).First(h => h != null);

        [UnityTest]
        public IEnumerator Harvester_delivers_credits()
        {
            MineralField.Spawn(new Vector3(0, 0, -15));
            MineralField.Spawn(new Vector3(0, 0, -12.5f));
            BuildingFactory.Spawn(TestData.Building("refinery"), 0, new Vector3(-15, 0, -15), false);
            int delivered = 0;
            System.Action<int, int, Vector3> onDelivered = (team, amount, pos) => delivered += amount;
            Harvester.Delivered += onDelivered;
            try
            {
                Time.timeScale = 3f;
                float t = 0;
                while (t < 40f && TeamState.Get(0).Wallet.Credits < 200) { t += Time.deltaTime; yield return null; }
                Assert.GreaterOrEqual(TeamState.Get(0).Wallet.Credits, 200, $"after {t:0}s state {TheHarvester().State}");
                Assert.GreaterOrEqual(delivered, 200);
            }
            finally { Harvester.Delivered -= onDelivered; }
        }

        [UnityTest]
        public IEnumerator Depleted_patch_moves_to_next()
        {
            var a = MineralField.Spawn(new Vector3(-6, 0, -15));
            var b = MineralField.Spawn(new Vector3(0, 0, -15));
            a.Amount = 30;
            BuildingFactory.Spawn(TestData.Building("refinery"), 0, new Vector3(-15, 0, -15), false);
            Time.timeScale = 3f;
            float t = 0;
            while (t < 40f && b.Amount >= b.Max - 1f) { t += Time.deltaTime; yield return null; }
            Assert.Less(a.Amount, 1f);
            Assert.Less(b.Amount, b.Max - 1f, "moved on to the second patch");
        }

        [UnityTest]
        public IEnumerator Field_regrows_slowly()
        {
            var f = MineralField.Spawn(new Vector3(10, 0, -15));
            f.Amount = 0;
            yield return new WaitForSeconds(4f);
            Assert.AreEqual(2f, f.Amount, 0.5f);
        }

        [UnityTest]
        public IEnumerator Harvester_waits_when_no_refinery()
        {
            MineralField.Spawn(new Vector3(-6, 0, -15));
            var refinery = BuildingFactory.Spawn(TestData.Building("refinery"), 0, new Vector3(-15, 0, -15), false);
            Time.timeScale = 3f;
            var h = TheHarvester();
            float t = 0;
            while (t < 20f && h.State != HarvestState.Mining) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(HarvestState.Mining, h.State);
            refinery.Unit.Health.TakeDamage(99999);
            t = 0;
            while (t < 20f && h.State != HarvestState.Waiting) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(HarvestState.Waiting, h.State);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(h.GetComponent<Unit>().Mover.IsMoving);
            Assert.Greater(h.Load, 0f);
        }

        [UnityTest]
        public IEnumerator Move_order_stops_harvesting()
        {
            MineralField.Spawn(new Vector3(-6, 0, -15));
            BuildingFactory.Spawn(TestData.Building("refinery"), 0, new Vector3(-15, 0, -15), false);
            yield return null;
            var h = TheHarvester();
            CommandController.IssueMove(new[] { h.GetComponent<Unit>() }, new Vector3(-15, 0, -25));
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(HarvestState.Idle, h.State);
            Assert.Less(Vector3.Distance(h.transform.position, new Vector3(-15, 0, -25)), 2f);
        }
    }
}
