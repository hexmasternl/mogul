using Mogul.Editor.Maps;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Terrain
{
    /// <summary>
    /// The shipped settings (<c>BaseMapSettings.asset</c>, which turns the foot reshaping on) at 8 m resolution,
    /// generated once and shared by the generator tests.
    /// </summary>
    internal static class GeneratorFixture
    {
        private static GeneratedMap _coarse;

        public static BaseMapSettings CoarseSettings(int? seed = null)
        {
            var asset = AssetDatabase.LoadAssetAtPath<BaseMapSettingsAsset>(BaseMapWriter.Folder + "BaseMapSettings.asset");
            var settings = JsonUtility.FromJson<BaseMapSettings>(JsonUtility.ToJson(asset.Settings));
            settings.Spacing = 8f;
            if (seed.HasValue)
            {
                settings.Seed = seed.Value;
            }

            return settings;
        }

        public static GeneratedMap Coarse => _coarse ??= BaseMapGenerator.Generate(CoarseSettings());
    }
}
