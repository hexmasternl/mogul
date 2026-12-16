using System;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Time;
using Mogul.Simulation.Weather;
using Mogul.Tests.Lifts;
using Mogul.UI.Hud;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Mogul.Tests.Weather
{
    /// <summary>Two weeks of a new game at the fastest speed (game-play-weather task 8.1).</summary>
    public sealed class WeatherScenarioTests
    {
        [Test]
        public void TwoWeeks_SpellsSnowPillForecastAndAReloadMidStorm()
        {
            var session = GameSession.FromMap(ChairLiftTestLines.Slope(10f), new MapCover());
            session.UseWeatherSeed(2026);
            var status = new SessionResortStatusSource(new PlaceholderResortStatusSource(), () => session);
            var chunk = 200 * session.Clock.StepSeconds; // the fastest speed's frames: many steps each
            var changes = 0;
            var last = session.Weather.PatternOn(session.Calendar.LocalDateTime);
            var startTop = session.SnowDepths.TopCm;
            var forecastChecks = 0;
            var forecastMisses = 0;
            GameSession reloaded = null;
            long reloadAt = 0;
            WeatherForecast yesterday = null;

            while (session.Calendar.GameSeconds < 14 * GameCalendar.SecondsPerDay + 8 * 3600L)
            {
                var before = session.Calendar.LocalDateTime;
                session.Advance(chunk);
                var now = session.Calendar.LocalDateTime;
                if (now.Date != before.Date)
                {
                    var pattern = session.Weather.PatternOn(now);
                    changes += pattern != last ? 1 : 0;
                    last = pattern;
                }

                // The pill follows the weather.
                var s = status.Current;
                var village = session.WeatherAt(session.WeatherHeights.Village);
                Assert.AreEqual(village.AirC, s.VillageTemperatureC);
                Assert.AreEqual(village.Sky, s.Sky);
                Assert.AreEqual(session.SnowDepths.TopCm, s.SnowDepthTopCm);

                // Tomorrow's forecast roughly matches the next day.
                var forecast = session.Forecast;
                if (yesterday != null && forecast.IssueDate != yesterday.IssueDate)
                {
                    var predicted = yesterday.DaysAhead[0].Afternoon;
                    var observed = WeatherForecast.Observed(session.Weather, yesterday.DaysAhead[0].Date.AddHours(13), 8, session.WeatherHeights);
                    forecastChecks++;
                    forecastMisses += Math.Abs(predicted.VillageMaxC - observed.VillageMaxC) > 1.01f ? 1 : 0;
                }

                yesterday = forecast;

                // Save mid-storm once, and continue the copy alongside.
                if (reloaded == null && village.Type != PrecipitationType.None && session.Calendar.Hour >= 10)
                {
                    reloaded = GameSession.Restore(JsonConvert.DeserializeObject<SaveSnapshot>(SaveFormat.ToJson(session.Capture()), SaveFormat.Settings),
                        ChairLiftTestLines.Slope(10f), new MapCover());
                    reloadAt = session.Calendar.GameSeconds;
                }
            }

            Assert.That(changes, Is.InRange(2, 10), "the weather changes in multi-day spells");
            // The depths settle and melt now (game-ui-hud-updates 2.3): compare with what settling alone would leave.
            var settledOnly = startTop * Math.Pow(1.0 - session.Balance.Snow.SettleFractionPerHour, 14 * 24);
            Assert.Greater(session.SnowDepths.TopCm, settledOnly + 10.0, "snow built up at the top");
            Assert.Greater(forecastChecks, 10);
            Assert.AreEqual(0, forecastMisses, "tomorrow's forecast is within the ±1 °C day-1 error");

            Assert.IsNotNull(reloaded, "it precipitated in two weeks");
            Assert.Greater(reloadAt, 0L);
            while (reloaded.Calendar.GameSeconds < session.Calendar.GameSeconds)
            {
                reloaded.Step();
            }

            Assert.AreEqual(session.SnowDepths.TopCm, reloaded.SnowDepths.TopCm, 1e-3f, "the reloaded game continued the same storm");
            Assert.AreEqual(session.SnowDepths.ValleyCm, reloaded.SnowDepths.ValleyCm, 1e-3f);
        }
    }
}
