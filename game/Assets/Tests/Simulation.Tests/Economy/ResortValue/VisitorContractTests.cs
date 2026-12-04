using Mogul.Simulation.Economy.ResortValue;
using NUnit.Framework;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>Reputation factor, segment arrival weights and the early-leave rule (resort-reputation spec; task 5.2).</summary>
    public sealed class VisitorContractTests
    {
        private static readonly ResortValueTuning T = ResortValueTuning.CreateDefault();

        [Test]
        public void ReputationFactor_EndPoints()
        {
            Assert.AreEqual(0.3f, ReputationFactor.Of(0f, T), 1e-6f);
            Assert.AreEqual(1.5f, ReputationFactor.Of(100f, T), 1e-6f);
            Assert.AreEqual(0.54f, ReputationFactor.Of(20f, T), 1e-6f);
        }

        [Test]
        public void ABlackOnlyResort_WeighsExpertsAboveBeginners()
        {
            var pistes = new FixedPistes(new PisteInfo(5000f, PisteColour.Black));
            var c = new ResortValueCalculator(T);
            c.Register(new TerrainProvider(pistes));
            c.Register(new LiftServiceProvider(new FixedLifts(3000f, 0.8f)));
            var weights = SegmentArrivalWeights.Compute(c.Compute(500f), c.Segments, T);
            var sum = 0f;
            foreach (var w in weights)
            {
                sum += w;
            }

            Assert.AreEqual(1f, sum, 1e-5f);
            var beginner = Factors.Segment(SkillProfile.Beginner).Index;
            var expert = Factors.Segment(SkillProfile.Expert).Index;
            Assert.Greater(weights[expert] / c.Segments[expert].Share, weights[beginner] / c.Segments[beginner].Share);
            Assert.Greater(weights[expert], weights[beginner]);
        }

        [Test]
        public void MoodBelowTwenty_LeavesForTheDay()
        {
            var rule = new EarlyLeaveRule(T);
            Assert.IsTrue(rule.LeavesForDay(19.9f));
            Assert.IsFalse(rule.LeavesForDay(20f));
        }

        [Test]
        public void ThreeLowNights_EndAStay_AndAGoodNightResetsTheCount()
        {
            var rule = new EarlyLeaveRule(T);
            var empty = new ResortValueCalculator(T);
            empty.Register(new LiftServiceProvider(new FixedLifts(0f, 0f)));
            var failing = empty.Compute(300f);
            var good = new ResortValueCalculator(T);
            good.Register(new LiftServiceProvider(new FixedLifts(5000f, 1f)));
            var fine = good.Compute(300f);
            rule.RecordNight(failing);
            rule.RecordNight(failing);
            Assert.IsFalse(rule.EndsStay(0));
            rule.RecordNight(failing);
            Assert.IsTrue(rule.EndsStay(0));
            Assert.AreEqual(3, rule.LowAppealNights(0));
            rule.RecordNight(fine);
            Assert.IsFalse(rule.EndsStay(0));
            Assert.AreEqual(0, rule.LowAppealNights(0));
        }
    }
}
