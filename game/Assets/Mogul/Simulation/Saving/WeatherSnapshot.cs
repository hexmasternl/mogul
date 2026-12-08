namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// The weather's saved state (format 17, game-play-weather design §9): the seed and the Top and Valley snow depths.
    /// The weather itself and the forecast are functions of the seed and the date, so nothing else is saved. Older
    /// saves get the fixed seed and the starting depths.
    /// </summary>
    public sealed class WeatherSnapshot
    {
        public ulong Seed = Mogul.Simulation.Weather.WeatherService.LegacySeed;
        public float TopCm = Mogul.Simulation.Weather.SnowDepths.StartTopCm;
        public float ValleyCm = Mogul.Simulation.Weather.SnowDepths.StartValleyCm;
    }
}
