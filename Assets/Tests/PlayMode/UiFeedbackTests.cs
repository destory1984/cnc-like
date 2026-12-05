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
    public class UiFeedbackTests
    {
        readonly List<UiCue> played = new List<UiCue>();
        void OnPlayed(UiCue c) => played.Add(c);

        [SetUp] public void SetUp() { played.Clear(); UiSound.Played += OnPlayed; }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            UiSound.Played -= OnPlayed;
            yield return TestScenes.UnloadIfActive("Assets/Game/Scenes/Skirmish.unity");
        }

        IEnumerator Load()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Scenes/Skirmish.unity", new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;
        }

        [Test]
        public void Clips_have_expected_lengths()
        {
            Assert.AreEqual(0.04f, UiSound.Clip(UiCue.Click).length, 0.005f);
            Assert.AreEqual(0.15f, UiSound.Clip(UiCue.Deny).length, 0.005f);
            Assert.AreEqual(0.12f, UiSound.Clip(UiCue.Place).length, 0.005f);
            Assert.AreEqual(0.12f, UiSound.Clip(UiCue.Coin).length, 0.005f);
        }

        [UnityTest]
        public IEnumerator Batch_runs_are_silent()
        {
            yield return Load();
            var src = Object.FindAnyObjectByType<UiSound>().GetComponent<AudioSource>();
            Assert.IsNotNull(src);
            Assert.AreEqual(Application.isBatchMode, src.mute, "no sound on the speakers during automated runs");
        }

        [UnityTest]
        public IEnumerator Failed_unit_click_denies()
        {
            yield return Load();
            var bar = Object.FindAnyObjectByType<Sidebar>();
            var rifle = TestData.Unit("rifle");
            Assert.IsFalse(bar.PressUnit(rifle), "no barracks yet");
            Assert.Contains(UiCue.Deny, played);
            Assert.IsTrue(bar.IsDenied(rifle));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsFalse(bar.IsDenied(rifle), "flash is short");
        }

        [UnityTest]
        public IEnumerator Failed_building_click_denies_and_ok_clicks()
        {
            yield return Load();
            var bar = Object.FindAnyObjectByType<Sidebar>();
            Assert.IsFalse(bar.PressBuilding(TestData.Building("barracks")), "needs power");
            Assert.Contains(UiCue.Deny, played);
            played.Clear();
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.IsTrue(bar.PressBuilding(TestData.Building("power")));
            Assert.Contains(UiCue.Click, played);
            Assert.IsTrue(InputGate.PlacementActive, "ghost started");
        }

        [UnityTest]
        public IEnumerator Placing_plays_place()
        {
            yield return Load();
            var ghost = Object.FindAnyObjectByType<PlacementGhost>();
            var hq = TeamState.Get(0).Buildings.First(b => b.Def.kind == BuildingKind.HQ).transform.position;
            ghost.Begin(TestData.Building("power"));
            Assert.IsFalse(ghost.TryPlaceAt(hq), "on top of the hq");
            Assert.Contains(UiCue.Deny, played);
            Assert.IsTrue(ghost.TryPlaceAt(hq + new Vector3(8, 0, 0)));
            Assert.Contains(UiCue.Place, played);
        }
    }
}
#endif
