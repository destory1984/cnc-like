using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class MatchTests
    {
        GameObject arena, matchGo;
        MatchController match;
        int endedCount;
        MatchOutcome lastEnded;
        void OnEnded(MatchOutcome o) { endedCount++; lastEnded = o; }

        [SetUp]
        public void SetUp()
        {
            TeamState.ResetAll();
            arena = TestArena.Build();
            CombatRules.Table = TestData.Table;
            Builder.MapBounds = new Rect(-30, -30, 60, 60);
            endedCount = 0;
            MatchController.Ended += OnEnded;
        }

        [TearDown]
        public void TearDown()
        {
            MatchController.Ended -= OnEnded;
            if (matchGo != null) Object.Destroy(matchGo);
            TestUnits.ClearAll();
            Object.Destroy(arena);
            TeamState.ResetAll();
            Time.timeScale = 1f;
            InputGate.MatchOver = false;
        }

        void StartMatch()
        {
            matchGo = new GameObject("Match");
            match = matchGo.AddComponent<MatchController>();
        }

        static Building Hq(int team, Vector3 at) => BuildingFactory.Spawn(TestData.Building("hq"), team, at, false);

        static IEnumerator Grace() { yield return new WaitForSecondsRealtime(MatchController.GraceSeconds + 0.2f); }

        [UnityTest]
        public IEnumerator Destroying_last_enemy_building_wins()
        {
            Hq(0, new Vector3(-15, 0, -15));
            var enemy = Hq(1, new Vector3(15, 0, 15));
            StartMatch();
            yield return Grace();
            Assert.AreEqual(MatchOutcome.Ongoing, match.Outcome);
            enemy.Unit.Health.TakeDamage(1e6f);
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(MatchOutcome.Victory, match.Outcome);
            Assert.AreEqual(1, endedCount, "raised once");
            Assert.AreEqual(MatchOutcome.Victory, lastEnded);
            Assert.IsTrue(InputGate.MatchOver);
            yield return new WaitForSecondsRealtime(MatchController.SlowSeconds + 0.3f);
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "the battle freezes behind the result");
            Assert.AreEqual(1, endedCount);
        }

        [UnityTest]
        public IEnumerator Losing_own_buildings_loses()
        {
            var own = Hq(0, new Vector3(-15, 0, -15));
            Hq(1, new Vector3(15, 0, 15));
            StartMatch();
            yield return Grace();
            own.Unit.Health.TakeDamage(1e6f);
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(MatchOutcome.Defeat, match.Outcome);
        }

        [UnityTest]
        public IEnumerator Cancelled_last_site_loses()
        {
            Hq(0, new Vector3(-15, 0, -15));
            var site = BuildingFactory.Spawn(TestData.Building("power"), 1, new Vector3(15, 0, 15), true);
            site.gameObject.AddComponent<ConstructionSite>().Init(site);
            StartMatch();
            yield return Grace();
            Assert.AreEqual(MatchOutcome.Ongoing, match.Outcome, "a rising site keeps a side alive");
            Assert.IsTrue(Builder.CancelSite(1));
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(MatchOutcome.Victory, match.Outcome);
        }

        [UnityTest]
        public IEnumerator Mcv_alone_does_not_keep_team_alive()
        {
            Hq(0, new Vector3(-15, 0, -15));
            UnitFactory.Spawn(TestData.Unit("mcv"), 1, new Vector3(15, 0, 15));
            StartMatch();
            yield return Grace();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(MatchOutcome.Victory, match.Outcome);
        }

        [UnityTest]
        public IEnumerator Stats_count_production_and_losses()
        {
            Hq(0, new Vector3(-15, 0, -15));
            var barracks = BuildingFactory.Spawn(TestData.Building("barracks"), 0, new Vector3(-15, 0, -5), false);
            Hq(1, new Vector3(15, 0, 15));
            var tank = UnitFactory.Spawn(TestData.Unit("tank"), 1, new Vector3(20, 0, 5));
            TeamState.Get(0).Wallet.Add(1000);
            StartMatch();
            yield return null;
            Assert.IsTrue(barracks.GetComponent<Producer>().Enqueue(TestData.Unit("rifle")));
            Time.timeScale = 4f;
            float t = 0;
            while (t < 30f && match.Stats.Built[0] == 0) { t += Time.deltaTime; yield return null; }
            Time.timeScale = 1f;
            tank.Health.TakeDamage(1e6f);
            yield return null;
            Assert.AreEqual(1, match.Stats.Built[0]);
            Assert.AreEqual(1, match.Stats.Lost[1]);
            Assert.AreEqual(0, match.Stats.BuildingsLost[1]);
        }

        [UnityTest]
        public IEnumerator Disabled_referee_unfreezes_the_game()
        {
            var mine = Hq(0, new Vector3(-15, 0, -15));
            var theirs = Hq(1, new Vector3(15, 0, 15));
            StartMatch();
            yield return null;
            theirs.Unit.Health.TakeDamage(1e7f);
            yield return null;
            match.Check();
            yield return new WaitForSecondsRealtime(MatchController.SlowSeconds + 0.2f);
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "setup: the battle has stopped");
            match.enabled = false;
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "time runs again");
            Assert.IsFalse(InputGate.MatchOver, "and input is back");
        }
    }
}
