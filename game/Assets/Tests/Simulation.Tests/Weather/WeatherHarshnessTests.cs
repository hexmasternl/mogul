using System;
using Mogul.Simulation.Session;
using Mogul.Simulation.Setup;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Weather;
using NUnit.Framework;

namespace Mogul.Tests.Weather
{
    /// <summary>
    /// Weather harshness on top of the map's climate (game-play-new-game-setup 2.4, 2.5; spec game-difficulty "Weather
    /// harshness" / "Harsh season", "Normal changes nothing").
    /// </summary>
    public sealed class WeatherHarshnessTests
    {
        private const ulong Seed = 0x5EED2026UL;

        /// <summary>The base-map season fingerprint of seed <see cref="Seed"/> recorded before climate presets and difficulty existed (see <see cref="WeatherClimatePresetTests"/>).</summary>
        private const ulong BaseFingerprint = 13760274672794898886UL;

        private static WeatherHarshness Level(DifficultyLevel level) => DifficultyTable.Shipped.Weather(level);

        [Test]
        public void NormalHarshness_GivesTheRecordedPreChangeSeason()
        {
            Assert.AreEqual(BaseFingerprint, Fingerprint(new WeatherService(Seed, MapProfile.Base.Climate, WeatherHarshness.Normal)));
            Assert.AreEqual(BaseFingerprint, Fingerprint(new WeatherService(Seed, MapProfile.Base.Climate, Level(DifficultyLevel.Normal))),
                "the table's Normal");

            var session = GameSession.FromMap(Flat(), new MapCover(), setup: GameSetup.CareerNormal);
            session.UseWeatherSeed(Seed);
            Assert.AreEqual(BaseFingerprint, Fingerprint(session.Weather), "a Normal game's weather");
        }

        [Test]
        public void MildAndHarsh_StayDeterministic_AndDiffer()
        {
            foreach (var level in new[] { DifficultyLevel.Easy, DifficultyLevel.Hard })
            {
                var a = Fingerprint(new WeatherService(Seed, MapProfile.Base.Climate, Level(level)));
                var b = Fingerprint(new WeatherService(Seed, MapProfile.Base.Climate, Level(level)));
                Assert.AreEqual(a, b, level + ": the same seed gives the same weather");
                Assert.AreNotEqual(BaseFingerprint, a, level + " changes the weather");
            }
        }

        [Test]
        public void HarshSeason_HasLessFreshSnow_AndMoreWind()
        {
            var normal = new WeatherService(Seed, MapProfile.Base.Climate, WeatherHarshness.Normal);
            var harsh = new WeatherService(Seed, MapProfile.Base.Climate, Level(DifficultyLevel.Hard));
            var heights = MapProfile.Base;
            foreach (var altitude in new[] { heights.WeatherVillage, heights.WeatherTop })
            {
                float snowNormal = 0f, snowHarsh = 0f, windNormal = 0f, windHarsh = 0f;
                for (var day = 0; day < WeatherService.SeasonDays; day++)
                {
                    for (var hour = 0; hour < 24; hour++)
                    {
                        var n = normal.At(2026, day, hour, altitude);
                        var h = harsh.At(2026, day, hour, altitude);
                        snowNormal += n.SnowCm;
                        snowHarsh += h.SnowCm;
                        windNormal += n.WindKmh;
                        windHarsh += h.WindKmh;
                        Assert.AreEqual(n.Pattern, h.Pattern, "the pattern sequence does not depend on the harshness");
                    }
                }

                TestContext.WriteLine($"{altitude} m: fresh snow {snowNormal:0} → {snowHarsh:0} cm, mean wind {windNormal / 5280f:0.0} → {windHarsh / 5280f:0.0} km/h");
                Assert.Less(snowHarsh, snowNormal, $"less fresh snow at {altitude} m");
                Assert.AreEqual(1.2f, windHarsh / windNormal, 1e-3f, $"20 % more wind at {altitude} m");
            }
        }

        [Test]
        public void MildAir_IsHalfADegreeColder_HarshAirADegreeWarmer()
        {
            var normal = new WeatherService(Seed, MapProfile.Base.Climate, WeatherHarshness.Normal);
            var mild = new WeatherService(Seed, MapProfile.Base.Climate, Level(DifficultyLevel.Easy));
            var harsh = new WeatherService(Seed, MapProfile.Base.Climate, Level(DifficultyLevel.Hard));
            for (var day = 0; day < WeatherService.SeasonDays; day += 9)
            {
                var n = normal.At(2026, day, 12, 1800f).AirC;
                Assert.AreEqual(-0.5f, mild.At(2026, day, 12, 1800f).AirC - n, 0.1f, $"day {day}");
                Assert.AreEqual(1f, harsh.At(2026, day, 12, 1800f).AirC - n, 0.1f, $"day {day}");
            }
        }

        [Test]
        public void HarshnessStacksOnTheMapClimate()
        {
            var preset = new ClimatePreset(-2f, 1.1f);
            var stacked = WeatherPhysics.WithHarshness(preset, Level(DifficultyLevel.Hard));
            Assert.AreEqual(-1f, stacked.TemperatureOffset, 1e-6f);
            Assert.AreEqual(1.1f * 0.85f, stacked.PrecipitationFactor, 1e-6f);
            Assert.AreEqual(preset, WeatherPhysics.WithHarshness(preset, WeatherHarshness.Normal));
        }

        [Test]
        public void TheSessionsWeather_UsesTheGamesHarshness_AlsoAfterALoad()
        {
            var hard = new GameSetup(GameMode.Career, DifficultyValues.FromPreset(DifficultyPreset.Hard));
            var session = GameSession.FromMap(Flat(), new MapCover(), setup: hard);
            Assert.AreEqual(Level(DifficultyLevel.Hard), session.Weather.Harshness);
            session.UseWeatherSeed(Seed);
            Assert.AreEqual(Level(DifficultyLevel.Hard), session.Weather.Harshness, "a new seed keeps the harshness");
            Assert.AreEqual(MapProfile.Base.Climate, session.Weather.Climate, "the map's own preset is unchanged");

            var loaded = GameSession.Restore(session.Capture(), Flat(), new MapCover());
            Assert.AreEqual(Level(DifficultyLevel.Hard), loaded.Weather.Harshness);
            Assert.AreEqual(Seed, loaded.Weather.Seed);
            Assert.AreEqual(Fingerprint(session.Weather), Fingerprint(loaded.Weather));
        }

        private static HeightField Flat() => Mogul.Tests.Lifts.ChairLiftTestLines.Slope(10f);

        private static ulong Fingerprint(WeatherService service)
        {
            var hash = 14695981039346656037UL;
            for (var day = 0; day < WeatherService.SeasonDays; day++)
            {
                for (var hour = 0; hour < 24; hour += 3)
                {
                    foreach (var altitude in new[] { 1200f, 1800f, 2400f, 2800f })
                    {
                        var s = service.At(2026, day, hour, altitude);
                        hash = Mix(hash, (uint)s.Pattern);
                        hash = Mix(hash, Bits(s.AirC));
                        hash = Mix(hash, Bits(s.WindKmh));
                        hash = Mix(hash, Bits(s.CloudCover));
                        hash = Mix(hash, Bits(s.PrecipitationMm));
                        hash = Mix(hash, (uint)s.Type);
                        hash = Mix(hash, Bits(s.SnowCm));
                        hash = Mix(hash, Bits(s.VisibilityM));
                    }
                }
            }

            return hash;
        }

        private static uint Bits(float value) => BitConverter.ToUInt32(BitConverter.GetBytes(value), 0);

        private static ulong Mix(ulong hash, uint value) => (hash ^ value) * 1099511628211UL;
    }
}
