using System;

namespace Mogul.Simulation.Weather
{
    /// <summary>
    /// How harsh a game's weather is (game-play-new-game-setup design §2, game-difficulty "Weather harshness"): a factor on
    /// the precipitation, an offset on the air temperature and a factor on the wind, applied on top of the map's climate
    /// preset. <see cref="Normal"/> changes nothing and is skipped, so a Normal game's weather is bit for bit the same.
    /// </summary>
    [Serializable]
    public readonly struct WeatherHarshness : IEquatable<WeatherHarshness>
    {
        public WeatherHarshness(float precipitationFactor, float temperatureOffset, float windFactor)
        {
            PrecipitationFactor = precipitationFactor;
            TemperatureOffset = temperatureOffset;
            WindFactor = windFactor;
        }

        /// <summary>Scales the precipitation amounts (1 = unchanged).</summary>
        public float PrecipitationFactor { get; }

        /// <summary>Added to the highs and lows (°C; 0 = unchanged).</summary>
        public float TemperatureOffset { get; }

        /// <summary>Scales the wind speeds (1 = unchanged).</summary>
        public float WindFactor { get; }

        /// <summary>The weather of a game without difficulty: × 1, 0 °C, × 1.</summary>
        public static WeatherHarshness Normal => new WeatherHarshness(1f, 0f, 1f);

        /// <summary>Whether this harshness changes nothing.</summary>
        public bool IsNormal => PrecipitationFactor == 1f && TemperatureOffset == 0f && WindFactor == 1f;

        public bool Equals(WeatherHarshness other) =>
            PrecipitationFactor.Equals(other.PrecipitationFactor) && TemperatureOffset.Equals(other.TemperatureOffset) && WindFactor.Equals(other.WindFactor);

        public override bool Equals(object obj) => obj is WeatherHarshness other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(PrecipitationFactor, TemperatureOffset, WindFactor);

        public override string ToString() => $"precipitation × {PrecipitationFactor:0.00}, {TemperatureOffset:+0.0;-0.0;0} °C, wind × {WindFactor:0.00}";
    }
}
