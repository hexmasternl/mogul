using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>The lot's 8 m entry road and its road connection (parking-lots spec "Road connection"; game-play-parking-lot-upgrade 2.1).</summary>
    public sealed class EntryRoadTests
    {
        private static readonly float2 At = new float2(200f, 200f);

        [Test]
        public void TheEntryRoad_Runs8mOutOfTheFrontEdge()
        {
            var lot = new BuildParkingLotCommand(At, 0f).Execute(RoadTests.Session()).Lot;
            Assert.AreEqual(8f, math.distance(lot.Entrance, lot.EntryRoadEnd), 1e-3f);
            Assert.AreEqual(new float2(6f, 8f), lot.EntryRoadFootprint.SizeM);
            Assert.AreEqual(4f, math.distance(lot.Entrance, lot.RampFoot), 1e-3f, "the ramp is the inner 4 m");
        }

        [Test]
        public void EntryRoadOntoARoad_IsValid()
        {
            var session = RoadTests.Session();
            Assert.IsTrue(new BuildRoadCommand(new[] { new float2(300f, 220f), new float2(180f, 220f) }).Execute(session).Built);
            var check = session.CheckParkingLot(At, 0f);
            Assert.IsTrue(check.IsValid, check.Issue.ToString());
            var lot = new BuildParkingLotCommand(At, 0f).Execute(session).Lot;
            Assert.IsNotNull(lot);
            Assert.IsTrue(session.IsLotConnected(lot), "the entry road ends on the road");
        }

        [Test]
        public void BuiltAwayFromTheRoads_IsValidButNotConnected()
        {
            var session = RoadTests.Session();
            var at = new float2(250f, 150f); // the entry road ends 50 m from the valley road
            Assert.IsTrue(session.CheckParkingLot(at, 0f).IsValid);
            var lot = new BuildParkingLotCommand(at, 0f).Execute(session).Lot;
            Assert.IsNotNull(lot);
            Assert.IsFalse(session.IsLotConnected(lot));
            Assert.AreEqual(0, session.VisitorWorld.ParkingLots.Count, "an unconnected lot takes no visitors");
        }

        [Test]
        public void ConnectingLater_ToTheEndOfTheEntryRoad()
        {
            var session = RoadTests.Session();
            var lot = new BuildParkingLotCommand(At, 0f).Execute(session).Lot;
            Assert.IsFalse(session.IsLotConnected(lot));
            Assert.IsTrue(new BuildRoadCommand(new[] { new float2(300f, lot.EntryRoadEnd.y), lot.EntryRoadEnd }).Execute(session).Built);
            Assert.IsTrue(session.IsLotConnected(lot));
            Assert.AreEqual(1, session.VisitorWorld.ParkingLots.Count);
        }

        [Test]
        public void ARoadByTheEntranceOnly_DoesNotConnect()
        {
            var session = RoadTests.Session();
            var lot = new BuildParkingLotCommand(At, 0f).Execute(session).Lot;
            // A road along the back edge: 25 m + 8 m from the end of the entry road.
            Assert.IsTrue(new BuildRoadCommand(new[] { new float2(300f, 184f), new float2(180f, 184f) }).Execute(session).Built);
            Assert.IsFalse(session.IsLotConnected(lot), "the connection is computed from the end of the entry road");
        }

        [Test]
        public void TheEntryRoad_IsKeptOffBuildings()
        {
            var session = RoadTests.Session();
            Assert.IsTrue(new BuildParkingLotCommand(new float2(200f, 230f), 0f).Execute(session).Built, "a lot just in front");
            var check = session.CheckParkingLot(At, 0f);
            Assert.AreEqual(ServicePlacementIssue.SpaceTaken, check.Issue, "the entry road would run into the other lot");
        }

        [Test]
        public void CarsDrive_FromTheRoads_AlongTheEntryRoad_ToTheBay()
        {
            var (session, lot) = CarTests.ConnectedLot();
            var route = CarSystem.RouteIn(session.Roads, lot, 0, out _);
            var end = route.IndexOf(lot.EntryRoadEnd);
            Assert.GreaterOrEqual(end, 0, "the route reaches the end of the entry road");
            Assert.AreEqual(lot.Entrance, route[end + 1], "then the entry road and ramp to the entrance");
            var inLot = lot.InLotRoute(0);
            Assert.AreEqual(end + 1 + inLot.Count, route.Count, "then the straight in-lot legs (game-play-parked-car-bays D3)");
            for (var i = 0; i < inLot.Count; i++)
            {
                Assert.AreEqual(inLot[i], route[end + 1 + i]);
            }

            Assert.AreEqual(lot.BayPosition(0), route[route.Count - 1]);
        }
    }
}
