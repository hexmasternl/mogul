using System;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>
    /// Builds the base map from its settings. Runs in the editor (to write the committed assets) and
    /// in edit-mode tests (at a coarse resolution); never in the game itself.
    /// </summary>
    public static class BaseMapGenerator
    {
        public static GeneratedMap Generate(BaseMapSettings settings, Action<string, float> progress = null)
        {
            var map = GenerateLandform(settings, progress);
            Step(progress, "Carving the easy corridor", 0.65f, () => LandformPasses.EasyCorridor(map));
            Step(progress, "Building the service road", 0.8f, () => CoverPasses.ServiceRoad(map));
            Step(progress, "Placing shacks and paths", 0.85f, () => CoverPasses.ShacksAndPaths(map));
            Step(progress, "Measuring steepness", 0.88f, () => SurfacePasses.SteepnessGrid(map));
            Step(progress, "Painting the ground layers", 0.9f, () => SurfacePasses.Splat(map));
            Step(progress, "Planting the forest", 0.93f, () => ObjectPasses.Trees(map));
            Step(progress, "Scattering rocks", 0.97f, () => ObjectPasses.Rocks(map));
            Step(progress, "Scattering small cover", 0.99f, () => ObjectPasses.SmallCover(map));
            progress?.Invoke("Done", 1f);
            return map;
        }

        /// <summary>
        /// The landform passes only, up to and including the foot reshaping: the ground before the corridor, the
        /// roads and the cover are planned on it. Used by tests that compare the ground with and without a pass.
        /// </summary>
        public static GeneratedMap GenerateLandform(BaseMapSettings settings, Action<string, float> progress = null)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var size = settings.SamplesPerSide;
            var field = new HeightField(size, size, settings.Spacing) { GeneratorVersion = BaseMapSettings.GeneratorVersion };
            var map = new GeneratedMap(settings, field);

            Step(progress, "Shaping the mountain", 0.0f, () => LandformPasses.Shape(map));
            Step(progress, "Cutting rock bands", 0.25f, () => LandformPasses.RockBands(map));
            Step(progress, "Settling slopes", 0.35f, () => LandformPasses.ThermalErosion(map));
            Step(progress, "Setting the summit", 0.55f, () => LandformPasses.NormaliseSummit(map));
            Step(progress, "Levelling the valley and apron", 0.6f, () => LandformPasses.ValleyAndApron(map));
            Step(progress, "Reshaping the foot of the mountain", 0.62f, () => LandformPasses.MountainFoot(map));
            return map;
        }

        private static void Step(Action<string, float> progress, string label, float at, Action pass)
        {
            progress?.Invoke(label, at);
            pass();
        }
    }
}
