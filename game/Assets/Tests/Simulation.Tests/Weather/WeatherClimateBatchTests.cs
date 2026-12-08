using System;
using Mogul.Simulation.Weather;
using NUnit.Framework;
using UnityEngine;

namespace Mogul.Tests.Weather
{
    /// <summary>200 generated seasons follow the village climate table (game-play-weather task 1.4, design risks).</summary>
    public sealed class WeatherClimateBatchTests
    {
        private static readonly int[] Months = { 11, 12, 1, 2, 3, 4 };

        [Test]
        public void TwoHundredSeasons_MatchTheClimateTable()
        {
            var high = new double[13];
            var low = new double[13];
            var wetDays = new double[13];
            var days = new double[13];
            double snow1200 = 0, snow2400 = 0;
            const int seasons = 200;
            for (var s = 0; s < seasons; s++)
            {
                var service = new WeatherService((ulong)(1000 + s * 7919));
                var start = new DateTime(2026, 11, 1);
                for (var d = 0; d < 181; d++)
                {
                    var month = start.AddDays(d).Month;
                    float max = float.MinValue, min = float.MaxValue;
                    var wet = false;
                    for (var h = 0; h < 24; h++)
                    {
                        var v = service.At(2026, d, h, 1200f);
                        max = Math.Max(max, v.AirC);
                        min = Math.Min(min, v.AirC);
                        wet |= v.PrecipitationMm > 0f;
                        snow1200 += v.SnowCm;
                        snow2400 += service.At(2026, d, h, 2400f).SnowCm;
                    }

                    high[month] += max;
                    low[month] += min;
                    wetDays[month] += wet ? 1 : 0;
                    days[month]++;
                }
            }

            var report = "";
            var coldest = 0;
            var coldestMean = double.MaxValue;
            foreach (var m in Months)
            {
                var row = WeatherPhysics.TableRow(m);
                var h = high[m] / days[m];
                var l = low[m] / days[m];
                var wet = wetDays[m] / days[m] * DateTime.DaysInMonth(m >= 11 ? 2026 : 2027, m);
                report += $"month {m}: high {h:0.00} (table {row.High}), low {l:0.00} (table {row.Low}), precipitation days {wet:0.0} (table {row.PrecipitationDays})\n";
                Assert.AreEqual(row.High, h, 1.5, $"month {m} high");
                Assert.AreEqual(row.Low, l, 1.5, $"month {m} low");
                Assert.AreEqual(row.PrecipitationDays, wet, 2.0, $"month {m} precipitation days");
                if ((h + l) / 2 < coldestMean)
                {
                    coldestMean = (h + l) / 2;
                    coldest = m;
                }
            }

            report += $"season fresh snow: 1200 m {snow1200 / seasons:0} cm, 2400 m {snow2400 / seasons:0} cm";
            Debug.Log(report);
            Assert.AreEqual(1, coldest, "January is the coldest month");
            Assert.GreaterOrEqual(snow2400, 2 * snow1200, "fresh snow at 2,400 m is at least twice that at 1,200 m");
        }
    }
}
