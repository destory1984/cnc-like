using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Game.EditorTools
{
    /// <summary>Builds Assets/Game/Scenes/Sandbox.unity: a 200x200 test battlefield.</summary>
    public static class SandboxSceneBuilder
    {
        public const string ScenePath = "Assets/Game/Scenes/Sandbox.unity";
        const string MatDir = "Assets/Game/Materials";

        public static void Build()
        {
            var (scene, surface, cam) = CreateWorld(new Vector3(45, 0, 45), new Vector3[0]);

            var game = new GameObject("Game");
            var sel = game.AddComponent<SelectionController>();
            sel.cam = cam;
            var cmd = game.AddComponent<CommandController>();
            cmd.selection = sel;
            cmd.cam = cam;
            game.AddComponent<ImpactEffects>();
            var spawner = game.AddComponent<SandboxSpawner>();
            spawner.surface = surface;
            spawner.damageTable = AssetDatabase.LoadAssetAtPath<DamageTable>(DefaultDataBuilder.TablePath);
            spawner.feedback = AssetDatabase.LoadAssetAtPath<FeedbackConfig>(DefaultDataBuilder.FeedbackPath);
            string[] order = { "rifle", "at_inf", "tank", "aa", "arty", "heli", "drone" };
            spawner.unitTypes = order
                .Select(id => AssetDatabase.LoadAssetAtPath<UnitDef>($"{DefaultDataBuilder.UnitsDir}/{id}.asset"))
                .ToArray();
            if (spawner.unitTypes.Any(u => u == null) || spawner.damageTable == null || spawner.feedback == null)
            {
                Debug.LogError("SandboxSceneBuilder: run DefaultDataBuilder.Build first");
                EditorApplication.Exit(1);
                return;
            }

            bool skirmishListed = EditorBuildSettings.scenes.Any(sc => sc.path == SkirmishSceneBuilder.ScenePath);
            SaveAndRegister(scene, ScenePath, skirmishListed ? 1 : 0);
            Debug.Log("SandboxSceneBuilder: done");
        }

        /// <summary>Light, ground, ridge, rocks, NavMesh surface and RTS camera shared by the sandbox and skirmish scenes.</summary>
        static bool RockSpotFree(Vector2 p, Vector3[] keepClear) =>
            Mathf.Abs(p.y - 100) >= 8 && Vector2.Distance(p, new Vector2(30, 30)) >= 25
            && Vector2.Distance(p, new Vector2(170, 170)) >= 25
            && !keepClear.Any(k => Vector2.Distance(p, new Vector2(k.x, k.z)) < 10);

        internal static (UnityEngine.SceneManagement.Scene scene, NavMeshSurface surface, Camera cam) CreateWorld(Vector3 camFocus, Vector3[] keepClear)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Game/Scenes")) AssetDatabase.CreateFolder("Assets/Game", "Scenes");
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Game", "Materials");
            var groundMat = Mat("Ground", new Color(0.29f, 0.31f, 0.2f));
            var rockMat = Mat("Rock", new Color(0.42f, 0.4f, 0.37f));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.47f, 0.5f);

            var terrain = new GameObject("Terrain");
            Box(terrain, "Ground", new Vector3(100, -0.5f, 100), new Vector3(200, 1, 200), groundMat);
            // A ridge across the middle with two 8-wide gaps (chokepoints).
            Box(terrain, "RidgeA", new Vector3(28, 1.5f, 100), new Vector3(56, 3, 2), rockMat);
            Box(terrain, "RidgeB", new Vector3(100, 1.5f, 100), new Vector3(72, 3, 2), rockMat);
            Box(terrain, "RidgeC", new Vector3(172, 1.5f, 100), new Vector3(56, 3, 2), rockMat);
            // Rocks come in pairs mirrored through the map centre, so neither start position is favoured.
            var rnd = new System.Random(7);
            int placed = 0;
            for (int i = 0; placed < 6 && i < 60; i++)
            {
                float x = 20 + (float)rnd.NextDouble() * 160, z = 20 + (float)rnd.NextDouble() * 160;
                float s = 2 + (float)rnd.NextDouble() * 4;
                var p = new Vector2(x, z);
                var m = new Vector2(200 - x, 200 - z);
                if (!RockSpotFree(p, keepClear) || !RockSpotFree(m, keepClear) || Vector2.Distance(p, m) < 10) continue;
                Box(terrain, $"Rock{placed}", new Vector3(x, s * 0.5f, z), new Vector3(s, s, s * 1.3f), rockMat);
                Box(terrain, $"Rock{placed}M", new Vector3(m.x, s * 0.5f, m.y), new Vector3(s, s, s * 1.3f), rockMat);
                placed++;
            }
            var surface = terrain.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.farClipPlane = 400f;
            cam.backgroundColor = new Color(0.55f, 0.62f, 0.68f);
            var rot = Quaternion.Euler(RtsCameraController.Pitch, RtsCameraController.Yaw, 0f);
            float dist = 30f / Mathf.Sin(RtsCameraController.Pitch * Mathf.Deg2Rad);
            camGo.transform.SetPositionAndRotation(camFocus - rot * Vector3.forward * dist, rot);
            camGo.AddComponent<RtsCameraController>();
            camGo.AddComponent<CameraShake>();
            camGo.AddComponent<AudioListener>();
            return (scene, surface, cam);
        }

        /// <summary>Saves the scene and puts it at the given index of the build settings.</summary>
        internal static void SaveAndRegister(UnityEngine.SceneManagement.Scene scene, string path, int index)
        {
            EditorSceneManager.SaveScene(scene, path);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes.Where(s => s.path != path));
            list.Insert(Mathf.Min(index, list.Count), new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
        }

        internal static Material Mat(string name, Color c)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        internal static void Box(GameObject parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(parent.transform, false);
            b.transform.position = pos;
            b.transform.localScale = scale;
            b.GetComponent<Renderer>().sharedMaterial = mat;
            b.isStatic = true;
        }
    }
}
