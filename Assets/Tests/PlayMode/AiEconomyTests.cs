using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class AiEconomyTests
    {
        GameObject arena;
        GameObject aiGo;
        static readonly Vector3 Base = new Vector3(10, 0, 10);
        static readonly string[] BuildingIds = { "hq", "power", "refinery", "barracks", "factory", "airfield", "tower" };
        static readonly string[] UnitIds = { "rifle", "at_inf", "tank", "heli", "arty", "drone", "aa", "harvester", "mcv" };

        [SetUp]
        public void SetUp()
        {
            TeamState.ResetAll();
            arena = TestArena.Build();
            CombatRules.Table = TestData.Table;
            Builder.MapBounds = new Rect(-30, -30, 60, 60);
        }

        [TearDown]
        public void TearDown()
        {
            if (aiGo != null) Object.Destroy(aiGo);
            TestUnits.ClearAll();
            Object.Destroy(arena);
            TeamState.ResetAll();
            Time.timeScale = 1f;
        }

        AiController MakeAi(int credits)
        {
            TeamState.Get(1).Wallet.Add(credits);
            aiGo = new GameObject("AI");
            aiGo.SetActive(false);
            var ai = aiGo.AddComponent<AiController>();
            ai.team = 1;
            ai.basePos = Base;
            ai.buildings = BuildingIds.Select(TestData.Building).ToArray();
            ai.units = UnitIds.Select(TestData.Unit).ToArray();
            aiGo.SetActive(true);
            return ai;
        }

        static Building Complete(string id, Vector3 at) => BuildingFactory.Spawn(TestData.Building(id), 1, at, false);

        static int Count(string id, bool completeOnly)
        {
            int n = 0;
            foreach (var b in TeamState.Get(1).Buildings)
                if (b != null && b.Def.id == id && (!completeOnly || b.IsComplete)) n++;
            return n;
        }

        [UnityTest]
        public IEnumerator Ai_builds_power_then_refinery()
        {
            Complete("hq", Base);
            MakeAi(6000);
            Time.timeScale = 4f;
            float t = 0;
            while (t < 90f && !(Count("power", true) > 0 && Count("refinery", false) > 0)) { t += Time.deltaTime; yield return null; }
            Assert.Greater(Count("power", true), 0, "a power plant is finished");
            Assert.Greater(Count("refinery", false), 0, "a refinery is started");
        }

        [UnityTest]
        public IEnumerator Ai_produces_units_from_barracks()
        {
            Complete("hq", Base);
            Complete("power", Base + new Vector3(-9, 0, 0));
            var barracks = Complete("barracks", Base + new Vector3(0, 0, 9));
            var ai = MakeAi(3000);
            yield return null;
            for (int i = 0; i < 3; i++) ai.Tick();
            Assert.Greater(barracks.GetComponent<Producer>().Queue.Items.Count, 0, "something queued");
            Time.timeScale = 4f;
            float t = 0;
            bool infantry = false;
            while (t < 40f && !infantry)
            {
                infantry = UnitRegistry.All.Any(u => u != null && u.Team == 1 && (u.Def.id == "rifle" || u.Def.id == "at_inf"));
                t += Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(infantry, "infantry came out");
        }

        [UnityTest]
        public IEnumerator No_hq_ai_keeps_producing_without_errors()
        {
            Complete("power", Base);
            var barracks = Complete("barracks", Base + new Vector3(0, 0, 9));
            var ai = MakeAi(1000);
            yield return null;
            for (int i = 0; i < 5; i++) ai.Tick();
            Assert.IsNull(Builder.ActiveSite(1), "no site without an HQ");
            Assert.Greater(barracks.GetComponent<Producer>().Queue.Items.Count, 0);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Ai_does_not_queue_without_money()
        {
            Complete("power", Base);
            var barracks = Complete("barracks", Base + new Vector3(0, 0, 9));
            var ai = MakeAi(50);
            yield return null;
            for (int i = 0; i < 3; i++) ai.Tick();
            Assert.AreEqual(0, barracks.GetComponent<Producer>().Queue.Items.Count);
        }

        [UnityTest]
        public IEnumerator Production_saves_for_next_building()
        {
            Complete("hq", Base);
            Complete("power", Base + new Vector3(-9, 0, 0));
            Complete("refinery", Base + new Vector3(9, 0, -2));
            var barracks = Complete("barracks", Base + new Vector3(0, 0, 9));
            var ai = MakeAi(1000);
            yield return null;
            ai.Tick();
            Assert.AreEqual(0, barracks.GetComponent<Producer>().Queue.Items.Count, "saving 1500 for the factory");
            TeamState.Get(1).Wallet.Add(700);
            ai.Tick();
            Assert.Greater(barracks.GetComponent<Producer>().Queue.Items.Count, 0, "spends what is above the reserve");
        }

        [UnityTest]
        public IEnumerator Harvester_wait_does_not_block_barracks()
        {
            Complete("hq", Base);
            Complete("power", Base + new Vector3(-9, 0, 0));
            Complete("power", Base + new Vector3(-9, 0, -9));
            Complete("refinery", Base + new Vector3(9, 0, -2));
            Complete("refinery", Base + new Vector3(18, 0, -2));
            BuildingFactory.Spawn(TestData.Building("factory"), 1, Base + new Vector3(0, 0, -12), true); // still rising
            var barracks = Complete("barracks", Base + new Vector3(0, 0, 9));
            var ai = MakeAi(9000);
            yield return null;
            ai.Tick();
            Assert.Greater(barracks.GetComponent<Producer>().Queue.Items.Count, 0, "infantry while no factory can take a harvester");
        }
    }
}
