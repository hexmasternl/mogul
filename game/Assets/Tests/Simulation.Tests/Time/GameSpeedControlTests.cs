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
        [TestCase(GameSpeed.Fast, 4f)]
        [TestCase(GameSpeed.Faster, 8f)]
        [TestCase(GameSpeed.Fastest, 20f)]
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
            control.Select(GameSpeed.Fast);
            control.TogglePause();
            Assert.AreEqual(GameSpeed.Paused, control.Current);
            control.TogglePause();
            Assert.AreEqual(GameSpeed.Fast, control.Current);
            control.Select(GameSpeed.Fastest);
            control.Select(GameSpeed.Paused);
            control.TogglePause();
            Assert.AreEqual(GameSpeed.Fastest, control.Current);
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
            control.Select(GameSpeed.Fastest);
            control.Select(GameSpeed.Fastest);
            CollectionAssert.AreEqual(new[] { GameSpeed.Play, GameSpeed.Paused, GameSpeed.Play, GameSpeed.Fastest }, seen);
        }

        [Test]
        public void Factors_AreTunable_ButPauseStaysZero()
        {
            var control = new GameSpeedControl(GameSpeed.Paused, new[] { 0f, 1f, 2f, 5f, 8f });
            control.Select(GameSpeed.Fastest);
            Assert.AreEqual(8f, control.Factor);
            control.SetFactor(GameSpeed.Fastest, 6f);
            Assert.AreEqual(6f, control.Factor);
            control.SetFactor(GameSpeed.Paused, 5f);
            Assert.AreEqual(0f, control.FactorOf(GameSpeed.Paused));
        }

        [Test]
        public void FourFactors_AreRefused_OnePerSpeedIsNeeded()
        {
            Assert.Throws<System.ArgumentException>(() => new GameSpeedControl(GameSpeed.Paused, new[] { 0f, 1f, 3f, 10f }));
        }

        [TestCase(GameSpeed.Play, 15f)]
        [TestCase(GameSpeed.Fast, 60f)]
        [TestCase(GameSpeed.Faster, 120f)]
        [TestCase(GameSpeed.Fastest, 300f)]
        public void TheGameTimeFactor_IsTheSpeedFactorTimesTheDayRate(GameSpeed speed, float gameSecondsPerRealSecond)
        {
            Assert.AreEqual(gameSecondsPerRealSecond, new GameSpeedControl().GameTimeFactorOf(speed));
        }
    }
}
