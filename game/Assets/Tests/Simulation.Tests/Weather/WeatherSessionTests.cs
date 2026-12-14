using System;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Time;
using Mogul.Simulation.Weather;
using Mogul.Tests.Lifts;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Weather
{
    /// <summary>Snow depths, the snowfall source, saving and the forecast in a session (game-play-weather tasks 2.1–2.4, 3.1).</summary>
    public sealed class WeatherSessionTests
    {
        private const ulong Seed = 12345;

        private static GameSession NewSession(ulong seed = Seed)
        {
            var session = GameSession.FromMap(ChairLiftTestLines.Slope(10f), new MapCover());
            session.UseWeatherSeed(seed);
            return session;
        }

        private static long At(int day, int hour) => day * GameCalendar.SecondsPerDay + hour * 3600L;

        /// <summary>The first season day whose evening (21:00) to next morning (08:00) brings snow at the Top.</summary>
        private static int SnowyNight(WeatherService weather)
        {
            for (var d = 0; d < 150; d++)
            {
                var snow = 0f;
                for (var h = 21; h < 32; h++)
                {
                    snow += weather.At(GameCalendar.LocalDateTimeAt(At(d, h)), 2400f).SnowCm;
                }

                if (snow > 3f)
                {
                    return d;
                }
            }

            Assert.Fail("no snowy night in 150 days");
            return -1;
        }

        private static void RunUntil(GameSession session, long gameSeconds)
        {
            var guard = 0;
            while (session.Calendar.GameSeconds < gameSeconds && guard++ < 2_000_000)
            {
                session.Step();
            }
        }

        // 2.1

        [Test]
        public void FreshSnow_RaisesTheDepths_RainInTheValleyOnlyTheTop()
        {
            var depths = new SnowDepths();
            depths.StepHour(Sample(PrecipitationType.Snow, 20f), Sample(PrecipitationType.Snow, 8f), 0.0, 0.0);
            Assert.AreEqual(134f, depths.TopCm, 1e-3f);
            Assert.AreEqual(72f, depths.ValleyCm, 1e-3f);

            depths.StepHour(Sample(PrecipitationType.Snow, 5f), Sample(PrecipitationType.Rain, 0f), 0.0, 0.0);
            Assert.AreEqual(139f, depths.TopCm, 1e-3f);
            Assert.AreEqual(72f, depths.ValleyCm, 1e-3f);
        }

        private static WeatherSample Sample(PrecipitationType type, float snow) =>
            new WeatherSample(WeatherPattern.FrontalSnow, -5f, -9f, 20f, 30f, 250f, 1f, 1500f, 5f, type, snow, 500f);

        [Test]
        public void SnowOvernight_ShowsTheNextMorning_AndPausedKeepsEverything()
        {
            var session = NewSession();
            var night = SnowyNight(session.Weather);
            session.Calendar.Set(At(night, 21));
            var expected = 0f;
            for (var h = 21; h < 32; h++)
            {
                expected += session.Weather.At(GameCalendar.LocalDateTimeAt(At(night, h)), session.WeatherHeights.Top).SnowCm;
            }

            var top = session.SnowDepths.TopCm;
            RunUntil(session, At(night + 1, 8));
            Assert.AreEqual(top + expected, session.SnowDepths.TopCm, 0.01f, "the night's snow is in the morning's depth");

            // Paused: nothing steps; reading the weather and the forecast changes nothing.
            var paused = session.SnowDepths.TopCm;
            _ = session.Forecast;
            _ = session.WeatherAt(2400f);
            Assert.AreEqual(paused, session.SnowDepths.TopCm);
        }

        [Test]
        public void NormalAndFastestSpeed_EndWithTheSameDepths()
        {
            var normal = NewSession();
            var fastest = NewSession();
            var steps = 0;
            while (normal.Calendar.GameSeconds < At(6, 8))
            {
                normal.Step();
                steps++;
            }

            var chunk = 40 * fastest.Clock.StepSeconds;
            for (var done = 0; done < steps; done += fastest.Advance(chunk))
            {
            }

            Assert.AreEqual(normal.Calendar.GameSeconds, fastest.Calendar.GameSeconds);
            Assert.AreEqual(normal.SnowDepths.TopCm, fastest.SnowDepths.TopCm);
            Assert.AreEqual(normal.SnowDepths.ValleyCm, fastest.SnowDepths.ValleyCm);
        }

        // 2.2

        [Test]
        public void SnowfallSource_FollowsTheWeather_UntilTheDebugOverride()
        {
            var weather = 1.5f;
            var source = new WeatherSnowfallSource(() => weather);
            Assert.AreEqual(1.5f, source.RateCmPerHour);
            source.SetOverride(0f);
            Assert.AreEqual(0f, source.RateCmPerHour, "a Debug stop wins");
            weather = 3f;
            Assert.AreEqual(0f, source.RateCmPerHour);
            source.UseWeather();
            Assert.AreEqual(3f, source.RateCmPerHour, "back to the weather");
        }

        // 2.3

        [Test]
        public void SaveBeforeASnowstorm_ReloadsIntoTheSameStorm()
        {
            var session = NewSession();
            var night = SnowyNight(session.Weather);
            session.Calendar.Set(At(night, 20));
            var json = SaveFormat.ToJson(session.Capture());
            var loaded = GameSession.Restore(JsonConvert.DeserializeObject<SaveSnapshot>(json, SaveFormat.Settings),
                ChairLiftTestLines.Slope(10f), new MapCover());

            Assert.AreEqual(Seed, loaded.Weather.Seed);
            RunUntil(session, At(night + 1, 8));
            RunUntil(loaded, At(night + 1, 8));
            Assert.AreEqual(session.SnowDepths.TopCm, loaded.SnowDepths.TopCm, 1e-4f);
            Assert.AreEqual(session.WeatherAt(2400f).AirC, loaded.WeatherAt(2400f).AirC);
        }

        [Test]
        public void AnOlderSave_LoadsWithTheFixedSeedAndTheStartingDepths()
        {
            var body = JObject.Parse(SaveFormat.ToJson(NewSession().Capture()));
            body.Remove("Weather");
            body = Migrations.Run(body, 16);
            var snapshot = body.ToObject<SaveSnapshot>(JsonSerializer.Create(SaveFormat.Settings));
            var loaded = GameSession.Restore(snapshot, ChairLiftTestLines.Slope(10f), new MapCover());

            Assert.AreEqual(0x77656174UL, loaded.Weather.Seed);
            Assert.AreEqual(114f, loaded.SnowDepths.TopCm);
            Assert.AreEqual(64f, loaded.SnowDepths.ValleyCm);
        }

        [Test]
        public void TwoNewGames_GetDifferentSeeds() => Assert.AreNotEqual(WeatherService.NewSeed(), WeatherService.NewSeed());

        // 2.4

        [Test]
        public void AirTemperatureAtAHeight_IsTheWeatherServices()
        {
            var session = NewSession();
            Assert.AreEqual(session.Weather.At(session.Calendar.LocalDateTime, 1650f).AirC, session.AirTemperatureAt(1650f));
        }

        // 3.1

        [Test]
        public void TheForecast_IsIssuedOnceADay_AndSurvivesAReload()
        {
            var session = NewSession();
            session.Calendar.Set(At(10, 9));
            var morning = session.Forecast;
            session.Calendar.Set(At(10, 17));
            var evening = session.Forecast;
            Assert.AreEqual(morning.IssueDate, evening.IssueDate);
            for (var i = 0; i < WeatherForecast.Days; i++)
            {
                Assert.AreEqual(morning.DaysAhead[i].Morning.VillageMaxC, evening.DaysAhead[i].Morning.VillageMaxC);
                Assert.AreEqual(morning.DaysAhead[i].Afternoon.FreshSnowTopCm, evening.DaysAhead[i].Afternoon.FreshSnowTopCm);
            }

            Assert.AreEqual(new DateTime(2026, 11, 12), morning.DaysAhead[0].Date, "tomorrow first");
            Assert.AreEqual(ForecastConfidence.High, morning.DaysAhead[0].Confidence);
            Assert.AreEqual(ForecastConfidence.Low, morning.DaysAhead[2].Confidence);

            var loaded = GameSession.Restore(JsonConvert.DeserializeObject<SaveSnapshot>(SaveFormat.ToJson(session.Capture()), SaveFormat.Settings),
                ChairLiftTestLines.Slope(10f), new MapCover());
            Assert.AreEqual(evening.DaysAhead[2].Afternoon.SummitMinC, loaded.Forecast.DaysAhead[2].Afternoon.SummitMinC);
        }

        [Test]
        public void ReadingTheForecast_NeverChangesTheWeather()
        {
            var reader = NewSession();
            var other = NewSession();
            while (reader.Calendar.GameSeconds < At(8, 8))
            {
                reader.Step();
                other.Step();
                if (reader.Calendar.Minute == 0)
                {
                    _ = reader.Forecast;
                }
            }

            Assert.AreEqual(other.SnowDepths.TopCm, reader.SnowDepths.TopCm);
            Assert.AreEqual(other.WeatherAt(1800f).WindKmh, reader.WeatherAt(1800f).WindKmh);
        }

        [Test]
        public void ForecastError_GrowsWithLeadTime()
        {
            var weather = new WeatherService(99);
            var tempError = new double[3];
            var snowError = new double[3];
            for (var d = 0; d < 170; d++)
            {
                var issue = new DateTime(2026, 11, 1).AddDays(d);
                var forecast = WeatherForecast.Issue(weather, issue, WeatherHeights.BaseMap);
                for (var lead = 0; lead < 3; lead++)
                {
                    var f = forecast.DaysAhead[lead];
                    var truth = WeatherForecast.Observed(weather, f.Date.AddHours(13), 8, WeatherHeights.BaseMap);
                    tempError[lead] += Math.Abs(f.Afternoon.VillageMaxC - truth.VillageMaxC);
                    snowError[lead] += Math.Abs(f.Afternoon.FreshSnowTopCm - truth.FreshSnowTopCm);
                }
            }

            Assert.Less(tempError[0], tempError[1]);
            Assert.Less(tempError[1], tempError[2]);
            Assert.Less(snowError[0], snowError[1]);
            Assert.Less(snowError[1], snowError[2]);
        }
    }
}
