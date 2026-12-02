using Mogul.Simulation.Snow;
using NUnit.Framework;

namespace Mogul.Tests.Snow
{
    public sealed class SnowAccumulatorTests
    {
        [Test]
        public void Placeholder_IsNotSnowingAtStart()
        {
            var source = new PlaceholderSnowfallSource();
            var snow = new SnowAccumulator(source);
            Assert.AreEqual(0f, source.RateCmPerHour);
            Assert.IsFalse(snow.IsSnowing);
            snow.Advance(24f);
            Assert.AreEqual(0f, snow.NewSnowCm);
        }

        [Test]
        public void Advance_AddsRateTimesHours()
        {
            var source = new PlaceholderSnowfallSource { RateCmPerHour = 2f };
            var snow = new SnowAccumulator(source);
            snow.Advance(1.5f);
            snow.Advance(0.25f);
            Assert.AreEqual(3.5f, snow.NewSnowCm, 1e-5f);
            Assert.IsTrue(snow.IsSnowing);
        }

        [Test]
        public void CoverStays_WhenTheRateReturnsToZero()
        {
            var source = new PlaceholderSnowfallSource { RateCmPerHour = 3f };
            var snow = new SnowAccumulator(source);
            snow.Advance(2f);
            Assert.AreEqual(6f, snow.NewSnowCm, 1e-5f);
            var roofBefore = SnowCoverage.Object(1f, SnowCoverage.ShackBaseSnow, 0.7f, snow.NewSnowCm);
            var groundBefore = SnowCoverage.Ground(SnowCoverage.ValleyBase, 0.7f, 0f, snow.NewSnowCm);

            source.RateCmPerHour = 0f;
            snow.Advance(48f);
            Assert.AreEqual(6f, snow.NewSnowCm, 1e-5f, "no melting");
            Assert.AreEqual(roofBefore, SnowCoverage.Object(1f, SnowCoverage.ShackBaseSnow, 0.7f, snow.NewSnowCm));
            Assert.AreEqual(groundBefore, SnowCoverage.Ground(SnowCoverage.ValleyBase, 0.7f, 0f, snow.NewSnowCm));
        }

        [Test]
        public void Reset_ReturnsToTheStandingCover()
        {
            var source = new PlaceholderSnowfallSource { RateCmPerHour = 4f };
            var snow = new SnowAccumulator(source);
            snow.Advance(1f);
            snow.Reset();
            Assert.AreEqual(0f, snow.NewSnowCm);
        }

        [Test]
        public void NegativeRatesAndTimes_AddNothing()
        {
            var source = new PlaceholderSnowfallSource { RateCmPerHour = -5f };
            var snow = new SnowAccumulator(source);
            Assert.AreEqual(0f, source.RateCmPerHour);
            source.RateCmPerHour = 2f;
            snow.Advance(-3f);
            Assert.AreEqual(0f, snow.NewSnowCm);
        }
    }
}
