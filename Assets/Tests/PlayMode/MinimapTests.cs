#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class MinimapTests
    {
        [UnityTearDown] public IEnumerator TearDown() => TestScenes.UnloadIfActive("Assets/Game/Scenes/Skirmish.unity");

        IEnumerator Load()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Scenes/Skirmish.unity", new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Minimap_click_moves_camera_and_blocks_world()
        {
            yield return Load();
            var map = Object.FindAnyObjectByType<Minimap>();
            Assert.IsNotNull(map);
            var center = map.ScreenRect.center;
            Assert.IsTrue(map.HandleClick(center, 0));
            var cam = Object.FindAnyObjectByType<RtsCameraController>();
            yield return null;
            Assert.Less(Vector3.Distance(cam.Focus, new Vector3(100, 0, 100)), 2f);
            // InputGate works in screen space (y up); the minimap rect is GUI space (y down).
            var screen = new Vector2(center.x, Screen.height - center.y);
            Assert.IsTrue(InputGate.BlocksWorld(screen));
            Assert.IsFalse(map.HandleClick(new Vector2(Screen.width * 0.5f, 10), 0), "outside the minimap");
        }

        [UnityTest]
        public IEnumerator Minimap_orders_stop_after_the_match()
        {
            yield return Load();
            var map = Object.FindAnyObjectByType<Minimap>();
            var sel = Object.FindAnyObjectByType<SelectionController>();
            var harvester = Object.FindObjectsByType<Harvester>(FindObjectsSortMode.None)[0].GetComponent<Unit>();
            sel.Selection.Replace(new[] { harvester });
            try
            {
                InputGate.MatchOver = true;
                Assert.IsTrue(map.HandleClick(map.ScreenRect.center, 1), "the click is still the minimap's");
                Assert.IsNull(GameObject.Find("CommandMarker"), "no move order after the match");
            }
            finally { InputGate.MatchOver = false; }
        }

        [UnityTest]
        public IEnumerator Minimap_shows_own_hq()
        {
            yield return Load();
            var map = Object.FindAnyObjectByType<Minimap>();
            yield return new WaitForSeconds(0.6f);
            var hq = SkirmishSetupBase(0);
            var px = map.PixelOf(hq);
            var c = map.Texture.GetPixel(px.x, px.y);
            Assert.Greater(c.b, c.r + 0.2f, $"hq pixel is team blue, got {c}");
        }

        static Vector3 SkirmishSetupBase(int team) => Object.FindAnyObjectByType<SkirmishSetup>() is var s && team == 0 ? s.team0Base : s.team1Base;
    }
}
#endif
