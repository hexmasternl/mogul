using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Services;
using Mogul.Simulation.Terrain.Editing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services
{
    /// <summary>Service buildings and apartments keep clear of each other, and flattening keeps clear of both (task 2.3).</summary>
    public sealed class ServiceBuildingOverlapTests
    {
        private static readonly float2 GarageAt = new float2(200f, 200f);
        private static readonly string SmallId = ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular);

        [Test]
        public void ApartmentOnABuiltMaintenanceGarage_IsSpaceTaken()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            Assert.IsTrue(new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MaintenanceGarageId, GarageAt, 0f).Execute(session).Built);

            var small = ApartmentCatalogue.Get(SmallId);
            Assert.AreEqual(PlacementIssue.SpaceTaken, session.CheckApartment(small, GarageAt, 0f).Issue);
            Assert.AreEqual(PlacementIssue.SpaceTaken, session.CheckApartment(small, GarageAt + new float2(0f, 10f), 45f).Issue, "on its forecourt");
            var build = new BuildApartmentCommand(SmallId, GarageAt, 0f).Execute(session);
            Assert.IsFalse(build.Built);
            Assert.AreEqual(0, session.Apartments.Count);

            var beside = GarageAt + new float2(8f + 0.5f + small.FootprintM.x * 0.5f, 0f);
            Assert.AreEqual(PlacementIssue.None, session.CheckApartment(small, beside, 0f).Issue, "half a metre beside it is fine");
        }

        [Test]
        public void ServiceBuildingOnABuiltApartment_IsSpaceTaken()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            Assert.IsTrue(new BuildApartmentCommand(SmallId, GarageAt, 0f).Execute(session).Built);
            var r = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MaintenanceGarageId, GarageAt, 0f).Execute(session);
            Assert.AreEqual(ServicePlacementIssue.SpaceTaken, r.Placement.Issue);
            Assert.AreEqual(0, session.ServiceBuildings.Count);
        }

        [Test]
        public void WithoutServiceBuildings_TheApartmentCheckIsUnchanged()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            Assert.IsTrue(new BuildApartmentCommand(SmallId, GarageAt, 0f).Execute(session).Built);
            var small = ApartmentCatalogue.Get(SmallId);
            foreach (var at in new[] { GarageAt, GarageAt + new float2(9.2f, 0f), GarageAt + new float2(8.9f, 3f), new float2(300f, 300f) })
            {
                var viaSession = session.CheckApartment(small, at, 10f);
                var direct = ApartmentPlacement.Evaluate(session.Field, small, at, 10f, session.Apartments.Footprints, session.Trees,
                    new System.Collections.Generic.HashSet<int>(session.RemovedTrees));
                Assert.AreEqual(direct.Issue, viaSession.Issue, at.ToString());
                Assert.AreEqual(direct.FloorAltitude, viaSession.FloorAltitude);
                CollectionAssert.AreEqual(direct.Trees, viaSession.Trees);
            }
        }

        [Test]
        public void FlatteningUnderAServiceBuilding_IsRefused()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            session.InPlayArea = _ => true;
            var at = new float2(400f, 400f);
            Assert.IsEmpty(session.CheckFlatten(session.PlanFlatten(at, 16f)), "the spot can be flattened before the building stands");

            Assert.IsTrue(new BuildServiceBuildingCommand(ServiceBuildingCatalogue.RescueStationId, at, 0f).Execute(session).Built);
            var plan = session.PlanFlatten(at, 16f);
            CollectionAssert.Contains(session.CheckFlatten(plan), FlattenIssue.BuildingInTheWay);
            Assert.IsFalse(session.Flatten(plan).Applied);
            CollectionAssert.Contains(session.CheckFlatten(session.PlanFlatten(at + new float2(14f, 0f), 8f)), FlattenIssue.BuildingInTheWay,
                "the band reaching under its edge counts too");
        }
    }
}
