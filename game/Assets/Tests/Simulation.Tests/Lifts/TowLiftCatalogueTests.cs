using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;

namespace Mogul.Tests.Lifts
{
    /// <summary>The tow-lift-catalogue spec, value by value (tow lift task 1.1).</summary>
    public sealed class TowLiftCatalogueTests
    {
        [Test]
        public void ExactlyTwoTypes_WithPinnedIds()
        {
            Assert.AreEqual(2, TowLiftCatalogue.All.Count);
            CollectionAssert.AreEqual(new[] { "lift.tow.button", "lift.tow.tbar" }, TowLiftCatalogue.All.Select(t => t.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "Button lift", "T-bar" }, TowLiftCatalogue.All.Select(t => t.DisplayName).ToArray());
            Assert.AreEqual("T-bar", TowLiftCatalogue.Get("lift.tow.tbar").DisplayName);
            Assert.IsFalse(TowLiftCatalogue.TryGet("lift.tow.chair", out _));
        }

        [Test]
        public void Button_HasTheSpecValues()
        {
            var t = TowLiftCatalogue.Button;
            Assert.AreEqual(1, t.RidersPerCarrier);
            Assert.AreEqual(2.5f, t.MaxSpeed);
            Assert.AreEqual(14f, t.NominalSpacing);
            Assert.AreEqual(50f, t.MinLength);
            Assert.AreEqual(500f, t.MaxLength);
            Assert.AreEqual(30f, t.MaxGradientDeg);
            Assert.AreEqual(30f, t.NominalPoleSpacing);
            Assert.AreEqual(2.5f, t.Gauge);
        }

        [Test]
        public void TBar_HasTheSpecValues()
        {
            var t = TowLiftCatalogue.TBar;
            Assert.AreEqual(2, t.RidersPerCarrier);
            Assert.AreEqual(3.0f, t.MaxSpeed);
            Assert.AreEqual(20f, t.NominalSpacing);
            Assert.AreEqual(300f, t.MinLength);
            Assert.AreEqual(1500f, t.MaxLength);
            Assert.AreEqual(30f, t.MaxGradientDeg);
            Assert.AreEqual(30f, t.NominalPoleSpacing);
            Assert.AreEqual(3.2f, t.Gauge);
        }

        [Test]
        public void Capacity_FollowsSpeedAndSpacing()
        {
            Assert.AreEqual(642.86f, TowLiftFigures.NominalCapacity(TowLiftCatalogue.Button), 0.01f);
            Assert.AreEqual(5.6f, TowLiftFigures.IntervalSeconds(14f, 2.5f), 0.001f);
            Assert.AreEqual(1080f, TowLiftFigures.NominalCapacity(TowLiftCatalogue.TBar), 0.01f);
            Assert.AreEqual(6.67f, TowLiftFigures.IntervalSeconds(20f, 3f), 0.01f);
            Assert.AreEqual(540f, TowLiftFigures.Capacity(TowLiftCatalogue.TBar, 1.5f, 20f), 0.01f);
            Assert.AreEqual(0f, TowLiftFigures.Capacity(TowLiftCatalogue.TBar, 0f, 20f));
        }

        [Test]
        public void RideTime_IsLengthOverSpeed()
        {
            Assert.AreEqual(120f, TowLiftFigures.RideTimeSeconds(300f, 2.5f), 1e-4f);
            Assert.AreEqual(TowLiftFigures.RideTimeSeconds(300f, 2.5f), TowLiftFigures.RideTimeSeconds(300f, 2.5f));
        }
    }
}
