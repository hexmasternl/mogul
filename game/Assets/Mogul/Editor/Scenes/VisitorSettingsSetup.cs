using Mogul.Presentation.Session;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mogul.Editor.Scenes
{
    /// <summary>
    /// Mogul ▸ Set up resort value settings (game-play-visitor-spawning task 1.2): creates
    /// <c>Content/Settings/VisitorSettings.asset</c> with the code defaults when it is missing, and links it to the
    /// <see cref="SimulationRunner"/> in <c>Game.unity</c>. Safe to run again; an existing asset keeps its tuning.
    /// </summary>
    public static class VisitorSettingsSetup
    {
        [MenuItem("Mogul/Set up visitor settings")]
        public static void Run()
        {
            var settings = AssetDatabase.LoadAssetAtPath<VisitorSettingsAsset>(VisitorSettingsAsset.AssetPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<VisitorSettingsAsset>();
                AssetDatabase.CreateAsset(settings, VisitorSettingsAsset.AssetPath);
                AssetDatabase.SaveAssets();
            }

            var scene = EditorSceneManager.OpenScene(GameSceneSetup.ScenePath, OpenSceneMode.Single);
            settings = AssetDatabase.LoadAssetAtPath<VisitorSettingsAsset>(VisitorSettingsAsset.AssetPath); // opening a scene may unload it
            var runner = Object.FindFirstObjectByType<SimulationRunner>();
            if (runner == null)
            {
                Debug.LogError("Game.unity has no SimulationRunner.");
                return;
            }

            var so = new SerializedObject(runner);
            so.FindProperty("_visitorSettings").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
