using Mogul.Simulation.Economy.ResortValue;
using NUnit.Framework;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>Reputation: start, labels, nightly update, asymmetry and trend (resort-reputation spec; task 5.1).</summary>
    public sealed class ReputationTests
    {
        private static Reputation New() => new Reputation(ResortValueTuning.CreateDefault());

        [Test]
        public void ANewGame_StartsAtTwenty_Unknown_Steady()
        {
            var r = New();
            Assert.AreEqual(20.0, r.Value);
            Assert.AreEqual("Unknown", r.Label);
            Assert.AreEqual(ReputationTrend.Steady, r.Trend);
        }

        [TestCase(24.9, "Unknown")]
        [TestCase(25, "Known locally")]
        [TestCase(45, "Well known")]
        [TestCase(64.9, "Well known")]
        [TestCase(65, "Renowned")]
        [TestCase(85, "World famous")]
        public void Labels_FollowTheBands(double value, string label) =>
            Assert.AreEqual(label, Reputation.LabelOf(value, ResortValueTuning.CreateDefault()));

        [Test]
        public void TowardsSeventy_RisesEveryNight_WithoutOvershooting_AndStaysBelowSeventyAfterAWeek()
        {
            var r = New();
            var previous = r.Value;
            for (var night = 1; night <= 60; night++)
            {
                r.Night(70);
                Assert.Greater(r.Value, previous, "night " + night);
                Assert.Less(r.Value, 70.0);
                previous = r.Value;
                if (night == 1)
                {
                    Assert.AreEqual(21.5, r.Value, 1e-6);
                }

                if (night == 7)
                {
                    Assert.AreEqual(29.6, r.Value, 0.05);
                    Assert.Less(r.Value, 70.0);
                }
            }
        }

        [Test]
        public void AFall_IsLargerThanARise_ForTheSameGap()
        {
            var up = New();
            up.Restore(50, null);
            up.Night(70);
            var down = New();
            down.Restore(50, null);
            down.Night(30);
            Assert.Greater(50 - down.Value, up.Value - 50);
        }

        [Test]
        public void Ratings_BlendIntoTheTarget()
        {
            var r = New();
            Assert.AreEqual(70.0, r.Target(70, 20, 0), 1e-6, "no ratings: the value alone");
            Assert.AreEqual(0.4 * 70 + 0.6 * 20, r.Target(70, 20, 50), 1e-5);
            Assert.AreEqual(0.7 * 70 + 0.3 * 20, r.Target(70, 20, 25), 1e-5);
        }

        [Test]
        public void Trend_ComparesWithSevenNightsAgo_WithAOnePointThreshold()
        {
            var r = New();
            r.Restore(50, new[] { 48.0, 49, 49, 49, 50, 50, 50 });
            Assert.AreEqual(ReputationTrend.Rising, r.Trend);      // 50 − 48 = 2
            r.Restore(50, new[] { 49.5, 50, 50, 50, 50, 50, 50 });
            Assert.AreEqual(ReputationTrend.Steady, r.Trend);
            r.Restore(50, new[] { 52.0, 50, 50, 50, 50, 50, 50 });
            Assert.AreEqual(ReputationTrend.Falling, r.Trend);
            r.Night(50);
            CollectionAssert.AreEqual(new[] { 50.0, 50, 50, 50, 50, 50, 50 }, r.History(), "the oldest value drops out");
        }
    }
}
