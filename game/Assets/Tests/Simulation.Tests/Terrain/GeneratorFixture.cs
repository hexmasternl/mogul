using Mogul.Simulation.Terrain.Generation;

namespace Mogul.Tests.Terrain
{
    /// <summary>The default settings at 8 m resolution, generated once and shared by the generator tests.</summary>
    internal static class GeneratorFixture
    {
        private static GeneratedMap _coarse;

        public static BaseMapSettings CoarseSettings(int? seed = null)
        {
            var settings = new BaseMapSettings { Spacing = 8f };
            if (seed.HasValue)
            {
                settings.Seed = seed.Value;
            }

            return settings;
        }

        public static GeneratedMap Coarse => _coarse ??= BaseMapGenerator.Generate(CoarseSettings());
    }
}
