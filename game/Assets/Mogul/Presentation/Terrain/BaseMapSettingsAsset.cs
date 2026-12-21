using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using UnityEngine;

namespace Mogul.Presentation.Terrain
{
    /// <summary>The seed and shape parameters of the base map (<c>BaseMapSettings.asset</c>, text).</summary>
    [CreateAssetMenu(menuName = "Mogul/Base map settings", fileName = "BaseMapSettings")]
    public sealed class BaseMapSettingsAsset : ScriptableObject
    {
        public BaseMapSettings Settings = new BaseMapSettings();

        /// <summary>
        /// A short, stable hash of the settings, stored with the generated map. The base map's profile is left out of
        /// the hashed text (game-play-map-selection 1.3), so settings with the base profile hash as they did before the
        /// profile existed and the committed base map stays in step; any other profile is part of the hash.
        /// </summary>
        public static string Hash(BaseMapSettings settings)
        {
            var json = JsonUtility.ToJson(settings);
            if (settings.Profile == null || settings.Profile.SameAs(MapProfile.Base))
            {
                json = WithoutField(json, nameof(BaseMapSettings.Profile));
            }

            using var sha = System.Security.Cryptography.SHA1.Create();
            var bytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(json));
            return System.BitConverter.ToString(bytes, 0, 8).Replace("-", string.Empty).ToLowerInvariant();
        }

        /// <summary><paramref name="json"/> without the object field <paramref name="name"/> (and its leading comma).</summary>
        private static string WithoutField(string json, string name)
        {
            var key = ",\"" + name + "\":{";
            var start = json.IndexOf(key, System.StringComparison.Ordinal);
            if (start < 0)
            {
                return json;
            }

            var depth = 0;
            for (var i = start + key.Length - 1; i < json.Length; i++)
            {
                if (json[i] == '{')
                {
                    depth++;
                }
                else if (json[i] == '}' && --depth == 0)
                {
                    return json.Remove(start, i + 1 - start);
                }
            }

            return json;
        }
    }
}
