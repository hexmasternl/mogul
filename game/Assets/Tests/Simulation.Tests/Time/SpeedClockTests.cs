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
    /// (game-hud-time-controls task 1.3, time-controls spec "Four game speeds" and "Nothing is simulated while paused").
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

        [TestCase(GameSpeed.Play, 11)]
        [TestCase(GameSpeed.FastForward, 13)]
        [TestCase(GameSpeed.Hyper, 20)]
        public void SixtyRealSeconds_From1000_ReachTheHour(GameSpeed speed, int hour)
        {
            var session = NewSession();
            session.Calendar.Set(10 * 3600);
            session.Speed.Select(speed);
            RunReal(session, 60.0);
            Assert.AreEqual(new DateTime(2026, 11, 1, hour, 0, 0), session.Calendar.LocalDateTime);
        }

        [Test]
        public void TheNightAtHyperSpeed_TakesAboutOneRealSecond()
        {
            var session = NewSession();
            session.Calendar.Set(21 * 3600);
            session.Speed.Select(GameSpeed.Hyper);
            var real = 0.0;
            while (session.Calendar.LocalDateTime < new DateTime(2026, 11, 2, 8, 0, 0) && real < 10.0)
            {
                RunFrame(session, Frame);
                real += Frame;
            }

            Assert.That(real, Is.EqualTo(1.0).Within(0.5), "real seconds from 21:00 to 08:00 at Hyper speed");
        }

        [Test]
        public void SixtyRealSecondsPaused_MoveNothing_WithARunningLift()
        {
            var session = SaveTestWorld.Rich(out _, out _);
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
