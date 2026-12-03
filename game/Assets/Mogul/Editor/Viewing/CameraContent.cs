using System.IO;
using Mogul.Presentation.Viewing;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Viewing
{
    /// <summary>
    /// Creates the camera and play-area settings assets with their placeholder values (navigation design §11–12)
    /// when they are missing. Existing assets are left alone: they hold the user's tuned values.
    /// </summary>
    public static class CameraContent
    {
        [MenuItem("Mogul/Create camera and play-area settings")]
        public static void EnsureSettings()
        {
            EnsureCameraSettings();
            EnsurePlayAreaSettings();
            AssetDatabase.SaveAssets();
        }

        public static CameraSettingsAsset EnsureCameraSettings()
        {
            var asset = AssetDatabase.LoadAssetAtPath<CameraSettingsAsset>(CameraSettingsAsset.AssetPath);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<CameraSettingsAsset>();
            Create(asset, CameraSettingsAsset.AssetPath);
            return asset;
        }

        public static PlayAreaSettingsAsset EnsurePlayAreaSettings()
        {
            var asset = AssetDatabase.LoadAssetAtPath<PlayAreaSettingsAsset>(PlayAreaSettingsAsset.AssetPath);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<PlayAreaSettingsAsset>();
            asset.ResetToPlaceholder();
            Create(asset, PlayAreaSettingsAsset.AssetPath);
            return asset;
        }

        private static void Create(Object asset, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(asset, path);
            Debug.Log("[Camera] Created " + path);
        }
    }
}
