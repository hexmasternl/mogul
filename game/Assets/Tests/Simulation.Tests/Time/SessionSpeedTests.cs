using System;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Time;
using Mogul.Tests.Lifts;
using Mogul.Tests.Saving;
using NUnit.Framework;

namespace Mogul.Tests.Time
{
    /// <summary>Every session starts paused, a new one and a restored one alike (game-hud-time-controls task 1.2).</summary>
    public sealed class SessionSpeedTests
    {
        [Test]
        public void ANewSession_StartsPaused()
        {
            var session = GameSession.FromMap(ChairLiftTestLines.Slope(10f), new MapCover());
            Assert.AreEqual(GameSpeed.Paused, session.Speed.Current);
            Assert.IsTrue(session.Speed.IsPaused);
            Assert.AreEqual(0f, session.Speed.Factor);
        }

        [Test]
        public void ASessionRestoredFromASave_StartsPaused_EvenWhenSavedAtHyperSpeed()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            var local = (long)(new DateTime(2026, 12, 9, 14, 37, 0) - GameClockSettings.Epoch).TotalSeconds;
            session.Calendar.Set(local);
            session.Speed.Select(GameSpeed.Hyper);

            var file = SaveFormat.Encode(SaveTestWorld.Header(session), session.Capture(), SaveFormat.Deflate);
            var (_, decoded) = SaveFormat.Decode(file);
            var restored = GameSession.Restore(decoded, baseField, cover);

            Assert.AreEqual(GameSpeed.Paused, restored.Speed.Current, "the speed is not saved");
            Assert.AreEqual(GameSpeed.Play, restored.Speed.LastRunning, "Space picks Play on a loaded game");
            Assert.AreEqual(new DateTime(2026, 12, 9, 14, 37, 0), restored.Calendar.LocalDateTime);
        }
    }
}
