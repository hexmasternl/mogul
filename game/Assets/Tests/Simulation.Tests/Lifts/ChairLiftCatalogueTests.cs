using System.Linq;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;

namespace Mogul.Tests.Lifts
{
    /// <summary>The fixed-grip chairlift catalogue and figures (chair tasks 2.1, 2.2).</summary>
    public sealed class ChairLiftCatalogueTests
    {
        [Test]
        public void Catalogue_HasExactlyThreeTypes_WithPinnedIds()
        {
            CollectionAssert.AreEqual(new[] { "lift.chair.double", "lift.chair.triple", "lift.chair.quad" },
                ChairLiftCatalogue.All.Select(t => t.Id).ToArray());
            Assert.AreEqual(ChairLiftCatalogue.Triple.Id, ChairLiftCatalogue.Get("lift.chair.triple").Id);
            Assert.IsFalse(ChairLiftCatalogue.TryGet("lift.chair.six", out _));
        }

        [TestCase("lift.chair.double", 2, 22.4f, 4.0f)]
        [TestCase("lift.chair.triple", 3, 24.0f, 4.6f)]
        [TestCase("lift.chair.quad", 4, 25.6f, 5.2f)]
        public void EveryType_HasTheSpecValues(string id, int seats, float spacing, float gauge)
        {
            var type = ChairLiftCatalogue.Get(id);
            Assert.AreEqual(seats, type.Seats);
            Assert.AreEqual(3.2f, type.MaxSpeed);
            Assert.AreEqual(spacing, type.NominalSpacing);
            Assert.AreEqual(gauge, type.Gauge);
            Assert.AreEqual(300f, type.MinLength);
            Assert.AreEqual(2000f, type.MaxLength);
            Assert.AreEqual(45f, type.MaxGradientDeg);
            Assert.AreEqual(250f, type.MaxSpan);
            Assert.AreEqual(0.5f, type.MinSpeed);
            Assert.IsFalse(string.IsNullOrEmpty(type.DisplayName));
        }

        [Test]
        public void EveryChairliftSpeed_IsAboveEveryTowLift_AndBelowDetachables()
        {
            foreach (var chair in ChairLiftCatalogue.All)
            {
                foreach (var tow in TowLiftCatalogue.All)
                {
                    Assert.Greater(chair.MaxSpeed, tow.MaxSpeed, $"{chair} vs {tow}");
                }

                Assert.Less(chair.MaxSpeed, 5f);
            }
        }

        [TestCase("lift.chair.double", 7.0f, 1028.57f)]
        [TestCase("lift.chair.triple", 7.5f, 1440f)]
        [TestCase("lift.chair.quad", 8.0f, 1800f)]
        public void FullSpeed_IntervalsAndCapacities(string id, float interval, float capacity)
        {
            var type = ChairLiftCatalogue.Get(id);
            Assert.AreEqual(interval, ChairLiftFigures.IntervalSeconds(type.NominalSpacing, type.MaxSpeed), 1e-3f);
            Assert.AreEqual(capacity, ChairLiftFigures.NominalCapacity(type), 0.01f);
        }

        [Test]
        public void SlowerQuad_HasLessCapacity_AtTheSameSpacing()
        {
            var quad = ChairLiftCatalogue.Quad;
            Assert.AreEqual(1125f, ChairLiftFigures.Capacity(quad, 2.0f, quad.NominalSpacing), 0.01f);
            Assert.AreEqual(25.6f, quad.NominalSpacing);
        }

        [Test]
        public void RideTime_And_Repeatability()
        {
            Assert.AreEqual(375f, ChairLiftFigures.RideTimeSeconds(1200f, 3.2f), 1e-3f);
            Assert.AreEqual(ChairLiftFigures.RideTimeSeconds(1234.5f, 2.7f), ChairLiftFigures.RideTimeSeconds(1234.5f, 2.7f));
        }
    }
}
