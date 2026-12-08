using System.Linq;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;

namespace Mogul.Tests.Lifts
{
    /// <summary>The gondola catalogue (gondola task 1.1, specs/gondola-catalogue).</summary>
    public sealed class GondolaLiftCatalogueTests
    {
        [Test]
        public void ExactlyTwoTypes_WithPinnedIds()
        {
            CollectionAssert.AreEqual(new[] { "lift.gondola.8", "lift.gondola.10" }, GondolaLiftCatalogue.All.Select(t => t.Id).ToArray());
            Assert.AreEqual("Gondola 8", GondolaLiftCatalogue.Gondola8.DisplayName);
            Assert.AreEqual("Gondola 10", GondolaLiftCatalogue.Gondola10.DisplayName);
            Assert.IsTrue(GondolaLiftCatalogue.TryGet("lift.gondola.10", out var ten));
            Assert.AreEqual(10, ten.Seats);
            Assert.IsFalse(GondolaLiftCatalogue.TryGet("lift.detachable.eight", out _));
        }

        [TestCase("lift.gondola.8", 8, 6.4f)]
        [TestCase("lift.gondola.10", 10, 7.0f)]
        public void EveryTableValue_AndLimits(string id, int seats, float gauge)
        {
            var t = GondolaLiftCatalogue.Get(id);
            Assert.AreEqual(seats, t.Seats);
            Assert.AreEqual(6.0f, t.MaxSpeed);
            Assert.AreEqual(72f, t.NominalSpacing);
            Assert.AreEqual(gauge, t.Gauge, 1e-5f);
            Assert.AreEqual(1000f, t.MinLength);
            Assert.AreEqual(5000f, t.MaxLength);
            Assert.AreEqual(300f, t.MinSectionLength);
            Assert.AreEqual(3500f, t.MaxSectionLength);
            Assert.AreEqual(45f, t.MaxGradientDeg);
            Assert.AreEqual(400f, t.MaxSpan);
            Assert.AreEqual(1, t.MaxMidStations);
            Assert.AreEqual(90f, t.Comfort);
            Assert.AreEqual(0.1f, t.Exposure, 1e-6f);
            Assert.AreEqual(80f, t.WindLimitKmh);
            Assert.IsTrue(t.RidesBothWays);
            Assert.AreEqual("research.lifts.gondola", t.ResearchId);
        }

        [Test]
        public void BothGondolas_AreFasterThanEveryOtherLiftType()
        {
            var others = TowLiftCatalogue.All.Select(t => t.MaxSpeed)
                .Concat(ChairLiftCatalogue.All.Select(t => t.MaxSpeed))
                .Concat(DetachableLiftCatalogue.All.Select(t => t.MaxSpeed)).Max();
            foreach (var t in GondolaLiftCatalogue.All)
            {
                Assert.Greater(t.MaxSpeed, others, t.Id);
            }
        }

        [Test]
        public void LongLine_NeedsAMidStation()
        {
            var t = GondolaLiftCatalogue.Gondola8;
            Assert.IsFalse(GondolaLiftCatalogue.LengthsWithinLimits(t, 4200f, float.NaN), "one 4,200 m section is over 3,500 m");
            Assert.IsTrue(GondolaLiftCatalogue.LengthsWithinLimits(t, 4200f, 2000f));
            Assert.IsFalse(GondolaLiftCatalogue.LengthsWithinLimits(t, 1500f, 200f), "200 m section is under 300 m");
            Assert.IsFalse(GondolaLiftCatalogue.LengthsWithinLimits(t, 5200f, 2600f), "over the 5,000 m total");
            Assert.IsFalse(GondolaLiftCatalogue.LengthsWithinLimits(t, 900f, float.NaN), "under the 1,000 m total");
        }

        [Test]
        public void StationSpeed_IsATwentiethOfTheLineSpeed()
        {
            Assert.AreEqual(0.3f, GondolaLiftFigures.StationSpeed(GondolaLiftCatalogue.Gondola10, 6.0f), 1e-5f);
            Assert.AreEqual(0.2f, GondolaLiftFigures.StationSpeed(GondolaLiftCatalogue.Gondola8, 4.0f), 1e-5f);
        }

        [Test]
        public void Capacity_FollowsSpeedAndSpacing()
        {
            Assert.AreEqual(12f, GondolaLiftFigures.IntervalSeconds(72f, 6f), 1e-4f);
            Assert.AreEqual(2400f, GondolaLiftFigures.NominalCapacity(GondolaLiftCatalogue.Gondola8), 0.01f);
            Assert.AreEqual(3000f, GondolaLiftFigures.NominalCapacity(GondolaLiftCatalogue.Gondola10), 0.01f);
            Assert.AreEqual(1500f, GondolaLiftFigures.Capacity(GondolaLiftCatalogue.Gondola10, 3f, 72f), 0.01f);
        }

        [Test]
        public void Gondola_RidesBothWays_TBar_UpOnly()
        {
            Assert.IsTrue(GondolaLiftCatalogue.Gondola8.RidesBothWays);
            Assert.IsFalse(TowLiftCatalogue.TBar.RidesBothWays);
        }

        [Test]
        public void Gondola_BeatsACoveredEight_OnComfortAndExposure()
        {
            var eight = DetachableLiftCatalogue.Eight;
            var g8 = GondolaLiftCatalogue.Gondola8;
            Assert.AreEqual(90f, g8.Comfort);
            Assert.AreEqual(80f, eight.ComfortCovered);
            Assert.Greater(g8.Comfort, eight.ComfortCovered);
            Assert.Less(g8.Exposure, eight.CoveredExposure);
        }
    }
}
