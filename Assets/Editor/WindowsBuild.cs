using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Builds the playable game: the Skirmish scene only, to Builds/Windows/CncLike.exe.</summary>
    public static class WindowsBuild
    {
        public const string OutputPath = "Builds/Windows/CncLike.exe";

        /// <summary>Shaders the game finds by name at runtime; no asset references them, so a build strips them unless listed.</summary>
        public static readonly string[] RuntimeShaders =
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Unlit",
            "Universal Render Pipeline/Particles/Unlit",
            "Sprites/Default",
        };

        public static void Build()
        {
            PlayerSettings.productName = "CncLike";
            PlayerSettings.companyName = "destory1984";
            if (!IncludeRuntimeShaders()) { EditorApplication.Exit(1); return; }
            // A failed build must not leave an old exe behind that the smoke check would then run.
            string dir = Path.GetDirectoryName(OutputPath);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { SkirmishSceneBuilder.ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"WindowsBuild: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize / (1024 * 1024)} MB");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>Adds <see cref="RuntimeShaders"/> to Graphics Settings' Always Included Shaders.</summary>
        static bool IncludeRuntimeShaders()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var list = settings.FindProperty("m_AlwaysIncludedShaders");
            foreach (var name in RuntimeShaders)
            {
                var shader = Shader.Find(name);
                if (shader == null) { Debug.LogError($"WindowsBuild: shader not found: {name}"); return false; }
                bool listed = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) listed = true;
                if (listed) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
            settings.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            return true;
        }
    }
}
