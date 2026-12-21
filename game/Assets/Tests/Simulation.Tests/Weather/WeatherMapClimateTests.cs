using System;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Weather;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Weather
{
    /// <summary>
    /// The weather on the catalogue's maps (game-play-map-selection 3.3, spec weather-service "A lower village is warmer"
    /// and "Valley and Top follow the map"), with the committed maps' own profiles.
    /// </summary>
    public sealed class WeatherMapClimateTests
    {
        private static MapProfile ProfileOf(string id)
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<MapCatalogue>(MapCatalogue.AssetPath);
            var entry = catalogue.Find(id);
            Assert.That(entry, Is.Not.Null, id);
            return entry.Profile;
        }

        /// <summary>The January average daily low at the profile's village over 200 seasons (the climate batch's seeds).</summary>
        private static double JanuaryLow(MapProfile profile)
        {
            const int seasons = 200;
            var start = new DateTime(2026, 11, 1);
            double sum = 0;
            var days = 0;
            for (var s = 0; s < seasons; s++)
            {
                var service = new WeatherService((ulong)(1000 + s * 7919), profile.Climate);
                for (var d = 0; d < 181; d++)
                {
                    if (start.AddDays(d).Month != 1)
                    {
                        continue;
                    }

                    var min = float.MaxValue;
                    for (var h = 0; h < 24; h++)
                    {
                        min = Math.Min(min, service.At(2026, d, h, profile.WeatherVillage).AirC);
                    }

                    sum += min;
                    days++;
                }
            }

            return sum / days;
        }

        [Test]
        public void ALowerVillageIsWarmer()
        {
            var baseLow = JanuaryLow(ProfileOf(MapCatalogue.BaseId));
            var lowRange = ProfileOf("low-range");
            var lowRangeLow = JanuaryLow(lowRange);
            Debug.Log($"January average low: base village (1,200 m) {baseLow:0.00} °C, low range village ({lowRange.WeatherVillage:0} m) {lowRangeLow:0.00} °C");
            Assert.That(lowRange.WeatherVillage, Is.EqualTo(lowRange.ValleyFloor), "the village sits at the map's own valley floor");
            Assert.That(lowRangeLow, Is.GreaterThan(baseLow), "the low range's village has the higher January average low");

            // The lapse rate gives 400 m lower ≈ 2.4 °C warmer; the preset adds its offset on top.
            Assert.That(lowRangeLow - baseLow, Is.EqualTo(2.4 + lowRange.Climate.TemperatureOffset).Within(0.5));
        }

        [Test]
        public void ValleyAndTopFollowTheMap()
        {
            var glacier = ProfileOf("glacier-range");
            var session = GameSession.FromMap(Mogul.Tests.Lifts.ChairLiftTestLines.Slope(10f), new MapCover(), profile: glacier);
            var heights = session.WeatherHeights;
            Assert.That(heights.Village, Is.EqualTo(glacier.ValleyFloor), "Valley is the glacier range's valley floor");
            Assert.That(heights.Top, Is.EqualTo(glacier.WeatherTop), "Top is the glacier range's top height");
            Assert.That(heights.Village, Is.Not.EqualTo(1200f));
            Assert.That(heights.Top, Is.Not.EqualTo(2400f));
            Assert.That(session.Weather.Climate, Is.EqualTo(glacier.Climate));

            // The readings the HUD and the snow depths use are taken at those heights.
            var now = session.Calendar.LocalDateTime;
            Assert.That(session.WeatherAt(heights.Village).AirC, Is.EqualTo(session.Weather.At(now, glacier.ValleyFloor).AirC));
            Assert.That(session.WeatherAt(heights.Top).AirC, Is.EqualTo(session.Weather.At(now, glacier.WeatherTop).AirC));
            Assert.That(session.WeatherAt(heights.Village).AirC, Is.LessThan(session.Weather.At(now, 1200f).AirC),
                "the glacier range's valley is colder than a valley at 1,200 m");
        }
    }
}
