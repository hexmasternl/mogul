using System;
using Mogul.Simulation.Weather;
using NUnit.Framework;

namespace Mogul.Tests.Weather
{
    /// <summary>Climate, daily cycle, patterns and weather elements (game-play-weather tasks 1.1–1.3).</summary>
    public sealed class WeatherServiceTests
    {
        // 1.1 Climate, altitude and the day

        [Test]
        public void NewYear_HasNoJumpInTheClimate()
        {
            WeatherPhysics.Climate(60f, out var dec31, out _, out _, out _);
            WeatherPhysics.Climate(61f, out var jan1, out _, out _, out _);
            Assert.Less(Math.Abs(dec31 - jan1), 0.5f);
        }

        [Test]
        public void Altitude_2400IsAbout7Point2DegreesColderThan1200()
        {
            var service = new WeatherService(42);
            for (var hour = 0; hour < 24; hour += 3)
            {
                var low = service.At(2026, 70, hour, 1200f).AirC;
                var high = service.At(2026, 70, hour, 2400f).AirC;
                Assert.AreEqual(7.2f, low - high, 0.5f);
            }
        }

        [Test]
        public void ClearDay_LowestHourBeforeSunrise_HighestBetween14And15()
        {
            const float sunrise = 7.6f;
            int lowest = 0, highest = 0;
            for (var h = 0; h < 24; h++)
            {
                var t = WeatherPhysics.DailyTemperature(-9f, 0f, 0f, sunrise, h);
                if (t < WeatherPhysics.DailyTemperature(-9f, 0f, 0f, sunrise, lowest))
                {
                    lowest = h;
                }

                if (t > WeatherPhysics.DailyTemperature(-9f, 0f, 0f, sunrise, highest))
                {
                    highest = h;
                }
            }

            Assert.That(lowest, Is.InRange((int)Math.Floor(sunrise - 1f), (int)Math.Ceiling(sunrise)));
            Assert.LessOrEqual(lowest, sunrise);
            Assert.GreaterOrEqual(lowest, sunrise - 1f);
            Assert.That(highest, Is.InRange(14, 15));
        }

        [Test]
        public void OvercastDay_HasASmallerRangeThanAClearOne()
        {
            float Range(float cloud) => WeatherPhysics.DailyTemperature(-9f, 0f, cloud, 7.5f, 14.5f) - WeatherPhysics.DailyTemperature(-9f, 0f, cloud, 7.5f, 7f);
            Assert.Less(Range(1f), Range(0f));
        }

        // 1.2 Seeds and patterns

        [Test]
        public void SameSeed_GivesTheSameSequence_InAnyOrder()
        {
            var inOrder = new WeatherService(7);
            var outOfOrder = new WeatherService(7);
            var day90 = outOfOrder.At(2026, 90, 12, 1800f);
            var day10 = outOfOrder.At(2026, 10, 12, 1800f);
            for (var d = 0; d < 120; d++)
            {
                Assert.AreEqual(inOrder.PatternOn(new DateTime(2026, 11, 1).AddDays(d)), outOfOrder.PatternOn(new DateTime(2026, 11, 1).AddDays(d)));
            }

            Assert.AreEqual(inOrder.At(2026, 10, 12, 1800f).AirC, day10.AirC);
            Assert.AreEqual(inOrder.At(2026, 90, 12, 1800f).AirC, day90.AirC);
            Assert.AreNotEqual(Sequence(new WeatherService(8)), Sequence(inOrder));
        }

        [Test]
        public void SpellLengths_HighPressure2To7_FrontalSnow1To2_FrontAlwaysLeadsToSnow()
        {
            for (ulong seed = 1; seed <= 30; seed++)
            {
                var s = Sequence(new WeatherService(seed));
                var start = 0;
                for (var i = 1; i <= s.Length; i++)
                {
                    if (i < s.Length && s[i] == s[start])
                    {
                        continue;
                    }

                    var length = i - start;
                    var last = i == s.Length;
                    if (s[start] == 'H' && start > 0 && !last)
                    {
                        Assert.That(length, Is.InRange(2, 7), "high pressure spell");
                    }

                    if (s[start] == 'S' && !last)
                    {
                        Assert.That(length, Is.InRange(1, 2), "frontal snow spell");
                    }

                    if (s[start] == 'A' && !last)
                    {
                        Assert.AreEqual('S', s[i], "front approaching leads to frontal snow");
                    }

                    start = i;
                }
            }
        }

        [Test]
        public void TwoDaysInOnePattern_DifferInTheirHourlyValues()
        {
            var service = new WeatherService(3);
            var s = Sequence(service);
            var d = s.IndexOf("HH", StringComparison.Ordinal);
            Assert.GreaterOrEqual(d, 0);
            Assert.AreNotEqual(service.At(2026, d, 12, 1200f).AirC, service.At(2026, d + 1, 12, 1200f).AirC);
        }

        private static string Sequence(WeatherService service)
        {
            var chars = new char[180];
            for (var d = 0; d < chars.Length; d++)
            {
                chars[d] = service.PatternOn(new DateTime(2026, 11, 1).AddDays(d)) switch
                {
                    WeatherPattern.HighPressure => 'H',
                    WeatherPattern.FrontApproaching => 'A',
                    WeatherPattern.FrontalSnow => 'S',
                    _ => 'W',
                };
            }

            return new string(chars);
        }

        // 1.3 Weather elements

        [Test]
        public void FreezingLevel1600_RainAt1200_SnowAt2400()
        {
            Assert.AreEqual(PrecipitationType.Rain, WeatherPhysics.TypeAt(1600f, 1200f));
            Assert.AreEqual(PrecipitationType.Snow, WeatherPhysics.TypeAt(1600f, 2400f));
            Assert.AreEqual(PrecipitationType.Sleet, WeatherPhysics.TypeAt(1600f, 1400f));
        }

        [Test]
        public void TenMillimetresAtMinus12_GiveAbout15Centimetres() =>
            Assert.AreEqual(15f, 10f * WeatherPhysics.SnowRatio(-12f), 0.5f);

        [Test]
        public void Minus10With40Kmh_FeelsBetweenMinus22AndMinus18() =>
            Assert.That(WeatherPhysics.WindChill(-10f, 40f), Is.InRange(-22f, -18f));

        [Test]
        public void Summit_IsWindierThanTheVillage()
        {
            var service = new WeatherService(5);
            Assert.Greater(service.At(2026, 40, 12, 2800f).WindKmh, service.At(2026, 40, 12, 1200f).WindKmh);
            Assert.AreEqual(2f, WeatherPhysics.WindFactor(2800f), 1e-4f);
            Assert.AreEqual(1.5f, WeatherPhysics.WindFactor(2400f), 1e-4f);
        }

        [Test]
        public void InsideTheCloud_IsWhiteout_AndClearAirIsGood()
        {
            Assert.AreEqual(VisibilityCategory.Whiteout,
                WeatherPhysics.Category(WeatherPhysics.Visibility(PrecipitationType.None, 0f, 2400f, 0.95f, 1900f)));
            Assert.AreEqual(VisibilityCategory.Good, WeatherPhysics.Category(WeatherPhysics.Visibility(PrecipitationType.None, 0f, 1200f, 0.95f, 1900f)));

            var service = new WeatherService(11);
            var s = Sequence(service);
            var d = s.IndexOf('H', 1);
            var noon = service.At(2026, d, 12, 1200f);
            Assert.AreEqual(VisibilityCategory.Good, noon.Visibility);
            Assert.AreEqual(SkyCondition.Sun, noon.Sky);
        }
    }
}
