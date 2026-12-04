#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class SandboxTests
    {
        const string ScenePath = "Assets/Game/Scenes/Sandbox.unity";

        IEnumerator Load()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;
        }

        [TearDown] public void TearDown() => Time.timeScale = 1f;

        static int Count(int team) => UnitRegistry.All.Count(u => u != null && u.Team == team);

        static void SendBothToCenter()
        {
            var center = new Vector3(100, 0, 100);
            CommandController.IssueMove(UnitRegistry.All.Where(u => u.Team == 0).ToList(), center);
            CommandController.IssueMove(UnitRegistry.All.Where(u => u.Team == 1).ToList(), center);
        }

        [UnityTest]
        public IEnumerator Sandbox_loads_with_42_units()
        {
            yield return Load();
            Assert.AreEqual(42, UnitRegistry.All.Count);
            Assert.AreEqual(21, Count(0));
            Assert.AreEqual(21, Count(1));
        }

        [UnityTest]
        public IEnumerator Battle_resolves_when_sent_to_center()
        {
            yield return Load();
            Time.timeScale = 4f;
            SendBothToCenter();
            float t = 0;
            while (t < 120f && Count(0) > 0 && Count(1) > 0 && Count(0) + Count(1) >= 21)
            {
                t += Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(Count(0) == 0 || Count(1) == 0 || Count(0) + Count(1) < 21,
                $"after {t:0}s: team0={Count(0)} team1={Count(1)}");
        }

        [UnityTest]
        public IEnumerator Captures_screenshot_mid_battle()
        {
            yield return Load();
            Time.timeScale = 2f;
            SendBothToCenter();
            var cam = Camera.main;
            cam.GetComponent<RtsCameraController>().JumpTo(new Vector3(100, 0, 100));
            float t = 0;
            bool fought = false;
            System.Action<WeaponDef, Vector3> onImpact = (w, p) => fought = true;
            Projectile.Impact += onImpact;
            while (t < 60f && !(fought && t > 22f)) { t += Time.deltaTime; yield return null; }
            Projectile.Impact -= onImpact;
            Assert.IsTrue(fought, "units engaged");
            string path = Path.Combine(Application.dataPath, "..", "TestResults", "sandbox-battle.png");
            SandboxCapture.SavePng(cam, 1600, 900, path);
            Assert.IsTrue(File.Exists(path));
            Assert.Greater(new FileInfo(path).Length, 10_000);
        }

        [UnityTest]
        public IEnumerator Holds_60fps_with_42_units()
        {
            yield return Load();
            SendBothToCenter();
            float total = 0;
            int frames = 0;
            while (total < 5f) { total += Time.unscaledDeltaTime; frames++; yield return null; }
            float ms = total / frames * 1000f;
            Debug.Log($"Sandbox average frame time: {ms:0.00} ms over {frames} frames");
            Assert.Less(ms, 16.7f);
        }
    }
}
#endif
