using Mogul.Simulation.Economy.ResortValue;
using NUnit.Framework;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>The expected peak visitors D (resort-value.md §3; game-resort-value task 3.5).</summary>
    public sealed class PeakDemandTests
    {
        private static readonly ResortValueTuning T = ResortValueTuning.CreateDefault();

        [Test]
        public void WithoutHistory_TheEstimateIsUsed()
        {
            var demand = new PeakDemand();
            Assert.AreEqual(0, demand.ObservedPeak);
            Assert.AreEqual(270f, demand.Compute(T, 20f, 0), 1e-3f);   // 500 × 1.0 × 0.54
            Assert.AreEqual(950f, demand.Compute(T, 50f, 500), 1e-3f);  // 500 × 0.9 + 500 beds
        }

        [Test]
        public void AHigherObservedPeak_WinsOverTheEstimate()
        {
            var demand = new PeakDemand();
            demand.RecordDailyPeak(200);
            Assert.AreEqual(270f, demand.Compute(T, 20f, 0), 1e-3f);
            demand.RecordDailyPeak(800);
            Assert.AreEqual(800f, demand.Compute(T, 20f, 0), 1e-3f);
        }

        [Test]
        public void ThePeak_DropsOutAfterSevenDays()
        {
            var demand = new PeakDemand();
            demand.RecordDailyPeak(800);
            for (var i = 0; i < 6; i++)
            {
                demand.RecordDailyPeak(100);
            }

            Assert.AreEqual(800, demand.ObservedPeak);
            demand.RecordDailyPeak(100);
            Assert.AreEqual(100, demand.ObservedPeak);
            Assert.AreEqual(7, demand.Days);
        }
    }
}
