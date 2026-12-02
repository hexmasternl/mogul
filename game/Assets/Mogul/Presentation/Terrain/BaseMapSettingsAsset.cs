using Mogul.Simulation.Terrain.Generation;
using UnityEngine;

namespace Mogul.Presentation.Terrain
{
    /// <summary>The seed and shape parameters of the base map (<c>BaseMapSettings.asset</c>, text).</summary>
    [CreateAssetMenu(menuName = "Mogul/Base map settings", fileName = "BaseMapSettings")]
    public sealed class BaseMapSettingsAsset : ScriptableObject
    {
        public BaseMapSettings Settings = new BaseMapSettings();

        /// <summary>A short, stable hash of the settings, stored with the generated map.</summary>
        public static string Hash(BaseMapSettings settings)
        {
            var json = JsonUtility.ToJson(settings);
            using var sha = System.Security.Cryptography.SHA1.Create();
            var bytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(json));
            return System.BitConverter.ToString(bytes, 0, 8).Replace("-", string.Empty).ToLowerInvariant();
        }
    }
}
