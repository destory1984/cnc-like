using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.EditorTools
{
    /// <summary>One-time project configuration: URP asset, Input System only, linear color.</summary>
    public static class ProjectSetup
    {
        const string SettingsDir = "Assets/Game/Settings";
        const string RendererPath = SettingsDir + "/URP-Renderer.asset";
        const string AssetPath = SettingsDir + "/URP-Asset.asset";

        public static void Run()
        {
            try
            {
                if (!AssetDatabase.IsValidFolder(SettingsDir))
                    AssetDatabase.CreateFolder("Assets/Game", "Settings");

                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetPath);
                if (pipeline == null)
                {
                    var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, RendererPath);
                    pipeline = UniversalRenderPipelineAsset.Create(renderer);
                    pipeline.shadowDistance = 120f;
                    AssetDatabase.CreateAsset(pipeline, AssetPath);
                }

                GraphicsSettings.defaultRenderPipeline = pipeline;
                int current = QualitySettings.GetQualityLevel();
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = pipeline;
                }
                QualitySettings.SetQualityLevel(current, false);

                PlayerSettings.colorSpace = ColorSpace.Linear;
                SetInputSystemOnly();
                NameLayer(31, "FogHidden");

                AssetDatabase.SaveAssets();
                Debug.Log("ProjectSetup: done");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static void NameLayer(int index, string name)
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("layers");
            layers.GetArrayElementAtIndex(index).stringValue = name;
            tags.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetInputSystemOnly()
        {
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            var so = new SerializedObject(settings[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null) throw new InvalidOperationException("activeInputHandler not found");
            prop.intValue = 1; // 0 = old, 1 = Input System, 2 = both
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
