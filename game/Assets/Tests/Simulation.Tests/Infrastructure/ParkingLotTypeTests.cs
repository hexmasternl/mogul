using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>The Parking lot and Large parking lot types (parking-lots spec; game-play-parking-lot-upgrade 1.2).</summary>
    public sealed class ParkingLotTypeTests
    {
        private static readonly float2 At = new float2(200f, 200f);

        [Test]
        public void DefaultSize()
        {
            var lot = new BuildParkingLotCommand(At, 0f).Execute(RoadTests.Session()).Lot;
            Assert.AreEqual(ParkingLotTypes.Small.Id, lot.TypeId);
            Assert.AreEqual(new float2(40f, 25f), lot.SizeM);
            Assert.AreEqual(60, lot.Spaces);
            Assert.AreEqual(150, lot.Capacity);
        }

        [Test]
        public void DefaultLargeSize()
        {
            var lot = new BuildParkingLotCommand(At, 0f, null, null, ParkingLotTypes.Large.Id).Execute(RoadTests.Session()).Lot;
            Assert.IsNotNull(lot);
            Assert.AreEqual(ParkingLotTypes.Large.Id, lot.TypeId);
            Assert.AreEqual(new float2(80f, 50f), lot.SizeM);
            Assert.AreEqual(240, lot.Spaces);
            Assert.AreEqual(600, lot.Capacity);
        }

        [Test]
        public void SizeLimits()
        {
            Assert.AreEqual(new float2(60f, 20f), ParkingLotTypes.Small.ClampSize(new float2(75f, 10f)));
            Assert.AreEqual(new float2(60f, 25f), ParkingLotTypes.Small.ClampSize(new float2(62f, 27f)), "5 m steps");
        }

        [Test]
        public void LargeSizeLimits()
        {
            Assert.AreEqual(new float2(150f, 50f), ParkingLotTypes.Large.ClampSize(new float2(170f, 30f)));
            Assert.AreEqual(new float2(150f, 50f), ParkingLotDesign.ClampSize(new float2(170f, 30f), ParkingLotTypes.Large.Id));
        }

        [Test]
        public void ChargedOnConfirm()
        {
            var session = RoadTests.Session();
            var before = session.BalanceTaler;
            Assert.IsTrue(new BuildParkingLotCommand(At, 0f).Execute(session).Built);
            Assert.AreEqual(60 * session.Prices.Parking.Type(ParkingLotTypes.Small.Id).PerSpaceTaler, before - session.BalanceTaler);
        }

        [Test]
        public void LargeLotPrice()
        {
            var session = RoadTests.Session();
            var before = session.BalanceTaler;
            Assert.IsTrue(new BuildParkingLotCommand(At, 0f, null, null, ParkingLotTypes.Large.Id).Execute(session).Built);
            Assert.AreEqual(216_000, before - session.BalanceTaler, "Tl 60,000 + 240 × Tl 650");
        }

        [Test]
        public void BiggerLotCostsMoreToRun()
        {
            var session = RoadTests.Session();
            var before = session.RunningCostPerHourTaler();
            Assert.IsTrue(new BuildParkingLotCommand(At, 0f).Execute(session).Built);
            var sixty = session.RunningCostPerHourTaler() - before;
            Assert.IsTrue(new BuildParkingLotCommand(new float2(200f, 450f), 0f, null, new float2(50f, 40f)).Execute(session).Built);
            var hundredTwenty = session.RunningCostPerHourTaler() - before - sixty;
            Assert.AreEqual(2.0 * sixty, hundredTwenty, 1e-6);
        }

        [Test]
        public void OlderLots_GetTheirTypeFromTheirSize()
        {
            Assert.AreSame(ParkingLotTypes.Large, ParkingLotTypes.ForOlderLot(new float2(100f, 40f)));
            Assert.AreSame(ParkingLotTypes.Small, ParkingLotTypes.ForOlderLot(new float2(60f, 30f)));
        }
    }
}
