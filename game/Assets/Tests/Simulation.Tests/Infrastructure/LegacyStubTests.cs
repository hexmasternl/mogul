using System.Linq;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Saving;
using Mogul.Tests.Services;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>Older saves keep the valley road stub when something was joined to it (game-play-main-road-cars 1.3, design D3).</summary>
    public sealed class LegacyStubTests
    {
        private static Vec2 V(float x, float y) => new Vec2 { X = x, Y = y };

        /// <summary>A save written before the main road: no MainRoad marker.</summary>
        private static SaveSnapshot OlderSave()
        {
            var snapshot = BuildServiceBuildingCommandTests.Session().Capture();
            snapshot.Infrastructure.MainRoad = false;
            snapshot.Infrastructure.LegacyStub = false;
            return snapshot;
        }

        [Test]
        public void ARoadJoinedToTheOldStub_KeepsItAsAConnector_AndTheLotStaysConnected()
        {
            var snapshot = OlderSave();
            snapshot.Infrastructure.Roads.Add(new RoadSnapshot { Id = 1, Points = { V(2048f, 200f), V(2150f, 200f) } });
            snapshot.Infrastructure.NextRoadId = 2;
            snapshot.ParkingLots.Add(new ParkingLotSnapshot { Id = 1, Centre = V(2150f, 184.5f), YawDegrees = 0f }); // entrance by the road's end

            var session = BuildServiceBuildingCommandTests.Session();
            session.RestoreFrom(snapshot);

            Assert.IsNotNull(session.Roads.MainRoad, "the main road is in place");
            var stub = session.Roads.Roads.SingleOrDefault(r => r.Id == RoadNetwork.LegacyStubId);
            Assert.IsNotNull(stub, "the stub stays");
            Assert.IsTrue(stub.Fixed, "free and not removable");
            var join = stub.Points[stub.Points.Count - 1];
            Assert.That(session.Roads.MainRoad.Points.Any(p => math.distance(p, join) < 1f)
                        || session.Roads.DistanceTo(join) < 0.01f, "the stub joins the main road");
            Assert.IsTrue(session.IsLotConnected(session.ParkingLots.Find(1)), "the lot is still connected");
            Assert.AreEqual(0.0, session.RoadRunningCostPerHourTaler(session.Prices) - 102f * session.Prices.Infrastructure.RoadRunningPerMetrePerHourTaler, 1e-6,
                "the stub costs nothing to run");

            // Saved as a connector, so it is laid again on later loads.
            var again = session.Capture();
            Assert.IsTrue(again.Infrastructure.MainRoad);
            Assert.IsTrue(again.Infrastructure.LegacyStub);
            var reloaded = BuildServiceBuildingCommandTests.Session();
            reloaded.RestoreFrom(again);
            Assert.IsTrue(reloaded.Roads.Roads.Any(r => r.Id == RoadNetwork.LegacyStubId));
            Assert.IsTrue(reloaded.IsLotConnected(reloaded.ParkingLots.Find(1)));
        }

        [Test]
        public void NothingOnTheOldStub_DropsIt()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            session.RestoreFrom(OlderSave());
            Assert.AreEqual(1, session.Roads.Roads.Count, "only the main road");
            Assert.IsNotNull(session.Roads.MainRoad);
            Assert.IsFalse(session.Capture().Infrastructure.LegacyStub);
        }

        [Test]
        public void ANewSave_NeverLaysTheStub()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            var snapshot = session.Capture();
            snapshot.Infrastructure.Roads.Add(new RoadSnapshot { Id = 1, Points = { V(2048f, 200f), V(2150f, 200f) } });
            var restored = BuildServiceBuildingCommandTests.Session();
            restored.RestoreFrom(snapshot);
            Assert.IsFalse(restored.Roads.Roads.Any(r => r.Id == RoadNetwork.LegacyStubId), "a main-road save keeps what it saved");
        }
    }
}
