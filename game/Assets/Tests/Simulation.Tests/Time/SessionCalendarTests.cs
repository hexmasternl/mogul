using System;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Time;
using Mogul.Tests.Lifts;
using NUnit.Framework;

namespace Mogul.Tests.Time
{
    /// <summary>The session advances the calendar in fixed steps (game-hud-time-of-day task 1.2, game-clock spec).</summary>
    public sealed class SessionCalendarTests
    {
        private static GameSession NewSession() => GameSession.FromMap(ChairLiftTestLines.Slope(10f), new MapCover());

        [Test]
        public void ANewSession_StartsOnSunday1November2026At0800()
        {
            IGameClockView clock = NewSession().ClockView;

            Assert.AreEqual(2026, clock.Year);
            Assert.AreEqual(11, clock.Month);
            Assert.AreEqual(1, clock.Day);
            Assert.AreEqual(8, clock.Hour);
            Assert.AreEqual(0, clock.Minute);
            Assert.AreEqual(DayOfWeek.Sunday, clock.Weekday);
            Assert.AreEqual(7 * 60 + 9, clock.SunriseMinutes, 3.0);
            Assert.AreEqual(17 * 60 + 18, clock.SunsetMinutes, 3.0);
        }

        [Test]
        public void TheSameSteps_GiveTheSameTime_AtDifferentFrameSplits()
        {
            var at30 = NewSession();
            var at144 = NewSession();

            // 600 steps = 60 s of simulation, once in 30 fps frames and once in 144 fps frames.
            for (var i = 0; i < 30 * 60; i++)
            {
                at30.Advance(1.0 / 30.0);
            }

            for (var i = 0; i < 144 * 60; i++)
            {
                at144.Advance(1.0 / 144.0);
            }

            Assert.AreEqual(600, at30.Clock.Steps);
            Assert.AreEqual(at30.Clock.Steps, at144.Clock.Steps);
            Assert.AreEqual(at30.Calendar.GameSeconds, at144.Calendar.GameSeconds);
            Assert.AreEqual(new DateTime(2026, 11, 1, 8, 15, 0), at30.Calendar.LocalDateTime, "600 steps of 1.5 game seconds");
        }

        [Test]
        public void SpeedZero_LeavesTheCalendarUnchanged()
        {
            var session = NewSession();
            var before = session.Calendar.GameSeconds;

            for (var i = 0; i < 30 * 60; i++)
            {
                session.Advance(1.0 / 60.0 * 0f); // 30 real seconds at speed 0
            }

            Assert.AreEqual(before, session.Calendar.GameSeconds);
        }

        [Test]
        public void SpeedFour_RunsAGameHourIn60RealSeconds()
        {
            var session = NewSession();
            session.Calendar.Set(10 * 3600);

            for (var i = 0; i < 60 * 60; i++)
            {
                session.Advance(1.0 / 60.0 * 4.0); // 60 real seconds at speed 4
            }

            Assert.AreEqual(new DateTime(2026, 11, 1, 11, 0, 0), session.Calendar.LocalDateTime);
        }

        [Test]
        public void LiftsKeepMovingInSimulationSeconds()
        {
            var session = NewSession();
            session.Advance(1.0);

            Assert.AreEqual(1.0, session.Clock.SimulatedSeconds, 1e-9, "one simulation second of physical motion");
            Assert.AreEqual(GameClockSettings.NewGameSeconds + 15, session.Calendar.GameSeconds, "15 game seconds");
        }
    }
}
