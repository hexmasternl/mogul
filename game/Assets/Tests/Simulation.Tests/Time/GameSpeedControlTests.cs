using System.Collections.Generic;
using Mogul.Simulation.Session;
using NUnit.Framework;

namespace Mogul.Tests.Time
{
    /// <summary>The player's game speed model (game-hud-time-controls task 1.1, time-controls spec).</summary>
    public sealed class GameSpeedControlTests
    {
        [TestCase(GameSpeed.Paused, 0f)]
        [TestCase(GameSpeed.Play, 1f)]
        [TestCase(GameSpeed.FastForward, 3f)]
        [TestCase(GameSpeed.Hyper, 10f)]
        public void EachSpeed_GivesItsFactor(GameSpeed speed, float factor)
        {
            var control = new GameSpeedControl();
            control.Select(speed);
            Assert.AreEqual(speed, control.Current);
            Assert.AreEqual(factor, control.Factor);
            Assert.AreEqual(speed == GameSpeed.Paused, control.IsPaused);
        }

        [Test]
        public void AFreshControl_IsPaused_AndTogglesToPlay()
        {
            var control = new GameSpeedControl();
            Assert.IsTrue(control.IsPaused);
            Assert.AreEqual(GameSpeed.Play, control.LastRunning);
            control.TogglePause();
            Assert.AreEqual(GameSpeed.Play, control.Current);
        }

        [Test]
        public void Toggle_ReturnsToTheLastRunningSpeed()
        {
            var control = new GameSpeedControl();
            control.Select(GameSpeed.FastForward);
            control.TogglePause();
            Assert.AreEqual(GameSpeed.Paused, control.Current);
            control.TogglePause();
            Assert.AreEqual(GameSpeed.FastForward, control.Current);
            control.Select(GameSpeed.Hyper);
            control.Select(GameSpeed.Paused);
            control.TogglePause();
            Assert.AreEqual(GameSpeed.Hyper, control.Current);
        }

        [Test]
        public void Changed_FiresOncePerRealChange_AndNotOnReselecting()
        {
            var control = new GameSpeedControl();
            var seen = new List<GameSpeed>();
            control.Changed += seen.Add;
            control.Select(GameSpeed.Paused);
            control.Select(GameSpeed.Play);
            control.Select(GameSpeed.Play);
            control.TogglePause();
            control.TogglePause();
            control.Select(GameSpeed.Hyper);
            control.Select(GameSpeed.Hyper);
            CollectionAssert.AreEqual(new[] { GameSpeed.Play, GameSpeed.Paused, GameSpeed.Play, GameSpeed.Hyper }, seen);
        }

        [Test]
        public void Factors_AreTunable_ButPauseStaysZero()
        {
            var control = new GameSpeedControl(GameSpeed.Paused, new[] { 0f, 1f, 2f, 8f });
            control.Select(GameSpeed.Hyper);
            Assert.AreEqual(8f, control.Factor);
            control.SetFactor(GameSpeed.Hyper, 6f);
            Assert.AreEqual(6f, control.Factor);
            control.SetFactor(GameSpeed.Paused, 5f);
            Assert.AreEqual(0f, control.FactorOf(GameSpeed.Paused));
        }
    }
}
