namespace Mogul.Simulation.Lighting
{
    /// <summary>The night-light debug override (game-play-building-night-lights design D7); never saved.</summary>
    public enum NightLightOverride
    {
        /// <summary>Follow the sun and the clock.</summary>
        Auto,

        /// <summary>Every lit building at its full evening pattern (dark sky, 20:00).</summary>
        On,

        /// <summary>Every building unlit.</summary>
        Off,
    }

    /// <summary>
    /// What the development debug panel may do to the night lights: cycle Auto, On, Off. The night-light presenter
    /// implements it and registers itself in <see cref="NightLightDebug.Current"/>, so the UI can drive it without
    /// referencing presentation (like <see cref="Snow.BuildingSnowDebug"/>).
    /// </summary>
    public interface INightLightDebug
    {
        NightLightOverride Override { get; }

        /// <summary>Auto, On, Off, then back to Auto.</summary>
        void CycleOverride();
    }

    public static class NightLightDebug
    {
        public static INightLightDebug Current { get; set; }

        /// <summary>The sun elevation (degrees) the On override drives the lights with: well below the switch-on band.</summary>
        public const float OnSunElevationDeg = -12f;

        /// <summary>The time the On override shows: 20:00, the evening share with every venue open.</summary>
        public const float OnHoursSinceNoon = 8f;

        /// <summary>The sun elevation the Off override drives the lights with: high noon, nothing lit.</summary>
        public const float OffSunElevationDeg = 90f;

        public static NightLightOverride Next(NightLightOverride current) => current switch
        {
            NightLightOverride.Auto => NightLightOverride.On,
            NightLightOverride.On => NightLightOverride.Off,
            _ => NightLightOverride.Auto,
        };
    }
}
