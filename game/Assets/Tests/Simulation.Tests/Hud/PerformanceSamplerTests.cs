using Mogul.UI.Game;
using NUnit.Framework;
using UnityEditor;

namespace Mogul.Tests
{
    /// <summary>The performance overlay's sampler maths (game-ui-performance-overlay tasks 1.2 and 1.3).</summary>
    public sealed class PerformanceSamplerTests
    {
        [Test]
        public void SixtyEvenFrames_GiveSixtyFps_AndTheirFrameTime()
        {
            var window = new FrameTimeWindow(1024, 1f);
            for (var i = 0; i < 60; i++)
            {
                window.Add(1f / 60f);
            }

            window.Measure(out var fps, out var average, out var worst);
            Assert.That(fps, Is.EqualTo(60.0).Within(0.1));
            Assert.That(average, Is.EqualTo(16.667).Within(0.01));
            Assert.That(worst, Is.EqualTo(16.667).Within(0.01));
        }

        [Test]
        public void OnlyTheLastSecondCounts_AndTheWorstFrameIsTheLongest()
        {
            var window = new FrameTimeWindow(1024, 1f);
            for (var i = 0; i < 60; i++)
            {
                window.Add(0.05f); // three seconds at 20 fps, long ago
            }

            for (var i = 0; i < 29; i++)
            {
                window.Add(1f / 30f);
            }

            window.Add(0.04f); // one 40 ms hitch
            window.Measure(out var fps, out var average, out var worst);
            Assert.That(fps, Is.EqualTo(30.0).Within(0.5), "about 30 fps over the last second");
            Assert.That(average, Is.EqualTo(33.3).Within(0.5));
            Assert.That(worst, Is.EqualTo(40.0).Within(0.01));
        }

        [Test]
        public void TheBufferWrapsAround_WithoutLosingTheNewestFrames()
        {
            var window = new FrameTimeWindow(8, 1f);
            for (var i = 0; i < 20; i++)
            {
                window.Add(0.01f);
            }

            window.Add(0.02f);
            Assert.That(window.Count, Is.EqualTo(8));
            window.Measure(out var fps, out var average, out var worst);
            Assert.That(average, Is.EqualTo((7 * 10.0 + 20.0) / 8).Within(0.01));
            Assert.That(worst, Is.EqualTo(20.0).Within(0.01));
            Assert.That(fps, Is.EqualTo(8 / 0.09).Within(0.1));
        }

        [Test]
        public void AnEmptyWindow_IsNotAvailable()
        {
            var window = new FrameTimeWindow(16, 1f);
            window.Add(0f); // ignored
            window.Measure(out var fps, out var average, out var worst);
            Assert.IsFalse(PerformanceSample.Has(fps));
            Assert.IsFalse(PerformanceSample.Has(average));
            Assert.IsFalse(PerformanceSample.Has(worst));
        }

        [Test]
        public void CpuLoad_IsProcessorTimeOverWallTime_DividedByCores()
        {
            Assert.That(PerformanceSampler.CpuLoadPercent(1.0, 1.0, 4), Is.EqualTo(25.0).Within(1e-9), "one busy core of four");
            Assert.That(PerformanceSampler.CpuLoadPercent(0.5, 0.25, 8), Is.EqualTo(25.0).Within(1e-9), "two cores' worth of eight");
            Assert.That(PerformanceSampler.CpuLoadPercent(0.0, 1.0, 8), Is.EqualTo(0.0));
            Assert.That(PerformanceSampler.CpuLoadPercent(9.0, 1.0, 8), Is.EqualTo(100.0), "never above all cores");
        }

        [Test]
        public void CpuLoad_WithoutElapsedTimeOrCores_IsNotAvailable()
        {
            Assert.IsFalse(PerformanceSample.Has(PerformanceSampler.CpuLoadPercent(1.0, 0.0, 4)));
            Assert.IsFalse(PerformanceSample.Has(PerformanceSampler.CpuLoadPercent(1.0, 1.0, 0)));
            Assert.IsFalse(PerformanceSample.Has(PerformanceSampler.CpuLoadPercent(double.NaN, 1.0, 4)));
        }

        [Test]
        public void AnUnavailableSample_HasNoFigures()
        {
            var sample = PerformanceSample.Unavailable;
            Assert.IsFalse(PerformanceSample.Has(sample.GpuMs));
            Assert.IsFalse(PerformanceSample.Has(sample.CpuLoadPercent));
            Assert.IsFalse(PerformanceSample.Has(sample.GfxUsedBytes));
            Assert.IsTrue(PerformanceSample.Has(12.5));
        }

        [Test]
        public void StartingAndStopping_StartsAndDisposesTheRecorders()
        {
            var sampler = new PerformanceSampler();
            Assert.That(sampler.RecordersRunning, Is.Zero, "nothing runs before Start");
            sampler.Start();
            try
            {
                Assert.IsTrue(sampler.IsRunning);
                Assert.That(sampler.RecordersRunning, Is.GreaterThan(0), "the memory counters record");
                sampler.RecordFrame(1f / 60f);
                var sample = sampler.Sample();
                Assert.That(sample.Fps, Is.EqualTo(60.0).Within(0.1));
            }
            finally
            {
                sampler.Stop();
            }

            Assert.IsFalse(sampler.IsRunning);
            Assert.That(sampler.RecordersRunning, Is.Zero, "nothing runs after Stop");
            sampler.RecordFrame(0.1f);
            Assert.That(sampler.Frames.Count, Is.EqualTo(1), "a stopped sampler records no frames");
        }

        /// <summary>Task 1.2: FrameTimingManager reports thread and GPU times without a profiler attached.</summary>
        [Test]
        public void FrameTimingStatsAreEnabledInPlayerSettings() => Assert.IsTrue(PlayerSettings.enableFrameTimingStats);
    }
}
