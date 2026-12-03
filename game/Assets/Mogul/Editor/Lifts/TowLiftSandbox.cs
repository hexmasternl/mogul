using Mogul.Editor.Scenes;
using Mogul.Tools.Dev;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mogul.Editor.Lifts
{
    /// <summary>
    /// Mogul ▸ Build tow lift sandbox (tow lifts task 7.1): the Game scene (committed base map, HUD with the build
    /// menu, the Lifts tool and the snow debug controls) copied to Scenes/Dev/TowLiftSandbox.unity, with a
    /// development free camera on the main camera, looking at the forest slope above (300, 300).
    /// </summary>
    public static class TowLiftSandbox
    {
        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/TowLiftSandbox.unity";

        [MenuItem("Mogul/Build tow lift sandbox")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                AssetDatabase.DeleteAsset(ScenePath);
            }

            if (!AssetDatabase.CopyAsset(GameSceneSetup.ScenePath, ScenePath))
            {
                throw new System.InvalidOperationException("Could not copy " + GameSceneSetup.ScenePath);
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Camera camera = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var c in root.GetComponentsInChildren<Camera>(true))
                {
                    if (c.CompareTag("MainCamera"))
                    {
                        camera = c;
                    }
                }
            }

            if (camera == null)
            {
                throw new System.InvalidOperationException("The Game scene has no main camera.");
            }

            if (!camera.TryGetComponent<DevFreeCamera>(out var free))
            {
                free = camera.gameObject.AddComponent<DevFreeCamera>();
            }

            free.Focus = new Vector3(300f, 0f, 420f);
            free.Distance = 420f;
            free.Yaw = 30f;
            free.Pitch = 32f;
            EditorUtility.SetDirty(free);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[TowLiftSandbox] Built " + ScenePath);
        }
    }
}
