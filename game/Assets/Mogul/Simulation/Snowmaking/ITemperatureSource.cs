using Mogul.Simulation.Weather;

namespace Mogul.Simulation.Snowmaking
{
    /// <summary>
    /// The temperature snowmaking reads (game-play-snowmaking design §3): the air temperature at the village reference
    /// height and the wet-bulb temperature at any height, at a game time. The session's source is the weather service
    /// (<see cref="WeatherTemperatureSource"/>); tests and the Debug controls use <see cref="PlaceholderTemperatureSource"/>
    /// or the override of the weather source.
    /// </summary>
    public interface ITemperatureSource
    {
        /// <summary>The air temperature (°C) at the village reference height at <paramref name="gameSeconds"/>.</summary>
        float VillageAirC(long gameSeconds);

        /// <summary>The air temperature (°C) at <paramref name="altitude"/> (metres) at <paramref name="gameSeconds"/>.</summary>
        float AirAt(float altitude, long gameSeconds);

        /// <summary>The wet-bulb temperature (°C) at <paramref name="altitude"/> (metres) at <paramref name="gameSeconds"/>.</summary>
        float WetBulbAt(float altitude, long gameSeconds);
    }

    /// <summary>Shared temperature rules of the snowmaking change.</summary>
    public static class SnowmakingTemperature
    {
        /// <summary>How far the wet-bulb temperature lies below the air temperature (design §3).</summary>
        public const float WetBulbDepressionC = 1f;

        /// <summary>The Debug control's range for the village temperature (design §3).</summary>
        public const float DebugMinC = -20f;

        public const float DebugMaxC = 10f;
    }

    /// <summary>
    /// The placeholder temperature (design §3): a settable village temperature (−4 °C at the start), 0.65 °C colder per
    /// 100 m above the village reference height, and a wet-bulb temperature 1 °C below the air. The same at every time.
    /// </summary>
    public sealed class PlaceholderTemperatureSource : ITemperatureSource
    {
        public const float StartVillageC = -4f;

        /// <summary>Degrees colder per metre above the village reference height (0.65 °C per 100 m).</summary>
        public const float LapsePerMetre = 0.0065f;

        public PlaceholderTemperatureSource(float villageAltitude = WeatherPhysics.VillageAltitude, float villageC = StartVillageC)
        {
            VillageAltitude = villageAltitude;
            VillageC = villageC;
        }

        /// <summary>The village reference height (metres).</summary>
        public float VillageAltitude { get; }

        /// <summary>The village air temperature (°C); the Debug control and tests set it.</summary>
        public float VillageC { get; set; }

        public float VillageAirC(long gameSeconds) => VillageC;

        public float AirAt(float altitude, long gameSeconds) => VillageC - (altitude - VillageAltitude) * LapsePerMetre;

        public float WetBulbAt(float altitude, long gameSeconds) => AirAt(altitude, gameSeconds) - SnowmakingTemperature.WetBulbDepressionC;
    }

    /// <summary>
    /// The weather service behind <see cref="ITemperatureSource"/> (design §3, now that game-play-weather exists): the
    /// weather's air temperature at a height and hour, wet-bulb 1 °C below it. A Debug override replaces the village
    /// temperature and keeps the weather's lapse rate with height.
    /// </summary>
    public sealed class WeatherTemperatureSource : ITemperatureSource
    {
        private readonly System.Func<WeatherService> _weather;

        public WeatherTemperatureSource(System.Func<WeatherService> weather) =>
            _weather = weather ?? throw new System.ArgumentNullException(nameof(weather));

        /// <summary>The Debug village temperature (°C), or null to follow the weather.</summary>
        public float? VillageOverrideC { get; set; }

        public float VillageAirC(long gameSeconds) => AirAt(WeatherPhysics.VillageAltitude, gameSeconds);

        public float AirAt(float altitude, long gameSeconds)
        {
            if (VillageOverrideC.HasValue)
            {
                return WeatherPhysics.Lapse(VillageOverrideC.Value, altitude);
            }

            return _weather().At(Mogul.Simulation.Time.GameCalendar.LocalDateTimeAt(gameSeconds), altitude).AirC;
        }

        public float WetBulbAt(float altitude, long gameSeconds) => AirAt(altitude, gameSeconds) - SnowmakingTemperature.WetBulbDepressionC;
    }
}
