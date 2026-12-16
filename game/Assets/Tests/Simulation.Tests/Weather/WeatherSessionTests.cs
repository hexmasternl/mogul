using System;
using Mogul.Simulation.Economy;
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

        // game-ui-hud-updates 2.3: weather-service "Snow depths at Top and Valley" and "Snow depths settle and melt"

        private static double Melt => SnowBalance.Default.MeltCmPerDegreeHour;

        private static double Settle => SnowBalance.Default.SettleFractionPerHour;

        [Test]
        public void SnowfallRaisesBothDepths_OverColdHours()
        {
            var depths = new SnowDepths();
            depths.StepHour(Sample(PrecipitationType.Snow, 20f), Sample(PrecipitationType.Snow, 8f), Melt, Settle);
            Assert.AreEqual(134f, depths.TopCm, 1e-3f, "fresh snow at the top, no settling in a snowy hour");
            Assert.AreEqual(72f, depths.ValleyCm, 1e-3f);
        }

        [Test]
        public void RainInTheValley_AtPlusTwo_OnlyMeltsTheValley_WhileTheTopRises()
        {
            var depths = new SnowDepths();
            depths.StepHour(Sample(PrecipitationType.Snow, 5f), Sample(PrecipitationType.Rain, 0f, 2f), Melt, Settle);
            Assert.AreEqual(119f, depths.TopCm, 1e-3f, "the top rises by its fresh snow");
            Assert.AreEqual(64f - 0.15f * 2f, depths.ValleyCm, 1e-3f, "the valley falls only by the melt of a +2 °C hour");
        }

        [Test]
        public void WarmAfternoon_MeltsTheValley_From64To63Point4()
        {
            var depths = new SnowDepths();
            depths.StepHour(Sample(PrecipitationType.None, 0f), Sample(PrecipitationType.None, 0f, 4f), Melt, Settle);
            Assert.AreEqual(63.4f, depths.ValleyCm, 1e-3f);
        }

        [Test]
        public void DryColdDay_SettlesTheTop_ToBetween112And114()
        {
            var depths = new SnowDepths();
            for (var h = 0; h < 24; h++)
            {
                depths.StepHour(Sample(PrecipitationType.None, 0f), Sample(PrecipitationType.None, 0f), Melt, Settle);
            }

            Assert.Less(depths.TopCm, 114f);
            Assert.Greater(depths.TopCm, 112f);
            Assert.AreEqual(114.0 * Math.Pow(1.0 - Settle, 24), depths.TopCm, 1e-3, "0.05 % of the depth per dry cold hour");
        }

        [Test]
        public void ADepth_NeverGoesBelowZero()
        {
            var depths = new SnowDepths();
            depths.Restore(114f, 0.2f);
            depths.StepHour(Sample(PrecipitationType.None, 0f), Sample(PrecipitationType.None, 0f, 6f), Melt, Settle);
            Assert.AreEqual(0f, depths.ValleyCm);
        }

        [Test]
        public void PausedGame_OnAWarmAfternoon_KeepsTheDepths_AndTheNextHourMelts()
        {
            var session = NewSession();
            var day = WarmValleyAfternoon(session);
            session.Calendar.Set(At(day, 14) + 600);
            session.Speed.Select(GameSpeed.Paused);
            var top = session.SnowDepths.TopCm;
            var valley = session.SnowDepths.ValleyCm;

            // A paused runner advances by real time × 0: a minute of frames moves nothing.
            for (var frame = 0; frame < 600; frame++)
            {
                session.Advance(0.1 * session.Speed.Factor);
            }

            Assert.AreEqual(top, session.SnowDepths.TopCm);
            Assert.AreEqual(valley, session.SnowDepths.ValleyCm);

            // Running on through 15:00 melts the valley.
            RunUntil(session, At(day, 15) + 60);
            Assert.Less(session.SnowDepths.ValleyCm, valley, "the warm hour melted the valley");
        }

        /// <summary>The first day whose valley air at 14:00 is above +2 °C with no snow.</summary>
        private static int WarmValleyAfternoon(GameSession session)
        {
            for (var d = 0; d < 300; d++)
            {
                var s = session.Weather.At(GameCalendar.LocalDateTimeAt(At(d, 14)), session.WeatherHeights.Village);
                if (s.AirC > 2f && s.SnowCm <= 0f)
                {
                    return d;
                }
            }

            Assert.Inconclusive("no warm valley afternoon in 300 days");
            return -1;
        }

        private static WeatherSample Sample(PrecipitationType type, float snow, float airC = -5f) =>
            new WeatherSample(WeatherPattern.FrontalSnow, airC, airC - 4f, 20f, 30f, 250f, 1f, 1500f, 5f, type, snow, 500f);

        [Test]
        public void SnowOvernight_ShowsTheNextMorning_AndPausedKeepsEverything()
        {
            var session = NewSession();
            var night = SnowyNight(session.Weather);
            session.Calendar.Set(At(night, 21));
            var top = session.SnowDepths.TopCm;
            var expected = top;
            var fresh = 0f;
            var rates = session.Balance.Snow;
            for (var h = 21; h < 32; h++)
            {
                var sample = session.Weather.At(GameCalendar.LocalDateTimeAt(At(night, h)), session.WeatherHeights.Top);
                fresh += sample.SnowCm;
                expected = SnowDepths.Step(expected, sample, rates.MeltCmPerDegreeHour, rates.SettleFractionPerHour);
            }

            RunUntil(session, At(night + 1, 8));
            Assert.AreEqual(expected, session.SnowDepths.TopCm, 0.01f, "the night's snow, settled or melted hour by hour, is in the morning's depth");
            Assert.Greater(session.SnowDepths.TopCm, top + fresh * 0.5f, "most of the night's fresh snow is still there");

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
