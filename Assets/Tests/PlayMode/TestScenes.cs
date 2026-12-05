using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    /// <summary>Cleanup for tests that load a game scene: later tests must not inherit its systems.</summary>
    public static class TestScenes
    {
        /// <summary>
        /// Unloads the active scene if it is the given one. A Skirmish scene left behind keeps its
        /// MatchController, which ends the "match" when a later test clears the teams and freezes time.
        /// </summary>
        public static IEnumerator UnloadIfActive(string path)
        {
            Time.timeScale = 1f;
            InputGate.MatchOver = false;
            var loaded = SceneManager.GetActiveScene();
            if (loaded.path == path)
            {
                var empty = SceneManager.CreateScene("AfterScene" + Time.frameCount);
                SceneManager.SetActiveScene(empty);
                yield return SceneManager.UnloadSceneAsync(loaded);
            }
            TeamState.ResetAll();
        }
    }
}
