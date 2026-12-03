namespace Mogul.Simulation.Snow
{
    /// <summary>The four snow looks of a building roof (apartment-models and hotel-models specs).</summary>
    public enum BuildingSnowLevel
    {
        None,
        Light,
        Moderate,
        Heavy,
    }

    /// <summary>
    /// Snow lying on buildings (design §5): a standing depth at the start of a game plus all new snow, and
    /// the thresholds that pick a building's snow level from that depth. One global value; no melting yet.
    /// </summary>
    public static class BuildingSnow
    {
        /// <summary>Snow on buildings at the start of a game (cm).</summary>
        public const float StandingDepthCm = 15f;

        public const float LightFromCm = 1f;
        public const float ModerateFromCm = 10f;
        public const float HeavyFromCm = 30f;

        public static float DepthCm(float newSnowCm) => StandingDepthCm + (newSnowCm > 0f ? newSnowCm : 0f);

        public static BuildingSnowLevel Classify(float depthCm) =>
            depthCm < LightFromCm ? BuildingSnowLevel.None
            : depthCm < ModerateFromCm ? BuildingSnowLevel.Light
            : depthCm < HeavyFromCm ? BuildingSnowLevel.Moderate
            : BuildingSnowLevel.Heavy;
    }
}
