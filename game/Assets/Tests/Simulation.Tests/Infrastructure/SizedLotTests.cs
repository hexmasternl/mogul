using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>Sized, priced and road-connected parking lots (game-play-parking-roads-shuttle 2.1–2.4).</summary>
    public sealed class SizedLotTests
    {
        private static readonly float2 At = new float2(200f, 200f);

        [Test]
        public void TheDefaultLot_Has60SpacesFor150Visitors_AndSidesClamp()
        {
            var session = RoadTests.Session();
            var lot = new BuildParkingLotCommand(At, 0f).Execute(session).Lot;
            Assert.AreEqual(new float2(40f, 25f), lot.SizeM);
            Assert.AreEqual(60, lot.Spaces);
            Assert.AreEqual(150, lot.Capacity);
            Assert.AreEqual(new float2(60f, 20f), ParkingLotDesign.ClampSize(new float2(130f, 8f)), "sides stop at 60 m and 20 m (game-play-parking-lot-upgrade)");
            Assert.AreEqual(new float2(60f, 25f), ParkingLotDesign.ClampSize(new float2(62f, 27f)), "5 m steps");
            var big = new BuildParkingLotCommand(new float2(200f, 450f), 0f, null, new float2(60f, 30f)).Execute(session).Lot;
            Assert.AreEqual(108, big.Spaces, "60 × 30 m × 0.06");
            Assert.AreEqual(270, big.Capacity);
        }

        [Test]
        public void PricesArePerSpace()
        {
            var session = RoadTests.Session();
            var small = session.QuoteParkingLot(session.CheckParkingLot(At, 0f), new float2(40f, 25f));
            Assert.AreEqual(40_000, small.TotalTaler, 500, "a 60-space lot costs about what a lot cost before");
            var before = session.RunningCostPerHourTaler();
            Assert.IsTrue(new BuildParkingLotCommand(At, 0f).Execute(session).Built);
            var sixty = session.RunningCostPerHourTaler() - before;
            Assert.IsTrue(new BuildParkingLotCommand(new float2(200f, 450f), 0f, null, new float2(50f, 40f)).Execute(session).Built);
            var hundredTwenty = session.RunningCostPerHourTaler() - before - sixty;
            Assert.AreEqual(120, session.ParkingLots.All[1].Spaces);
            Assert.AreEqual(2.0 * sixty, hundredTwenty, 1e-6, "twice the spaces, twice the snow clearing");
        }

        [Test]
        public void OnlyConnectedLots_TakeDayVisitors()
        {
            var session = RoadTests.Session();
            var lot = new BuildParkingLotCommand(At, 0f).Execute(session).Lot;
            Assert.IsFalse(session.IsLotConnected(lot), "50 m from the nearest road");
            Assert.AreEqual(0, session.VisitorWorld.ParkingLots.Count, "an unconnected lot takes no visitors");
            Assert.IsTrue(new BuildRoadCommand(new[] { new float2(300f, 216f), new float2(200f, 216f) }).Execute(session).Built);
            Assert.IsTrue(session.IsLotConnected(lot), "connected once a road reaches its entrance");
            Assert.AreEqual(1, session.VisitorWorld.ParkingLots.Count);

            var second = new BuildParkingLotCommand(new float2(250f, 280f), 90f, null, new float2(50f, 40f)).Execute(session).Lot;
            Assert.IsNotNull(second);
            Assert.IsTrue(session.TryConnectLotForFree(second), "a free straight road from the valley road");
            Assert.AreEqual(450, session.ParkingLots.ConnectedCapacity, "150 + 300");
            var sum = 0;
            foreach (var home in session.VisitorWorld.ParkingLots)
            {
                sum += home.Capacity;
            }

            Assert.AreEqual(450, sum, "the day visitor cap");
        }

        [Test]
        public void ALotOverARoad_IsInvalid()
        {
            var session = RoadTests.Session();
            Assert.AreEqual(ServicePlacementIssue.SpaceTaken, session.CheckParkingLot(new float2(300f, 100f), 0f).Issue);
            Assert.AreEqual(ServicePlacementIssue.None, session.CheckParkingLot(new float2(240f, 100f), 0f).Issue, "beside it is fine");
        }
    }
}
