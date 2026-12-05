#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class MatchEndScreenTests
    {
        const string ScenePath = "Assets/Game/Scenes/Skirmish.unity";
        readonly List<UiCue> cues = new List<UiCue>();
        void OnCue(UiCue c) => cues.Add(c);

        [SetUp] public void SetUp() { cues.Clear(); UiSound.Played += OnCue; }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            UiSound.Played -= OnCue;
            Time.timeScale = 1f;
            InputGate.MatchOver = false;
            TestUnits.ClearAll();
            foreach (var m in Object.FindObjectsByType<MatchController>(FindObjectsSortMode.None)) Object.Destroy(m.gameObject);
            var loaded = SceneManager.GetActiveScene();
            if (loaded.path == ScenePath)
            {
                var empty = SceneManager.CreateScene("AfterMatchEnd" + Time.frameCount);
                SceneManager.SetActiveScene(empty);
                yield return SceneManager.UnloadSceneAsync(loaded);
            }
            TeamState.ResetAll();
            yield return null;
        }

        static IEnumerator LoadSkirmish()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator End_screen_shows_result_and_stats()
        {
            TeamState.ResetAll();
            var arena = TestArena.Build();
            BuildingFactory.Spawn(TestData.Building("hq"), 0, new Vector3(-15, 0, -15), false);
            var enemy = BuildingFactory.Spawn(TestData.Building("hq"), 1, new Vector3(15, 0, 15), false);
            var go = new GameObject("Match");
            var match = go.AddComponent<MatchController>();
            var screen = go.AddComponent<MatchEndScreen>();
            yield return null;
            Assert.AreEqual("", screen.Describe(), "hidden during play");
            enemy.Unit.Health.TakeDamage(1e6f);
            yield return null;
            match.Check();
            var text = screen.Describe();
            StringAssert.Contains("VICTORY", text);
            StringAssert.Contains("Time", text);
            StringAssert.Contains("Units lost", text);
            StringAssert.Contains("Buildings destroyed", text);
            Assert.Contains(UiCue.Victory, cues);
            Object.Destroy(arena);
        }

        [UnityTest]
        public IEnumerator Draw_plays_its_own_cue()
        {
            TeamState.ResetAll();
            var arena = TestArena.Build();
            var mine = BuildingFactory.Spawn(TestData.Building("hq"), 0, new Vector3(-15, 0, -15), false);
            var theirs = BuildingFactory.Spawn(TestData.Building("hq"), 1, new Vector3(15, 0, 15), false);
            var go = new GameObject("Match");
            var match = go.AddComponent<MatchController>();
            go.AddComponent<MatchEndScreen>();
            yield return null;
            mine.Unit.Health.TakeDamage(1e7f);
            theirs.Unit.Health.TakeDamage(1e7f);
            yield return null;
            match.Check();
            Assert.AreEqual(MatchOutcome.Draw, match.Outcome);
            Assert.IsFalse(cues.Contains(UiCue.Defeat), "a draw is not a defeat");
            Assert.Contains(UiCue.Draw, cues, "it has its own sound");
            Object.Destroy(arena);
        }

        [UnityTest]
        public IEnumerator Skirmish_scene_has_match_end()
        {
            yield return LoadSkirmish();
            var m = Object.FindAnyObjectByType<MatchController>();
            Assert.IsNotNull(m);
            Assert.AreEqual(0, m.localTeam);
            Assert.IsNotNull(Object.FindAnyObjectByType<MatchEndScreen>());
        }

        [UnityTest]
        public IEnumerator Play_again_restores_a_fresh_match()
        {
            yield return LoadSkirmish();
            var first = MatchController.Active;
            foreach (var b in TeamState.Get(1).Buildings.ToList()) b.Unit.Health.TakeDamage(1e6f);
            yield return null;
            first.Check();
            Assert.AreEqual(MatchOutcome.Victory, first.Outcome);
            yield return new WaitForSecondsRealtime(MatchController.SlowSeconds + 0.2f);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Object.FindAnyObjectByType<MatchEndScreen>().PressPlayAgain();
            float t = 0;
            while (t < 10f && (MatchController.Active == null || MatchController.Active == first))
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return null;
            yield return null;
            var again = MatchController.Active;
            Assert.IsNotNull(again, "scene reloaded");
            Assert.AreNotSame(first, again);
            Assert.AreEqual(MatchOutcome.Ongoing, again.Outcome);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsFalse(InputGate.MatchOver);
            Assert.IsTrue(TeamState.Get(1).Buildings.Any(b => b != null && b.Def.kind == BuildingKind.HQ), "enemy HQ is back");
            var ai = Object.FindAnyObjectByType<AiController>();
            Assert.IsTrue(ai != null && ai.enabled, "the opponent plays again");
            Assert.AreEqual(SkirmishSetup.StartingCredits, TeamState.Get(0).Wallet.Credits);
        }
    }
}
#endif
