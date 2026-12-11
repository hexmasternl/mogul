using Mogul.Simulation.Economy;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Services;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Parking lot placement, cost and capacity (game-play-visitor-spawning 3.1).</summary>
    public sealed class ParkingLotTests
    {
        private static readonly float2 At = new float2(420f, 200f); // clear of the main road, which climbs past x 200 to 290

        private static GameSession Session(float slopeDegrees = 0f) => BuildServiceBuildingCommandTests.Session(slopeDegrees);

        [Test]
        public void FlatValleyGround_IsValid_AndTheBuildIsCharged()
        {
            var session = Session();
            var check = session.CheckParkingLot(At, 0f);
            Assert.IsTrue(check.IsValid, check.Issue.ToString());
            var before = session.BalanceTaler;
            var result = new BuildParkingLotCommand(At, 0f).Execute(session);
            Assert.IsTrue(result.Built);
            Assert.AreEqual(60 * DefaultPrices.List.Parking.Type(ParkingLotDesign.Id).PerSpaceTaler, before - session.BalanceTaler, "60 spaces at the price per space");
            Assert.AreEqual(1, session.ParkingLots.Count);
            Assert.AreEqual(150, result.Lot.Capacity, "60 cars × 2.5");
            Assert.AreEqual(150, session.ParkingLots.TotalCapacity);
        }

        [Test]
        public void GroundSteeperThan5Degrees_IsTooSteep()
        {
            Assert.AreEqual(ServicePlacementIssue.None, Session(4f).CheckParkingLot(At, 0f).Issue, "4° is fine (and no relief limit)");
            Assert.AreEqual(ServicePlacementIssue.TooSteep, Session(6f).CheckParkingLot(At, 0f).Issue);
            StringAssert.Contains("too steep", ServiceIssueTextOf(ServicePlacementIssue.TooSteep).ToLowerInvariant(), "the reason says it is too steep");
        }

        [Test]
        public void Overlap_IsRefused()
        {
            var session = Session();
            Assert.IsTrue(new BuildParkingLotCommand(At, 0f).Execute(session).Built);
            Assert.AreEqual(ServicePlacementIssue.SpaceTaken, session.CheckParkingLot(At + new float2(10f, 5f), 30f).Issue, "on another lot");
            var garage = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MaintenanceGarageId, At, 0f).Execute(session);
            Assert.IsFalse(garage.Built, "buildings keep off a lot");
            Assert.AreEqual(ServicePlacementIssue.None, session.CheckParkingLot(At + new float2(60f, 0f), 0f).Issue, "beside it is fine");
        }

        [Test]
        public void ALot_HasARunningCost()
        {
            var session = Session();
            var before = session.RunningCostPerHourTaler();
            Assert.IsTrue(new BuildParkingLotCommand(At, 0f).Execute(session).Built);
            Assert.AreEqual(before + 60 * DefaultPrices.List.Parking.Type(ParkingLotDesign.Id).RunningPerSpacePerHourTaler, session.RunningCostPerHourTaler(), 1e-6);
        }

        [Test]
        public void TooLittleMoney_BuildsNothing()
        {
            var session = Session();
            session.BalanceTaler = 100;
            var result = new BuildParkingLotCommand(At, 0f).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(AffordabilityKind.TooExpensive, result.Affordability.Kind);
            Assert.AreEqual(0, session.ParkingLots.Count);
        }

        private static string ServiceIssueTextOf(ServicePlacementIssue issue) => Mogul.UI.Build.Services.ServiceIssueText.Format(issue);
    }
}
