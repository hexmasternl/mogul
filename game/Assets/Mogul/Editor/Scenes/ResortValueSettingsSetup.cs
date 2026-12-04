using Mogul.Presentation.Session;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mogul.Editor.Scenes
{
    /// <summary>
    /// Mogul ▸ Set up resort value settings (game-resort-value task 2.2): creates
    /// <c>Content/Settings/ResortValueSettings.asset</c> with the code defaults when it is missing, and links it to the
    /// <see cref="SimulationRunner"/> in <c>Game.unity</c>. Safe to run again; an existing asset keeps its tuning.
    /// </summary>
    public static class ResortValueSettingsSetup
    {
        [MenuItem("Mogul/Set up resort value settings")]
        public static void Run()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ResortValueSettingsAsset>(ResortValueSettingsAsset.AssetPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<ResortValueSettingsAsset>();
                AssetDatabase.CreateAsset(settings, ResortValueSettingsAsset.AssetPath);
                AssetDatabase.SaveAssets();
            }

            var scene = EditorSceneManager.OpenScene(GameSceneSetup.ScenePath, OpenSceneMode.Single);
            settings = AssetDatabase.LoadAssetAtPath<ResortValueSettingsAsset>(ResortValueSettingsAsset.AssetPath); // opening a scene may unload it
            var runner = Object.FindFirstObjectByType<SimulationRunner>();
            if (runner == null)
            {
                Debug.LogError("Game.unity has no SimulationRunner.");
                return;
            }

            var so = new SerializedObject(runner);
            so.FindProperty("_resortValueSettings").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
