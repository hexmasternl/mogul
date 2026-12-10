using System;
using System.Linq;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Time;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Grooming
{
    /// <summary>Sessions, dates and slopes for the game-play-piste-grooming tests.</summary>
    public static class GroomingTestWorld
    {
        /// <summary>Game seconds of <paramref name="year"/>-<paramref name="month"/>-<paramref name="day"/> at <paramref name="hour"/>:<paramref name="minute"/> (winter, standard time).</summary>
        public static long At(int month, int day, int hour, int minute = 0, int year = 2026) =>
            (long)(new DateTime(year, month, day, hour, minute, 0) - GameClockSettings.Epoch).TotalSeconds;

        /// <summary>The day index of a date (days since 1 November 2026).</summary>
        public static long Day(int month, int day, int year = 2026) => GameCalendar.DayIndexAt(At(month, day, 12, 0, year));

        /// <summary>A session on a 1,200 m square rising along +Z at <paramref name="degrees"/>, its clock at <paramref name="gameSeconds"/>.</summary>
        public static GameSession Session(long gameSeconds, float degrees = 15f)
        {
            var session = GameSession.FromMap(FlattenCheckTests.Slope(degrees), new MapCover());
            session.InPlayArea = _ => true;
            session.Calendar.Set(gameSeconds);
            return session;
        }

        /// <summary>Builds a straight slope down the hill at map x <paramref name="x"/>.</summary>
        public static Slope BuildSlope(GameSession session, float x = 600f, float top = 1000f, float bottom = 400f, float width = 30f)
        {
            var result = session.BuildSlope(new SlopeRequest(new float2(x, top), 60f, new float2(x, bottom), 60f, null, width));
            Assert.That(result.Built, Is.True, string.Join(", ", result.Estimate.Plan.Issues.Select(i => i.Text)) + " " + result.Paid.Kind);
            return result.Slope;
        }
    }
}
