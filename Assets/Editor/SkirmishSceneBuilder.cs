using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Builds Assets/Game/Scenes/Skirmish.unity: two bases, minerals, sidebar and placement ghost.</summary>
    public static class SkirmishSceneBuilder
    {
        public const string ScenePath = "Assets/Game/Scenes/Skirmish.unity";

        public static void Build()
        {
            var (scene, surface, cam) = SandboxSceneBuilder.CreateWorld(new Vector3(36, 0, 36), SkirmishSetup.ClusterCenters);

            var game = new GameObject("Game");
            var sel = game.AddComponent<SelectionController>();
            sel.cam = cam;
            var cmd = game.AddComponent<CommandController>();
            cmd.selection = sel;
            cmd.cam = cam;
            game.AddComponent<ImpactEffects>();

            var setup = game.AddComponent<SkirmishSetup>();
            setup.surface = surface;
            setup.damageTable = AssetDatabase.LoadAssetAtPath<DamageTable>(DefaultDataBuilder.TablePath);
            setup.feedback = AssetDatabase.LoadAssetAtPath<FeedbackConfig>(DefaultDataBuilder.FeedbackPath);
            setup.hq = B("hq");
            setup.harvester = U("harvester");
            game.AddComponent<FogOfWar>();
            game.AddComponent<FogPresenter>().cam = cam;
            var minimap = game.AddComponent<Minimap>();
            minimap.cam = cam;
            minimap.camCtl = cam.GetComponent<RtsCameraController>();
            minimap.selection = sel;
            game.AddComponent<InfoPanel>().selection = sel;
            cam.gameObject.AddComponent<UiSound>();

            var ghost = game.AddComponent<PlacementGhost>();
            ghost.cam = cam;
            var bar = game.AddComponent<Sidebar>();
            bar.ghost = ghost;
            bar.buildings = new[] { "power", "refinery", "barracks", "factory", "airfield", "tower" }.Select(B).ToArray();
            bar.infantry = new[] { "rifle", "at_inf" }.Select(U).ToArray();
            bar.vehicles = new[] { "harvester", "tank", "aa", "arty", "mcv" }.Select(U).ToArray();
            bar.air = new[] { "heli", "drone" }.Select(U).ToArray();

            game.AddComponent<MatchController>().localTeam = 0;
            game.AddComponent<MatchEndScreen>();
            game.AddComponent<SmokeRun>();

            var ai = game.AddComponent<AiController>();
            ai.team = 1;
            ai.basePos = setup.team1Base;
            ai.buildings = new[] { "hq" }.Select(B).Concat(bar.buildings).ToArray();
            ai.units = bar.infantry.Concat(bar.vehicles).Concat(bar.air).ToArray();

            bool missing = setup.damageTable == null || setup.feedback == null || setup.hq == null || setup.harvester == null
                || bar.buildings.Concat(bar.infantry).Concat(bar.vehicles).Concat(bar.air).Any(d => d == null);
            if (missing)
            {
                Debug.LogError("SkirmishSceneBuilder: run DefaultDataBuilder.Build first");
                EditorApplication.Exit(1);
                return;
            }

            SandboxSceneBuilder.SaveAndRegister(scene, ScenePath, 0);
            Debug.Log("SkirmishSceneBuilder: done");
        }

        static BuildingDef B(string id) => AssetDatabase.LoadAssetAtPath<BuildingDef>($"{DefaultDataBuilder.BuildingsDir}/{id}.asset");
        static UnitDef U(string id) => AssetDatabase.LoadAssetAtPath<UnitDef>($"{DefaultDataBuilder.UnitsDir}/{id}.asset");
    }
}
