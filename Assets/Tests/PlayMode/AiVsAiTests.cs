#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>Spec goal 1: a match on the real map runs from the start to a winner.</summary>
    public class AiVsAiTests
    {
        const string ScenePath = "Assets/Game/Scenes/Skirmish.unity";
        const float GameMinutes = 40f;
        const float Speed = 10f;

        [UnityTearDown] public IEnumerator TearDown() => TestScenes.UnloadIfActive(ScenePath);

        static int Army(int team) => UnitRegistry.All.Count(u => u != null && u.Team == team && !u.IsBuilding
            && !u.Health.IsDead && u.Def.weapon != null && u.GetComponent<Harvester>() == null);

        static string Buildings(int team) => string.Join(",", TeamState.Get(team).Buildings
            .Where(b => b != null && !b.Unit.Health.IsDead).GroupBy(b => b.Def.id).Select(g => $"{g.Key}x{g.Count()}"));

        static bool HasFactory(int team) => TeamState.Get(team).Buildings.Any(b => b != null && b.IsComplete && b.Def.id == "factory");

        [UnityTest, Timeout(900000)]
        public IEnumerator Two_ais_finish_a_match()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;

            var enemyAi = Object.FindAnyObjectByType<AiController>();
            var setup = Object.FindAnyObjectByType<SkirmishSetup>();
            var go = new GameObject("AI-team0");
            go.SetActive(false);
            var ours = go.AddComponent<AiController>();
            ours.team = 0;
            ours.basePos = setup.team0Base;
            ours.buildings = enemyAi.buildings;
            ours.units = enemyAi.units;
            go.SetActive(true);
            var match = MatchController.Active;
            Assert.IsNotNull(match);

            var timeline = new StringBuilder("[\n");
            bool[] factory = new bool[2];
            int[] peakArmy = new int[2];
            float[] hoard = new float[2], worstHoard = new float[2];
            float t = 0f, nextLog = 0f;
            try
            {
                Time.timeScale = Speed;
                while (t < GameMinutes * 60f && match.Outcome == MatchOutcome.Ongoing)
                {
                    t += Time.deltaTime;
                    for (int team = 0; team < 2; team++)
                    {
                        factory[team] |= HasFactory(team);
                        peakArmy[team] = Mathf.Max(peakArmy[team], Army(team));
                        // Review focus 3: money piling up while the army stays small.
                        hoard[team] = TeamState.Get(team).Wallet.Credits > 3000 && Army(team) < 8 ? hoard[team] + Time.deltaTime : 0f;
                        worstHoard[team] = Mathf.Max(worstHoard[team], hoard[team]);
                    }
                    if (t >= nextLog)
                    {
                        nextLog += 60f;
                        timeline.Append($"  {{\"minute\": {t / 60f:F0}, " +
                            $"\"t0\": {{\"credits\": {TeamState.Get(0).Wallet.Credits}, \"army\": {Army(0)}, \"buildings\": \"{Buildings(0)}\"}}, " +
                            $"\"t1\": {{\"credits\": {TeamState.Get(1).Wallet.Credits}, \"army\": {Army(1)}, \"buildings\": \"{Buildings(1)}\"}}}},\n");
                    }
                    yield return null;
                }
            }
            finally
            {
                Time.timeScale = 1f;
                timeline.Append($"  {{\"end_minute\": {t / 60f:F1}, \"outcome_for_team0\": \"{match.Outcome}\", " +
                    $"\"peak_army\": [{peakArmy[0]}, {peakArmy[1]}], \"worst_hoard_s\": [{worstHoard[0]:F0}, {worstHoard[1]:F0}], \"factory\": [{factory[0].ToString().ToLower()}, {factory[1].ToString().ToLower()}]}}\n]\n");
                string path = Path.Combine(Application.dataPath, "..", "TestResults", "ai-vs-ai.json");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, timeline.ToString());
            }

            Assert.AreNotEqual(MatchOutcome.Ongoing, match.Outcome, $"no winner after {GameMinutes} game minutes; see TestResults/ai-vs-ai.json");
            Assert.IsTrue(factory[0] && factory[1], "both sides built a factory");
            Assert.GreaterOrEqual(peakArmy[0], 8, "team 0 raised an army");
            Assert.GreaterOrEqual(peakArmy[1], 8, "team 1 raised an army");
            Assert.Less(worstHoard[0], 180f, "team 0 sat on over 3000 credits with a small army");
            Assert.Less(worstHoard[1], 180f, "team 1 sat on over 3000 credits with a small army");
        }
    }
}
#endif
