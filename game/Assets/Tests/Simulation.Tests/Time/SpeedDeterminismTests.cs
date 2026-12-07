using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Tests.Saving;
using NUnit.Framework;

namespace Mogul.Tests.Time
{
    /// <summary>
    /// The same resort and actions give the same game whatever the speed and frame rate (game-hud-time-controls task 1.4,
    /// time-controls spec "Same result at every speed").
    /// </summary>
    public sealed class SpeedDeterminismTests
    {
        /// <summary>Ten game hours by day: 600 simulation seconds at 60 game seconds each, 6000 steps.</summary>
        private const long TenGameHourSteps = 6000;

        /// <summary>Runs frames of the given real lengths in turn, at <paramref name="speed"/>, until the step target is reached.</summary>
        private static void Run(GameSession session, GameSpeed speed, double[] frames, long target)
        {
            session.Speed.Select(speed);
            var start = session.Clock.Steps;
            var i = 0;
            while (session.Clock.Steps - start < target)
            {
                var due = (target - (session.Clock.Steps - start)) * (double)session.Clock.StepSeconds;
                var frame = frames[i++ % frames.Length] * session.Speed.Factor;
                // The last frame stops on the target, the way the player would press Pause at that moment.
                session.Advance(frame < due ? frame : due);
            }
        }

        [Test]
        public void TenGameHours_AtPlayAndAtHyperSpeed_EndInTheSameGame()
        {
            var play = SaveTestWorld.Rich(out _, out _);
            var hyper = SaveTestWorld.Rich(out _, out _);
            var playFrames = new[] { 1.0 / 60.0, 1.0 / 30.0, 1.0 / 144.0 };
            var hyperFrames = new[] { 1.0 / 144.0, 1.0 / 20.0, 1.0 / 75.0, 0.2 };

            Run(play, GameSpeed.Play, playFrames, TenGameHourSteps);
            Run(hyper, GameSpeed.Hyper, hyperFrames, TenGameHourSteps);

            Assert.AreEqual(play.Clock.Steps, hyper.Clock.Steps, "the same steps ran");
            Assert.AreEqual(play.Calendar.GameSeconds, hyper.Calendar.GameSeconds, "game time");
            Assert.AreEqual(play.BalanceTaler, hyper.BalanceTaler, "balance");
            Assert.AreEqual(play.Visitors.Registry.Count, hyper.Visitors.Registry.Count, "visitor count");
            for (var i = 0; i < play.Lifts.TowLifts.Count; i++)
            {
                Assert.AreEqual(play.Lifts.TowLifts[i].State.CableOffset, hyper.Lifts.TowLifts[i].State.CableOffset, "tow lift " + i);
            }

            var a = play.Capture();
            var b = hyper.Capture();
            b.Clock = a.Clock; // only the leftover partial step may differ with the frame split
            CollectionAssert.AreEqual(
                SaveFormat.Encode(SaveTestWorld.Header(play), a, SaveFormat.Deflate),
                SaveFormat.Encode(SaveTestWorld.Header(play), b, SaveFormat.Deflate),
                "the whole game state, lift states included");
        }
    }
}
