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
    public class SkirmishTests
    {
        const string ScenePath = "Assets/Game/Scenes/Skirmish.unity";

        IEnumerator Load()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;
        }

        [UnityTearDown] public IEnumerator TearDown() => TestScenes.UnloadIfActive(ScenePath);

        static Building Hq(int team) => TeamState.Get(team).Buildings.First(b => b.Def.kind == BuildingKind.HQ);

        /// <summary>First spot on rings around the HQ where the building can go.</summary>
        static Vector3 FindSpot(int team, BuildingDef def)
        {
            var c = Hq(team).transform.position;
            for (float r = 8f; r < 20f; r += 1.5f)
                for (int a = 0; a < 24; a++)
                {
                    float ang = a * Mathf.PI * 2f / 24f;
                    var p = c + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * r;
                    p = new Vector3(Mathf.Round(p.x * 2f) / 2f, 0, Mathf.Round(p.z * 2f) / 2f);
                    if (Builder.CanPlace(team, def, p) == PlacementResult.Ok) return p;
                }
            Assert.Fail($"no spot for {def.id}");
            return default;
        }

        static IEnumerator BuildAndWait(int team, BuildingDef def)
        {
            Assert.IsTrue(Builder.TryPlace(team, def, FindSpot(team, def), out var site), def.id);
            float t = 0;
            while (t < 90f && site != null && !site.IsComplete) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(site != null && site.IsComplete, $"{def.id} finished");
        }

        static BuildingDef Def(string id) => TestData.Building(id);

        [UnityTest]
        public IEnumerator Skirmish_starts_with_hq_truck_and_money()
        {
            yield return Load();
            for (int team = 0; team < 2; team++)
            {
                Assert.AreEqual(1, TeamState.Get(team).HqCount, $"team {team} hq");
                Assert.AreEqual(1, UnitRegistry.All.Count(u => u.Team == team && u.Def.id == "harvester"), $"team {team} truck");
                Assert.AreEqual(2500, TeamState.Get(team).Wallet.Credits, $"team {team} money");
            }
            Assert.GreaterOrEqual(MineralField.All.Count, 32);
        }

        [UnityTest]
        public IEnumerator Scripted_opening_produces_a_rifle()
        {
            yield return Load();
            int delivered = 0;
            System.Action<int, int, Vector3> onDelivered = (team, amount, pos) => { if (team == 0) delivered += amount; };
            Harvester.Delivered += onDelivered;
            try
            {
                Time.timeScale = 4f;
                yield return BuildAndWait(0, Def("power"));
                yield return BuildAndWait(0, Def("refinery"));
                yield return BuildAndWait(0, Def("barracks"));
                Assert.IsTrue(Production.TryQueue(0, TestData.Unit("rifle")));
                float t = 0;
                while (t < 120f && (!UnitRegistry.All.Any(u => u.Team == 0 && u.Def.id == "rifle") || delivered == 0))
                { t += Time.deltaTime; yield return null; }
                Assert.IsTrue(UnitRegistry.All.Any(u => u.Team == 0 && u.Def.id == "rifle"), "rifle produced");
                Assert.Greater(delivered, 0, "harvesters delivered");

                var cam = Camera.main;
                cam.GetComponent<RtsCameraController>().JumpTo(Hq(0).transform.position);
                yield return null;
                string path = Path.Combine(Application.dataPath, "..", "TestResults", "skirmish-base.png");
                SandboxCapture.SavePng(cam, 1600, 900, path);
                Assert.IsTrue(File.Exists(path));
            }
            finally { Harvester.Delivered -= onDelivered; }
        }

        [UnityTest]
        public IEnumerator Invalid_placement_spends_nothing()
        {
            yield return Load();
            int before = TeamState.Get(0).Wallet.Credits;
            Assert.IsFalse(Builder.TryPlace(0, Def("power"), Hq(0).transform.position, out _));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(before, TeamState.Get(0).Wallet.Credits);
        }

        [UnityTest]
        public IEnumerator Click_that_ends_placement_does_not_reach_the_world()
        {
            yield return Load();
            var ghost = Object.FindAnyObjectByType<PlacementGhost>();
            ghost.Begin(Def("power"));
            ghost.Cancel();
            Assert.IsTrue(InputGate.BlocksWorld(new Vector2(Screen.width * 0.4f, Screen.height * 0.6f)), "same frame");
            yield return null;
            Assert.IsFalse(InputGate.BlocksWorld(new Vector2(Screen.width * 0.4f, Screen.height * 0.6f)), "next frame");
        }

        [UnityTest]
        public IEnumerator Skirmish_has_fog_minimap_panel_and_sound()
        {
            yield return Load();
            Assert.AreEqual(1, Object.FindObjectsByType<FogOfWar>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<FogPresenter>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<Minimap>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<InfoPanel>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<UiSound>(FindObjectsSortMode.None).Length);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(FogOfWar.Active.IsUnitVisibleTo(0, Hq(0).Unit));
            Assert.IsFalse(FogOfWar.Active.IsUnitVisibleTo(0, Hq(1).Unit), "enemy base starts in the fog");
            Assert.IsFalse(FogPresenter.ShownToLocal(Hq(1).Unit));
            Assert.IsTrue(FogOfWar.Active.Grid(0).IsExplored(SkirmishSetup.ClusterCenters[0]), "own start minerals are known");
            Assert.IsTrue(FogOfWar.Active.Grid(0).IsExplored(SkirmishSetup.ClusterCenters[1]), "own start minerals are known");
            Assert.IsFalse(FogOfWar.Active.Grid(0).IsExplored(SkirmishSetup.ClusterCenters[2]), "enemy minerals are not");

            var cam = Camera.main;
            cam.GetComponent<RtsCameraController>().JumpTo(Hq(0).transform.position + new Vector3(12, 0, 12));
            yield return null;
            string path = Path.Combine(Application.dataPath, "..", "TestResults", "skirmish-fog.png");
            SandboxCapture.SavePng(cam, 1600, 900, path);
            Assert.IsTrue(File.Exists(path));
        }

        [UnityTest]
        public IEnumerator Sidebar_and_ghost_exist_and_ghost_blocks_world_clicks()
        {
            yield return Load();
            var ghost = Object.FindAnyObjectByType<PlacementGhost>();
            Assert.IsNotNull(Object.FindAnyObjectByType<Sidebar>());
            Assert.IsNotNull(ghost);
            ghost.Begin(Def("power"));
            Assert.IsTrue(InputGate.PlacementActive);
            ghost.Cancel();
            Assert.IsFalse(InputGate.PlacementActive);
        }
    }
}
#endif
