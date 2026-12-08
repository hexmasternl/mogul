using System;
using Mogul.Simulation.Time;
using Mogul.Simulation.Weather;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// The session's weather (game-play-weather design §1, §4–§6, §10): the seeded service, the Top and Valley snow
    /// depths stepped once per game hour crossed (every hour of the night fast-forward too; a paused game crosses none)
    /// and the forecast of the day.
    /// </summary>
    public sealed partial class GameSession
    {
        [Mogul.Simulation.Saving.NotSaved("A function of the seed and the issue date; issued again on load (design §6).")]
        private WeatherForecast _forecast;

        /// <summary>The weather of this game; saves from before the weather service use <see cref="WeatherService.LegacySeed"/>.</summary>
        public WeatherService Weather { get; private set; } = new WeatherService(WeatherService.LegacySeed);

        public SnowDepths SnowDepths { get; } = new SnowDepths();

        /// <summary>The named heights the HUD and panel read (design §4).</summary>
        [Mogul.Simulation.Saving.NotSaved("The base map's reference heights, the same in every game.")]
        public WeatherHeights WeatherHeights { get; set; } = WeatherHeights.BaseMap;

        /// <summary>Raised when a new forecast is issued (at 08:00, or the first time it is read).</summary>
        public event Action<WeatherForecast> ForecastIssued;

        /// <summary>A new game's weather: a new seed and the starting depths.</summary>
        public void UseWeatherSeed(ulong seed)
        {
            Weather = new WeatherService(seed);
            _forecast = null;
        }

        /// <summary>The weather now at <paramref name="altitude"/>.</summary>
        public WeatherSample WeatherAt(float altitude) => Weather.At(Calendar.LocalDateTime, altitude);

        /// <summary>
        /// The air temperature now at <paramref name="altitude"/> (design §10): what snowmaking reads when it lands.
        /// </summary>
        public float AirTemperatureAt(float altitude) => WeatherAt(altitude).AirC;

        /// <summary>The forecast valid now: issued at 08:00 today, or yesterday before 08:00.</summary>
        public WeatherForecast Forecast
        {
            get
            {
                var issue = WeatherForecast.IssueDateAt(Calendar.LocalDateTime);
                if (_forecast == null || _forecast.IssueDate != issue)
                {
                    _forecast = WeatherForecast.Issue(Weather, issue, WeatherHeights);
                    ForecastIssued?.Invoke(_forecast);
                }

                return _forecast;
            }
        }

        /// <summary>Adds the fresh snow of every game hour that ended between <paramref name="before"/> and <paramref name="after"/>.</summary>
        private void StepWeather(long before, long after)
        {
            var heights = WeatherHeights;
            for (var hour = before / 3600L; hour < after / 3600L; hour++)
            {
                var local = GameCalendar.LocalDateTimeAt(hour * 3600L);
                SnowDepths.AddHour(Weather.At(local, heights.Top), Weather.At(local, heights.Village));
            }

            if (ForecastIssued != null && WeatherForecast.IssueDateAt(GameCalendar.LocalDateTimeAt(after)) != _forecast?.IssueDate)
            {
                _ = Forecast;
            }
        }
    }
}
