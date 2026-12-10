using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Tests.Services;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services.Amenities
{
    /// <summary>Amenity catalogue, placement, prices, running costs and building (game-play-guest-amenities tasks 1.1–1.3, 2.1).</summary>
    public sealed class AmenityBuildTests
    {
        private static readonly float2 At = new float2(150f, 150f);

        private static GameSession Flat() => BuildServiceBuildingCommandTests.Session();

        private static BuildAmenityResult Build(GameSession session, string id, float2? at = null, float yaw = 0f) =>
            new BuildAmenityCommand(id, at ?? At, yaw).Execute(session);

        // 1.1 catalogue

        [Test]
        public void Catalogue_HasThreeDesigns_InOrder_WithStableIdsFootprintsAndCapacities()
        {
            CollectionAssert.AreEqual(new[] { "amenity.pass-office", "amenity.lockers", "amenity.toilets" }, AmenityCatalogue.All.Select(d => d.Id));
            CollectionAssert.AreEqual(new[] { "Lift pass office", "Locker room", "Toilet block" }, AmenityCatalogue.All.Select(d => d.Name));
            CollectionAssert.AreEqual(new[] { AmenityKind.PassOffice, AmenityKind.Lockers, AmenityKind.Toilets }, AmenityCatalogue.All.Select(d => d.Kind));
            Assert.AreEqual(new float2(10f, 8f), AmenityCatalogue.Get(AmenityCatalogue.PassOfficeId).FootprintM);
            Assert.AreEqual(new float2(8f, 6f), AmenityCatalogue.Get(AmenityCatalogue.LockersId).FootprintM);
            Assert.AreEqual(new float2(6f, 4f), AmenityCatalogue.Get(AmenityCatalogue.ToiletsId).FootprintM);
            Assert.AreEqual(120, AmenityCatalogue.Get(AmenityCatalogue.PassOfficeId).Capacity);
            Assert.AreEqual(80, AmenityCatalogue.Get(AmenityCatalogue.LockersId).Capacity);
            Assert.AreEqual(6, AmenityCatalogue.Get(AmenityCatalogue.ToiletsId).Capacity);
            Assert.IsTrue(AmenityCatalogue.All.All(d => !d.ValleyOnly), "all map-wide");
            for (var k = 0; k < 3; k++)
            {
                Assert.AreEqual((AmenityKind)k, AmenityCatalogue.Of((AmenityKind)k).Kind);
            }
        }

        // 1.2 placement

        [Test]
        public void Valid_OnFiveDegreeMountainGround()
        {
            var session = BuildServiceBuildingCommandTests.Session(5f);
            session.Regions = ServiceBuildingPlacementTests.AllMountain;
            foreach (var d in AmenityCatalogue.All)
            {
                Assert.IsTrue(session.CheckAmenity(d, At, 0f).IsValid, d.Id);
            }
        }

        [Test]
        public void TooSteep_AtTwelveDegrees()
        {
            var session = BuildServiceBuildingCommandTests.Session(12f);
            Assert.AreEqual(ServicePlacementIssue.TooSteep, session.CheckAmenity(AmenityCatalogue.Get(AmenityCatalogue.PassOfficeId), At, 0f).Issue);
        }

        [Test]
        public void SpaceTaken_BothWays_AndRepeatChecksAgree()
        {
            var session = Flat();
            Assert.IsTrue(Build(session, AmenityCatalogue.PassOfficeId).Built);
            var toilets = AmenityCatalogue.Get(AmenityCatalogue.ToiletsId);
            var first = session.CheckAmenity(toilets, At + new float2(2f, 0f), 0f);
            Assert.AreEqual(ServicePlacementIssue.SpaceTaken, first.Issue);
            Assert.AreEqual(first.Issue, session.CheckAmenity(toilets, At + new float2(2f, 0f), 0f).Issue);

            var block = Build(session, AmenityCatalogue.ToiletsId, At + new float2(0f, 60f)).Amenity;
            Assert.IsNotNull(block);
            var apartment = ApartmentCatalogue.Get(ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular));
            Assert.IsFalse(session.CheckApartment(apartment, block.Centre, 0f).IsValid, "an apartment over a toilet block is space taken");
        }

        [Test]
        public void FloorHeight_IsTheHighestPointUnderTheFootprint()
        {
            var session = BuildServiceBuildingCommandTests.Session(3f);
            var block = Build(session, AmenityCatalogue.ToiletsId).Amenity;
            Assert.IsNotNull(block);
            Assert.AreEqual(1200f + (At.y + 2f) * math.tan(math.radians(3f)), block.FloorAltitude, 0.05f);
        }

        // 1.3 prices and running costs

        [Test]
        public void ProvisionalPrices()
        {
            var prices = DefaultPrices.List;
            foreach (var d in AmenityCatalogue.All)
            {
                Assert.IsTrue(prices.TryGetBuilding(d.Id, out _), d.Id);
            }

            Assert.AreEqual(80_000, prices.Building(AmenityCatalogue.PassOfficeId).BuildTaler);
            Assert.AreEqual(8, prices.Building(AmenityCatalogue.PassOfficeId).RunningPerHourTaler);
            Assert.AreEqual(60_000, prices.Building(AmenityCatalogue.LockersId).BuildTaler);
            Assert.AreEqual(4, prices.Building(AmenityCatalogue.LockersId).RunningPerHourTaler);
            Assert.AreEqual(40_000, prices.Building(AmenityCatalogue.ToiletsId).BuildTaler);
            Assert.AreEqual(5, prices.Building(AmenityCatalogue.ToiletsId).RunningPerHourTaler);
        }

        [Test]
        public void ToiletBlock_StandingOneHour_BooksTl5()
        {
            var session = Flat();
            Assert.AreEqual(0.0, session.RunningCostPerHourTaler(), 1e-9);
            var block = Build(session, AmenityCatalogue.ToiletsId).Amenity;
            Assert.AreEqual(5.0, session.RunningCostPerHourTaler(), 1e-9);
            Assert.AreEqual(5.0, session.RunningCostPerHourTaler(new StructureRef(StructureKind.Amenity, block.Id)), 1e-9);

            session.Step();
            while (session.Calendar.GameSeconds % 3600 != 0)
            {
                session.Step();
            }

            var start = session.BalanceTaler;
            var hourStart = session.Calendar.GameSeconds;
            while (session.Calendar.GameSeconds - hourStart < 3600)
            {
                session.Step();
            }

            Assert.AreEqual(start - 5, session.BalanceTaler);
        }

        // 2.1 registry and build command

        [Test]
        public void BuildingAPassOffice_WithTl100000_LeavesTl20000()
        {
            var session = Flat();
            session.BalanceTaler = 100_000;
            var r = Build(session, AmenityCatalogue.PassOfficeId, At + new float2(0f, 60f));
            Assert.IsTrue(r.Built);
            Assert.AreEqual(20_000, session.BalanceTaler);
            Assert.AreEqual(1, session.Amenities.Count);
            Assert.AreEqual(1, session.Amenities.CountOf(AmenityKind.PassOffice));
            Assert.IsNotNull(session.BuildDates.Of(new StructureRef(StructureKind.Amenity, r.Amenity.Id)));
        }

        [Test]
        public void InvalidSpot_OrTooLittleMoney_ChangesNothing()
        {
            var steep = BuildServiceBuildingCommandTests.Session(12f);
            var before = steep.BalanceTaler;
            Assert.IsFalse(Build(steep, AmenityCatalogue.PassOfficeId).Built);
            Assert.AreEqual(before, steep.BalanceTaler);
            Assert.AreEqual(0, steep.Amenities.Count);

            var poor = Flat();
            poor.BalanceTaler = 10_000;
            Assert.IsFalse(Build(poor, AmenityCatalogue.PassOfficeId, At + new float2(0f, 60f)).Built);
            Assert.AreEqual(10_000, poor.BalanceTaler);
            Assert.AreEqual(0, poor.Amenities.Count);
        }

        [Test]
        public void BuildingClearsTheTreesUnderIt()
        {
            var session = Flat();
            var r = Build(session, AmenityCatalogue.PassOfficeId, new float2(300f, 300f));
            Assert.IsTrue(r.Built);
            Assert.Greater(r.Placement.Trees?.Length ?? 0, 0, "the fixture puts trees at (300, 300)");
            Assert.Greater(r.Quote.TotalTaler, 80_000L, "the trees are priced");
        }
    }
}
