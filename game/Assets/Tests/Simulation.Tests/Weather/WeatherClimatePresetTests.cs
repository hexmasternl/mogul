using System;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Weather;
using NUnit.Framework;

namespace Mogul.Tests.Weather
{
    /// <summary>
    /// Spec weather-service "Climate preset applied" and "Base map weather unchanged" (game-play-map-selection 1.4).
    /// </summary>
    public sealed class WeatherClimatePresetTests
    {
        private const ulong Seed = 0x5EED2026UL;

        /// <summary>
        /// The fingerprint of a season of seed <see cref="Seed"/> on the base map, taken from the weather service before
        /// the climate preset existed. Any change to the base map's weather changes it.
        /// </summary>
        private const ulong BaseFingerprint = 13760274672794898886UL;

        [Test]
        public void BaseMapWeatherUnchanged()
        {
            Assert.AreEqual(BaseFingerprint, Fingerprint(new WeatherService(Seed)), "the seeded constructor");
            Assert.AreEqual(BaseFingerprint, Fingerprint(new WeatherService(Seed, MapProfile.Base.Climate)), "the base map's neutral preset");
        }

        [Test]
        public void ClimatePresetApplied()
        {
            var baseMap = new WeatherService(Seed, MapProfile.Base.Climate);
            var warmer = new WeatherService(Seed, new ClimatePreset(2f, 1f));
            for (var day = 0; day < WeatherService.SeasonDays; day += 7)
            {
                for (var hour = 0; hour < 24; hour += 5)
                {
                    foreach (var altitude in new[] { 1200f, 1800f, 2400f, 2800f })
                    {
                        var a = baseMap.At(2026, day, hour, altitude);
                        var b = warmer.At(2026, day, hour, altitude);
                        Assert.AreEqual(2f, b.AirC - a.AirC, 0.1f, $"day {day} {hour}:00 at {altitude} m");
                        Assert.AreEqual(a.Pattern, b.Pattern, "the pattern sequence does not depend on the preset");
                    }
                }
            }
        }

        [Test]
        public void PrecipitationFactorScalesTheWater()
        {
            var baseMap = new WeatherService(Seed);
            var wetter = new WeatherService(Seed, new ClimatePreset(0f, 1.5f));
            float dry = 0f, wet = 0f;
            for (var day = 0; day < WeatherService.SeasonDays; day++)
            {
                for (var hour = 0; hour < 24; hour++)
                {
                    dry += baseMap.At(2026, day, hour, 1200f).PrecipitationMm;
                    wet += wetter.At(2026, day, hour, 1200f).PrecipitationMm;
                }
            }

            Assert.Greater(dry, 0f);
            Assert.AreEqual(1.5f, wet / dry, 0.001f);
        }

        [Test]
        public void SessionWeatherUsesTheProfile()
        {
            var profile = MapProfile.Base;
            profile.Climate = new ClimatePreset(-2f, 1.1f);
            profile.WeatherTop = 2500f;
            var session = GameSession.FromMap(Flat(), new MapCover(), profile: profile);
            Assert.AreEqual(profile.Climate, session.Weather.Climate);
            Assert.AreEqual(2500f, session.WeatherHeights.Top);

            session.UseWeatherSeed(Seed);
            Assert.AreEqual(profile.Climate, session.Weather.Climate, "a new seed keeps the map's preset");

            Assert.IsTrue(GameSession.FromMap(Flat(), new MapCover()).Weather.Climate.IsNeutral, "the base map is neutral");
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
