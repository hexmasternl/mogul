using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services
{
    /// <summary>Building service buildings through the session (task 2.2).</summary>
    public sealed class BuildServiceBuildingCommandTests
    {
        private static readonly float2 Centre = new float2(300f, 300f);

        /// <summary>A flat 600 m map, or tilted along Z; trees 0 and 1 inside a Rescue station at <see cref="Centre"/>, tree 2 just outside.</summary>
        public static GameSession Session(float slopeDegrees = 0f)
        {
            var field = ServiceBuildingPlacementTests.Field((x, z) => 1200f + z * math.tan(math.radians(slopeDegrees)));
            var cover = new MapCover();
            var h = ServiceBuildingCatalogue.Get(ServiceBuildingKind.RescueStation).FootprintM * 0.5f;
            foreach (var p in new[] { Centre + new float2(1f, 2f), Centre + new float2(-h.x + 0.3f, -h.y + 0.3f), Centre + new float2(h.x + 0.2f, 0f) })
            {
                cover.Trees.Add(new TreePlacement { Position = p, Scale = 1f });
            }

            return GameSession.FromMap(field, cover);
        }

        private static BuildServiceBuildingResult Build(GameSession session, string id, float2? at = null, float yaw = 0f) =>
            new BuildServiceBuildingCommand(id, at ?? Centre, yaw).Execute(session);

        [Test]
        public void MaintenanceGarage_ComesWithTwoPisteGroomers()
        {
            var session = Session();
            var result = Build(session, ServiceBuildingCatalogue.MaintenanceGarageId, new float2(200f, 200f), 30f);
            Assert.IsTrue(result.Built, result.Placement.Issue.ToString());
            Assert.AreEqual(1, session.ServiceBuildings.Count);
            var b = session.ServiceBuildings.All[0];
            Assert.AreSame(result.Building, b);
            Assert.AreEqual(ServiceBuildingCatalogue.MaintenanceGarageId, b.DesignId);
            Assert.AreEqual(new float2(200f, 200f), b.Centre);
            Assert.AreEqual(30f, b.YawDegrees);
            Assert.AreEqual(1200f, b.FloorAltitude, 1e-3f);
            CollectionAssert.AreEqual(new[] { ServiceVehicleKind.PisteGroomer, ServiceVehicleKind.PisteGroomer }, b.Vehicles.Select(v => v.Kind).ToArray());
            CollectionAssert.AreEqual(new[] { 0, 1 }, b.Vehicles.Select(v => v.ParkingSpot).ToArray());
        }

        [Test]
        public void RescueStation_ComesWithASnowmobileAndASnowmobileWithRescueSled()
        {
            var session = Session();
            var b = Build(session, ServiceBuildingCatalogue.RescueStationId).Building;
            Assert.IsNotNull(b);
            CollectionAssert.AreEquivalent(new[] { ServiceVehicleKind.Snowmobile, ServiceVehicleKind.SnowmobileWithRescueSled },
                b.Vehicles.Select(v => v.Kind).ToArray());
        }

        [Test]
        public void MedicalCentre_ComesWithNoVehicles()
        {
            var session = Session();
            var b = Build(session, ServiceBuildingCatalogue.MedicalCentreId).Building;
            Assert.IsNotNull(b);
            Assert.AreEqual(0, b.Vehicles.Count);
        }

        [Test]
        public void VehicleIds_AreUniqueAcrossTheGame()
        {
            var session = Session();
            Build(session, ServiceBuildingCatalogue.MaintenanceGarageId, new float2(100f, 100f));
            Build(session, ServiceBuildingCatalogue.RescueStationId, new float2(200f, 100f));
            Build(session, ServiceBuildingCatalogue.MaintenanceGarageId, new float2(300f, 100f));
            var ids = session.ServiceBuildings.Vehicles.Select(v => v.Id).ToArray();
            Assert.AreEqual(6, ids.Length);
            CollectionAssert.AllItemsAreUnique(ids);
            CollectionAssert.AllItemsAreUnique(session.ServiceBuildings.All.Select(b => b.Id).ToArray());
        }

        [Test]
        public void ValidBuild_RemovesExactlyItsTrees_ThenRaisesTheEvent()
        {
            var session = Session();
            var events = new List<string>();
            int[] cleared = null;
            session.TreesCleared += t =>
            {
                events.Add("trees");
                cleared = t;
            };
            session.ServiceBuildingBuilt += _ => events.Add("building");

            Assert.IsTrue(Build(session, ServiceBuildingCatalogue.RescueStationId).Built);
            CollectionAssert.AreEqual(new[] { "trees", "building" }, events);
            CollectionAssert.AreEqual(new[] { 0, 1 }, cleared);
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, session.RemovedTrees.ToArray(), "the third tree stays");
        }

        [Test]
        public void InvalidBuild_ChangesNothing()
        {
            var session = Session(12f);
            var events = 0;
            session.TreesCleared += _ => events++;
            session.ServiceBuildingBuilt += _ => events++;

            var result = Build(session, ServiceBuildingCatalogue.RescueStationId);

            Assert.IsFalse(result.Built);
            Assert.AreEqual(ServicePlacementIssue.TooSteep, result.Placement.Issue);
            Assert.AreEqual(0, session.ServiceBuildings.Count);
            Assert.AreEqual(0, events);
            Assert.IsEmpty(session.RemovedTrees);
        }

        [Test]
        public void CheckAlone_RemovesNoTree()
        {
            var session = Session();
            var check = session.CheckServiceBuilding(ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.RescueStationId), Centre, 0f);
            Assert.IsTrue(check.IsValid);
            Assert.AreEqual(2, check.Trees.Length);
            Assert.IsEmpty(session.RemovedTrees);
            Assert.AreEqual(0, session.ServiceBuildings.Count);
        }

        [Test]
        public void SecondBuildOnTheSameSpot_IsRefused_WithSpaceTaken()
        {
            var session = Session();
            Assert.IsTrue(Build(session, ServiceBuildingCatalogue.RescueStationId).Built);
            var second = Build(session, ServiceBuildingCatalogue.RescueStationId);
            Assert.IsFalse(second.Built);
            Assert.AreEqual(ServicePlacementIssue.SpaceTaken, second.Placement.Issue);
            Assert.AreEqual(1, session.ServiceBuildings.Count);
            Assert.AreEqual(2, session.ServiceBuildings.Vehicles.Count());
        }

        [Test]
        public void MedicalCentre_OutsideTheSessionsValley_IsRefused()
        {
            var session = Session();
            session.Regions = new ServiceBuildingPlacementTests.Regions((x, z) => z < 250f ? MapRegion.Valley : MapRegion.Mountain);
            Assert.AreEqual(ServicePlacementIssue.OutsideValley, Build(session, ServiceBuildingCatalogue.MedicalCentreId).Placement.Issue);
            Assert.IsTrue(Build(session, ServiceBuildingCatalogue.MedicalCentreId, new float2(300f, 200f)).Built);
            Assert.IsTrue(Build(session, ServiceBuildingCatalogue.RescueStationId).Built, "the rescue station may stand on the mountain");
        }
    }
}
