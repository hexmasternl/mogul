using System;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Lifts;
using Mogul.Tests.Saving;
using NUnit.Framework;

namespace Mogul.Tests.Time
{
    /// <summary>
    /// The clock at each game speed, driven the way the runner drives it: real frame time × the speed factor
    /// (game-hud-time-controls task 1.3, time-controls spec "Five game speeds" and "Nothing is simulated while paused").
    /// </summary>
    public sealed class SpeedClockTests
    {
        private const double Frame = 1.0 / 60.0;

        private static GameSession NewSession() => GameSession.FromMap(ChairLiftTestLines.Slope(10f), new MapCover());

        /// <summary>One runner frame: <paramref name="realSeconds"/> × the session's speed factor.</summary>
        private static void RunFrame(GameSession session, double realSeconds) => session.Advance(realSeconds * session.Speed.Factor);

        private static void RunReal(GameSession session, double realSeconds)
        {
            var frames = (int)Math.Round(realSeconds / Frame);
            for (var i = 0; i < frames; i++)
            {
                RunFrame(session, Frame);
            }
        }

        [TestCase(GameSpeed.Play, 10, 15)]
        [TestCase(GameSpeed.Fast, 11, 0)]
        [TestCase(GameSpeed.Faster, 12, 0)]
        [TestCase(GameSpeed.Fastest, 15, 0)]
        public void SixtyRealSeconds_From1000_ReachTheirTime(GameSpeed speed, int hour, int minute)
        {
            var session = NewSession();
            session.Calendar.Set(10 * 3600);
            session.Speed.Select(speed);
            RunReal(session, 60.0);
            Assert.AreEqual(new DateTime(2026, 11, 1, hour, minute, 0), session.Calendar.LocalDateTime);
        }

        [Test]
        public void TheNightAtFastest_TakesAboutHalfARealSecond()
        {
            var session = NewSession();
            session.Calendar.Set(21 * 3600);
            session.Speed.Select(GameSpeed.Fastest);
            var real = 0.0;
            while (session.Calendar.LocalDateTime < new DateTime(2026, 11, 2, 8, 0, 0) && real < 10.0)
            {
                RunFrame(session, Frame);
                real += Frame;
            }

            Assert.That(real, Is.EqualTo(0.5).Within(0.25), "real seconds from 21:00 to 08:00 at Fastest");
        }

        [Test]
        public void FourRealMinutesAtPlay_From1000_Reach1100()
        {
            var session = NewSession();
            session.Calendar.Set(10 * 3600);
            session.Speed.Select(GameSpeed.Play);
            RunReal(session, 240.0);
            Assert.AreEqual(new DateTime(2026, 11, 1, 11, 0, 0), session.Calendar.LocalDateTime);
        }

        [Test]
        public void SixtyRealSecondsPaused_MoveNothing_WithARunningLift()
        {
            var session = SaveTestWorld.Rich(out _, out _);
            // The rich world ends before the lifts open at 08:30 (game-play-lift-opening-hours): move into the opening
            // hours and let the T-bar come up to speed first.
            session.Calendar.Set(session.Calendar.GameSeconds + 3600);
            for (var i = 0; i < 200; i++)
            {
                session.Step();
            }

            Assert.Greater(session.Lifts.TowLifts[0].State.Speed, 0f, "the T-bar runs");
            var before = SaveFormat.Encode(SaveTestWorld.Header(session), session.Capture(), SaveFormat.Deflate);
            var balance = session.BalanceTaler;
            var time = session.Calendar.GameSeconds;

            session.Speed.Select(GameSpeed.Paused);
            RunReal(session, 60.0);

            Assert.AreEqual(time, session.Calendar.GameSeconds, "the clock");
            Assert.AreEqual(balance, session.BalanceTaler, "the balance: no running costs");
            CollectionAssert.AreEqual(before, SaveFormat.Encode(SaveTestWorld.Header(session), session.Capture(), SaveFormat.Deflate),
                "the whole game state, carrier positions included");
        }
    }
}
