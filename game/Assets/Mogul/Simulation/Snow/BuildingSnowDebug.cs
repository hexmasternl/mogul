namespace Mogul.Simulation.Snow
{
    /// <summary>
    /// What the development Snow panel may do to building snow looks (apartment design §5): cycle a snow level
    /// override on every building. The building snow presenter implements it and registers itself in
    /// <see cref="BuildingSnowDebug.Current"/>, so the UI layer can drive it without referencing presentation.
    /// </summary>
    public interface IBuildingSnowDebug
    {
        /// <summary>The override on all buildings, or null when they follow the snow depth.</summary>
        BuildingSnowLevel? Override { get; }

        /// <summary>The level buildings show without an override.</summary>
        BuildingSnowLevel DepthLevel { get; }

        /// <summary>No override, None, Light, Moderate, Heavy, then back to no override.</summary>
        void CycleOverride();
    }

    public static class BuildingSnowDebug
    {
        public static IBuildingSnowDebug Current { get; set; }

        /// <summary>The next step of the debug cycle after <paramref name="current"/>.</summary>
        public static BuildingSnowLevel? Next(BuildingSnowLevel? current) => current switch
        {
            null => BuildingSnowLevel.None,
            BuildingSnowLevel.Heavy => null,
            _ => current.Value + 1,
        };
    }
}
