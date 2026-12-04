using Mogul.Simulation.Time;
using NUnit.Framework;

namespace Mogul.Tests.Time
{
    /// <summary>The sun model against the seasons.md §3 table (game-hud-time-of-day task 2.1, daylight-cycle spec).</summary>
    public sealed class SunPositionTests
    {
        private const double MinuteTolerance = 3.0;
        private const double DegreeTolerance = 1.0;

        // year, month, day, civil dawn, sunrise, solar noon, sunset, civil dusk, noon elevation (seasons.md §3)
        private static readonly object[] Table =
        {
            new object[] { 2026, 11, 1, "06:38", "07:09", "12:14", "17:18", "17:49", 30 },
            new object[] { 2026, 11, 15, "06:57", "07:30", "12:15", "17:00", "17:32", 26 },
            new object[] { 2026, 12, 1, "07:17", "07:51", "12:19", "16:48", "17:21", 22 },
            new object[] { 2026, 12, 21, "07:34", "08:09", "12:28", "16:47", "17:22", 21 },
            new object[] { 2027, 1, 1, "07:37", "08:12", "12:33", "16:54", "17:29", 21 },
            new object[] { 2027, 1, 15, "07:35", "08:08", "12:39", "17:09", "17:43", 23 },
            new object[] { 2027, 2, 1, "07:21", "07:53", "12:43", "17:33", "18:05", 27 },
            new object[] { 2027, 2, 15, "07:03", "07:34", "12:44", "17:54", "18:25", 31 },
            new object[] { 2027, 3, 1, "06:41", "07:11", "12:43", "18:15", "18:45", 36 },
            new object[] { 2027, 3, 15, "06:15", "06:45", "12:40", "18:34", "19:04", 42 },
            new object[] { 2027, 3, 27, "05:52", "06:22", "12:36", "18:50", "19:20", 46 },
            new object[] { 2027, 3, 28, "06:50", "07:20", "13:36", "19:52", "20:22", 47 },
            new object[] { 2027, 4, 1, "06:42", "07:12", "13:34", "19:57", "20:27", 48 },
            new object[] { 2027, 4, 15, "06:14", "06:45", "13:30", "20:15", "20:46", 53 },
            new object[] { 2027, 4, 30, "05:47", "06:20", "13:27", "20:35", "21:07", 59 },
        };

        [TestCaseSource(nameof(Table))]
        public void SunTimes_MatchTheSeasonsTable(int year, int month, int day, string dawn, string sunrise, string noon,
            string sunset, string dusk, int noonElevation)
        {
            var times = SunTimes.For(year, month, day);

            Assert.AreEqual(Minutes(dawn), times.CivilDawn, MinuteTolerance, "civil dawn");
            Assert.AreEqual(Minutes(sunrise), times.Sunrise, MinuteTolerance, "sunrise");
            Assert.AreEqual(Minutes(noon), times.SolarNoon, MinuteTolerance, "solar noon");
            Assert.AreEqual(Minutes(sunset), times.Sunset, MinuteTolerance, "sunset");
            Assert.AreEqual(Minutes(dusk), times.CivilDusk, MinuteTolerance, "civil dusk");
            Assert.AreEqual(noonElevation, times.NoonElevationDeg, DegreeTolerance, "noon elevation");
        }

        [Test]
        public void TheSun_RisesInTheEastSouthEast_On1November_AndTheSouthEast_On21December()
        {
            var november = SunTimes.For(2026, 11, 1);
            var december = SunTimes.For(2026, 12, 21);

            Assert.AreEqual(110, SunPosition.Compute(2026, 305, november.Sunrise, 30, 46).AzimuthDeg, 2.0);
            Assert.AreEqual(125, SunPosition.Compute(2026, 355, december.Sunrise, 30, 46).AzimuthDeg, 2.0);
        }

        [Test]
        public void At1000On1December_TheSunIsLowInTheSouthEast()
        {
            var sun = SunPosition.Compute(2026, 335, 10 * 60, 30, 46);

            Assert.That(sun.ElevationDeg, Is.InRange(0.0, 20.0));
            Assert.That(sun.AzimuthDeg, Is.InRange(90.0, 180.0));
        }

        private static double Minutes(string hhmm) => int.Parse(hhmm.Substring(0, 2)) * 60 + int.Parse(hhmm.Substring(3, 2));
    }
}
