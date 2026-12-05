#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class AiSkirmishTests
    {
        const string ScenePath = "Assets/Game/Scenes/Skirmish.unity";

        static IEnumerator Load()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
        }

        /// <summary>Later tests build their own arenas; the skirmish world and its AI army must not linger.</summary>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            var skirmish = SceneManager.GetActiveScene();
            var empty = SceneManager.CreateScene("AfterAiSkirmish");
            SceneManager.SetActiveScene(empty);
            if (skirmish.IsValid() && skirmish != empty) yield return SceneManager.UnloadSceneAsync(skirmish);
            TeamState.ResetAll();
        }

        [UnityTest]
        public IEnumerator Ai_present_in_skirmish_scene()
        {
            yield return Load();
            var ai = Object.FindAnyObjectByType<AiController>();
            Assert.IsNotNull(ai, "the opponent has a brain");
            Assert.AreEqual(1, ai.team);
            Assert.IsTrue(ai.enabled);
        }

        [UnityTest]
        public IEnumerator Ai_develops_in_skirmish()
        {
            yield return Load();
            Time.timeScale = 8f;
            float t = 0;
            while (t < 360f && !TeamState.Get(1).Buildings.Any(b => b != null && b.Def.id == "factory" && b.IsComplete)) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(TeamState.Get(1).Buildings.Any(b => b != null && b.Def.id == "factory" && b.IsComplete), $"factory done within 6 minutes (t={t:0})");
            int buildings = TeamState.Get(1).Buildings.Count(b => b != null && b.Def.kind != BuildingKind.HQ);
            Assert.GreaterOrEqual(buildings, 3, "power, refinery and more");
            var ai = Object.FindAnyObjectByType<AiController>();
            Assert.GreaterOrEqual(ai.Army.Count, 1, "an army is growing");
            LogAssert.NoUnexpectedReceived();
        }
    }
}
#endif
