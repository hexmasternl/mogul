using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Services;
using Mogul.Simulation.Terrain.Editing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services
{
    /// <summary>One overlap set for every building check (assets-ski-school task 1.2, design §4).</summary>
    public sealed class BuildingFootprintsTests
    {
        private static readonly float2 At = new float2(300f, 300f);

        [Test]
        public void AnApartment_OnABuiltSkiGarden_IsSpaceTaken()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            var design = ApartmentCatalogue.All.First();
            Assert.AreEqual(PlacementIssue.None, session.CheckApartment(design, At, 0f).Issue, "free ground first");

            session.SkiGardens.Add(At + new float2(0f, 10f), 0f);
            Assert.AreEqual(PlacementIssue.SpaceTaken, session.CheckApartment(design, At, 0f).Issue);
        }

        [Test]
        public void AnApartment_OnABuiltSkiSchool_IsSpaceTaken()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            session.SkiSchools.Add(At + new float2(3f, 0f), 30f, 1200f);
            Assert.AreEqual(PlacementIssue.SpaceTaken, session.CheckApartment(ApartmentCatalogue.All.First(), At, 0f).Issue);
        }

        [Test]
        public void AServiceBuilding_OnABuiltSkiGarden_IsSpaceTaken()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            session.SkiGardens.Add(At, 0f);
            Assert.AreEqual(ServicePlacementIssue.SpaceTaken,
                session.CheckServiceBuilding(ServiceBuildingCatalogue.Get(ServiceBuildingKind.RescueStation), At, 0f).Issue);
        }

        [Test]
        public void AFlatten_OverABuiltSkiSchool_HasABuildingInTheWay()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            session.InPlayArea = _ => true;
            var plan = session.PlanFlatten(At, 24f);
            CollectionAssert.DoesNotContain(session.CheckFlatten(plan), FlattenIssue.BuildingInTheWay);
            session.SkiSchools.Add(At, 0f, 1200f);
            CollectionAssert.Contains(session.CheckFlatten(plan), FlattenIssue.BuildingInTheWay);
        }

        [Test]
        public void TheSet_HoldsApartmentsServiceBuildingsGardensAndSchools_AndBuiltFootprintsIsTheSame()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            Assert.IsTrue(new BuildApartmentCommand(ApartmentCatalogue.All.First().Id, new float2(100f, 100f), 0f).Execute(session).Built);
            Assert.IsTrue(new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MedicalCentreId, new float2(200f, 100f), 0f).Execute(session).Built);
            var garden = session.SkiGardens.Add(new float2(400f, 400f), 0f);
            var school = session.SkiSchools.Add(new float2(450f, 450f), 0f, 1200f);

            var all = session.BuildingFootprints();
            Assert.AreEqual(4, all.Count);
            Assert.AreEqual(garden.Footprint.Centre, all[2].Centre);
            Assert.AreEqual(school.Footprint.Centre, all[3].Centre);
            Assert.AreEqual(all.Count, session.BuiltFootprints.Count);
        }
    }
}
