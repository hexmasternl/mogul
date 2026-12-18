using Mogul.Simulation.Buildings;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Services;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>The valley road, road placement and road costs (game-play-parking-roads-shuttle 1.2–1.4).</summary>
    public sealed class RoadTests
    {
        /// <summary>A flat 600 m test map (all valley) with the valley road along x = 300 from the south edge.</summary>
        public static GameSession Session(float slopeDegrees = 0f)
        {
            var session = BuildServiceBuildingCommandTests.Session(slopeDegrees);
            session.LayValleyRoad(new[] { new float2(300f, 0f), new float2(300f, 300f) });
            return session;
        }

        [Test]
        public void ANewGame_HasTheMainRoad_AndAnOlderSaveToo()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            Assert.AreEqual(session.Balance.Start.BalanceTaler, session.BalanceTaler, "the main road is free");
            Assert.IsTrue(session.Roads.HasFixedRoad);
            Assert.AreEqual(InfrastructureTuning.MainRoad[0], session.Roads.MapEdgePoint);
            Assert.AreEqual(2, session.Roads.MapEdgeNodes.Count, "two map-edge ends");
            Assert.AreEqual(0f, session.Roads.MapEdgePointOf(0).x, "the west end is on the west map edge");
            Assert.AreEqual(0f, session.Roads.MapEdgePointOf(1).y, "the south end is on the south map edge");
            Assert.AreEqual(0.0, session.RoadRunningCostPerHourTaler(session.Prices), "and free to run");

            var snapshot = session.Capture();
            snapshot.Infrastructure = null; // an older save has no roads section
            var restored = BuildServiceBuildingCommandTests.Session();
            restored.RestoreFrom(snapshot);
            Assert.IsTrue(restored.Roads.HasFixedRoad);
            Assert.AreEqual(1, restored.Roads.Roads.Count);
        }

        [Test]
        public void EachRule_HasItsReason()
        {
            var session = Session();
            Assert.AreEqual(RoadIssue.StartOffRoad, session.CheckRoad(new[] { new float2(200f, 100f), new float2(250f, 100f) }).FirstIssue);
            Assert.AreEqual("Start on a road", RoadIssueText.Format(RoadIssue.StartOffRoad));
            Assert.IsTrue(session.CheckRoad(new[] { new float2(300f, 100f), new float2(200f, 100f), new float2(200f, 200f) }).IsValid);

            Assert.AreEqual(RoadIssue.TooSteep, Session(8f).CheckRoadSegment(new float2(300f, 100f), new float2(300f, 200f)));
            Assert.AreEqual(RoadIssue.None, Session(6f).CheckRoadSegment(new float2(300f, 100f), new float2(300f, 200f)));
            Assert.AreEqual("Too steep", RoadIssueText.Format(RoadIssue.TooSteep));

            var hilly = Session();
            hilly.Regions = new ServiceBuildingPlacementTests.Regions((x, z) => x < 250f ? MapRegion.Mountain : MapRegion.Valley);
            Assert.AreEqual(RoadIssue.OffValley, hilly.CheckRoadSegment(new float2(300f, 100f), new float2(200f, 100f)));
            Assert.AreEqual("Roads stay in the valley", RoadIssueText.Format(RoadIssue.OffValley));

            var fenced = Session();
            fenced.InPlayArea = p => p.x > 250f;
            Assert.AreEqual(RoadIssue.OutsidePlayArea, fenced.CheckRoadSegment(new float2(300f, 100f), new float2(200f, 100f)));

            Assert.IsTrue(new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MaintenanceGarageId, new float2(200f, 400f), 0f).Execute(session).Built);
            Assert.AreEqual(RoadIssue.BuildingInTheWay, session.CheckRoadSegment(new float2(300f, 400f), new float2(150f, 400f)));
            Assert.AreEqual("A building is in the way", RoadIssueText.Format(RoadIssue.BuildingInTheWay));

            Assert.IsTrue(new BuildParkingLotCommand(new float2(200f, 500f), 0f).Execute(session).Built);
            Assert.AreEqual(RoadIssue.LotInTheWay, session.CheckRoadSegment(new float2(300f, 500f), new float2(150f, 500f)));

            Assert.IsTrue(session.CheckRoadSegment(new float2(300f, 250f), new float2(100f, 250f)) == RoadIssue.None);
            foreach (RoadIssue issue in System.Enum.GetValues(typeof(RoadIssue)))
            {
                Assert.AreEqual(issue == RoadIssue.None, string.IsNullOrEmpty(RoadIssueText.Format(issue)), issue.ToString());
            }
        }

        [Test]
        public void ARoad_IsQuotedChargedAndRuns()
        {
            var session = Session();
            var points = new[] { new float2(300f, 100f), new float2(180f, 100f) };
            var quote = session.QuoteRoad(120f);
            Assert.AreEqual(120 * session.Prices.Infrastructure.RoadPerMetreTaler, quote.TotalTaler);
            var before = session.BalanceTaler;
            var hourly = session.RunningCostPerHourTaler();
            var built = new BuildRoadCommand(points, quote).Execute(session);
            Assert.IsTrue(built.Built);
            Assert.AreEqual(quote.TotalTaler, before - session.BalanceTaler);
            Assert.AreEqual(2, session.Roads.Roads.Count);
            Assert.AreEqual(hourly + 120.0 * session.Prices.Infrastructure.RoadRunningPerMetrePerHourTaler, session.RunningCostPerHourTaler(), 1e-6,
                "the road's snow clearing is booked every hour");
        }

        [Test]
        public void NotEnoughMoney_BuildsNoRoad()
        {
            var session = Session();
            session.BalanceTaler = 100;
            var result = new BuildRoadCommand(new[] { new float2(300f, 100f), new float2(180f, 100f) }).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(AffordabilityKind.TooExpensive, result.Affordability.Kind);
            Assert.AreEqual(1, session.Roads.Roads.Count);
        }
    }
}
