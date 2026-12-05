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
    public class InputConflictTests
    {
        const string ScenePath = "Assets/Game/Scenes/Skirmish.unity";
        Minimap map;
        PlacementGhost ghost;
        CommandController cmd;
        SelectionController sel;

        [UnityTearDown] public IEnumerator TearDown() => TestScenes.UnloadIfActive(ScenePath);

        IEnumerator Load()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            map = Object.FindAnyObjectByType<Minimap>();
            ghost = Object.FindAnyObjectByType<PlacementGhost>();
            cmd = Object.FindAnyObjectByType<CommandController>();
            sel = Object.FindAnyObjectByType<SelectionController>();
            foreach (var ai in Object.FindObjectsByType<AiController>(FindObjectsSortMode.None)) ai.enabled = false;
        }

        static BuildingDef Power() => TestData.Building("power");

        Unit SelectOwnDrone()
        {
            var setup = Object.FindAnyObjectByType<SkirmishSetup>();
            var drone = UnitFactory.Spawn(TestData.Unit("drone"), 0, setup.team0Base + new Vector3(8, 0, 8));
            sel.Selection.Replace(new[] { drone });
            return drone;
        }

        [UnityTest]
        public IEnumerator Minimap_right_click_cancels_placement()
        {
            yield return Load();
            SelectOwnDrone();
            ghost.Begin(Power());
            Assert.IsTrue(InputGate.PlacementActive);
            map.HandleClick(map.ScreenRect.center, 1);
            Assert.IsFalse(InputGate.PlacementActive, "right-click cancels placing");
            Assert.IsNull(GameObject.Find("CommandMarker"), "and gives no move order");
        }

        [UnityTest]
        public IEnumerator Minimap_right_click_cancels_strike_targeting()
        {
            yield return Load();
            SelectOwnDrone();
            Assert.IsTrue(cmd.BeginStrikeTargeting());
            map.HandleClick(map.ScreenRect.center, 1);
            Assert.IsFalse(InputGate.TargetingActive, "right-click cancels aiming");
            Assert.IsNull(GameObject.Find("CommandMarker"), "and gives no move order");
        }

        [UnityTest]
        public IEnumerator Placement_and_targeting_never_both_active()
        {
            yield return Load();
            SelectOwnDrone();
            Assert.IsTrue(cmd.BeginStrikeTargeting());
            ghost.Begin(Power());
            Assert.IsTrue(InputGate.PlacementActive);
            Assert.IsFalse(InputGate.TargetingActive, "placing ends aiming");
            Assert.IsTrue(cmd.BeginStrikeTargeting());
            Assert.IsFalse(InputGate.PlacementActive, "aiming ends placing");
            Assert.IsTrue(InputGate.TargetingActive);
        }

        [UnityTest]
        public IEnumerator Minimap_drag_ends_without_mouse_up()
        {
            yield return Load();
            map.BeginDrag();
            Assert.IsTrue(map.Dragging);
            map.EndDragIfReleased(leftHeld: true);
            Assert.IsTrue(map.Dragging, "still held");
            map.EndDragIfReleased(leftHeld: false);
            Assert.IsFalse(map.Dragging, "a release the minimap never saw still ends the drag");
        }

        [UnityTest]
        public IEnumerator Right_click_that_already_cancelled_placing_gives_no_order()
        {
            yield return Load();
            SelectOwnDrone();
            ghost.Begin(Power());
            // The ghost's own Update sees the right button first and backs out...
            ghost.Cancel();
            // ...then the minimap gets the same click in OnGUI later that frame.
            map.HandleClick(map.ScreenRect.center, 1);
            Assert.IsNull(GameObject.Find("CommandMarker"), "the click that cancelled placing is not also a move order");
        }
    }
}
#endif
