using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using NUnit.Framework;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>Long queues lower Lift service (game-play-lift-queues 4.1, resort-value spec).</summary>
    public sealed class LiftQueueFactorTests
    {
        private static readonly VisitorSegment Anyone = Factors.Segment(SkillProfile.Intermediate);

        [TestCase(null, 1f)]
        [TestCase(0.0, 1f)]
        [TestCase(4.0, 1f)]
        [TestCase(5.0, 1f)]
        [TestCase(7.5, 0.95f)]
        [TestCase(10.0, 0.9f)]
        [TestCase(20.0, 0.7f)]
        [TestCase(25.0, 0.6f)]
        [TestCase(30.0, 0.5f)]
        [TestCase(45.0, 0.5f)]
        public void TheQueueMultiplier_FollowsTheCurve(double? minutes, float expected)
        {
            Assert.AreEqual(expected, LiftServiceProvider.QueueMultiplierFor(minutes, Factors.Tuning), 1e-5f);
        }

        [Test]
        public void ABaseOfEighty_WithTwentyMinutesYesterday_ScoresFiftySix()
        {
            // Ratio 1.0 scores 80 at full comfort: capacity = 400 × 0.8 × 3 = 960.
            var plain = new LiftServiceProvider(new FixedLifts(960f, 1f));
            Assert.AreEqual(80f, Factors.Score(plain, 400f, Anyone), 1e-3f);
            var busy = new LiftServiceProvider(new FixedLifts(960f, 1f), () => 20.0);
            Assert.AreEqual(56f, Factors.Score(busy, 400f, Anyone), 1e-3f);
        }

        [Test]
        public void FourMinutesYesterday_LeavesLiftServiceUnchanged()
        {
            var provider = new LiftServiceProvider(new FixedLifts(960f, 1f), () => 4.0);
            Assert.AreEqual(80f, Factors.Score(provider, 400f, Anyone), 1e-3f);
        }

        [Test]
        public void BeforeTheFirstCompleteDay_TheMultiplierIsOne()
        {
            var provider = new LiftServiceProvider(new FixedLifts(960f, 1f), () => null);
            Assert.AreEqual(80f, Factors.Score(provider, 400f, Anyone), 1e-3f);
            Assert.AreEqual(1f, provider.QueueMultiplier);
        }

        [Test]
        public void AmpleCapacityWithTwentyFiveMinutes_ReadsLiftQueuesAreTooLong()
        {
            var c = new ResortValueCalculator(Factors.Tuning);
            c.Register(new LiftServiceProvider(new FixedLifts(4800f, 1f), () => 25.0));
            c.Register(new AccommodationProvider(new FixedBeds(400, 100)));
            var result = c.Compute(400f);
            var reason = result.Reasons.FirstOrDefault(r => r.Factor == ResortFactor.LiftService);
            Assert.IsNotNull(reason, "Lift service is a top reason: " + string.Join(" | ", result.Reasons));
            Assert.AreEqual("Lift queues are too long (average wait 25 min)", reason.Text);
        }

        [Test]
        public void TooLittleCapacity_StillReadsNotEnoughCapacity_WhenQueuesCostLess()
        {
            var c = new ResortValueCalculator(Factors.Tuning);
            c.Register(new LiftServiceProvider(new FixedLifts(300f, 0.6f), () => 6.0));
            c.Register(new AccommodationProvider(new FixedBeds(400, 100)));
            var reason = c.Compute(400f).Reasons.First(r => r.Factor == ResortFactor.LiftService);
            StringAssert.StartsWith("Not enough lift capacity or comfort", reason.Text);
        }
    }
}
