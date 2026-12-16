using System.IO;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Maintenance;
using Mogul.Tests.Saving;
using Mogul.Tests.Services;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services.FoodAndDrink
{
    /// <summary>Building and saving venues (game-play-food-drink-catalogue-expansion task 3.1).</summary>
    public sealed class BuildVenueCommandTests
    {
        internal static readonly float2 At = new float2(200f, 200f);

        /// <summary>A flat valley session with every food and drink research invented.</summary>
        internal static GameSession Session()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            session.Regions = VenuePlacementTests.AllValley;
            foreach (var node in new[]
                     {
                         "research.hospitality.village-dining", "research.hospitality.regional-cuisine", "research.hospitality.fine-dining",
                         "research.hospitality.mountain-huts", "research.hospitality.mountain-restaurants", "research.hospitality.apres-ski",
                         "research.hospitality.apres-ski-dancing",
                     })
            {
                session.Research.Invent(node);
            }

            return session;
        }

        private static GameSession SaveAndLoad(GameSession session)
        {
            var snapshot = session.Capture();
            SaveTestWorld.AddPresentation(snapshot);
            var file = SaveFormat.Encode(SaveTestWorld.Header(session), snapshot, SaveFormat.Deflate);
            var (_, decoded) = SaveFormat.Decode(file);
            return GameSession.Restore(decoded, MaintenanceTestWorld.ValleyAndSlope(), new MapCover());
        }

        [Test]
        public void VillagePub_WithFiveHundredThousand_LeavesThreeHundredEightyThousand()
        {
            var session = Session();
            session.BalanceTaler = 500_000;
            var result = new BuildVenueCommand(VenueCatalogue.VillagePubId, At, 90f).Execute(session);
            Assert.IsTrue(result.Built, result.Placement.Issue + " " + result.Affordability.Kind);
            Assert.AreEqual(380_000, session.BalanceTaler);
            var pub = result.Venue;
            Assert.AreEqual(At, pub.Position.Value);
            Assert.AreEqual(90f, pub.YawDegrees);
            Assert.AreEqual(result.Placement.FloorAltitude, pub.FloorHeight);
            Assert.IsNotNull(session.BuildDates.Of(new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Venue, pub.Id)));
        }

        [Test]
        public void HundredThousand_RefusesANightclub_AndChangesNothing()
        {
            var session = Session();
            session.BalanceTaler = 100_000;
            var result = new BuildVenueCommand("venue.dancing.nightclub", At, 0f).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(100_000, session.BalanceTaler);
            Assert.AreEqual(0, session.Venues.Count);
        }

        [Test]
        public void LockedDesign_IsRefused()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            session.Regions = VenuePlacementTests.AllValley;
            session.BalanceTaler = 5_000_000;
            var result = new BuildVenueCommand("venue.restaurant.gourmet-edelweiss", At, 0f).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(Mogul.Simulation.Economy.AffordabilityKind.Locked, result.Affordability.Kind);
        }

        [Test]
        public void LegacyDesign_IsNeverBuilt()
        {
            var session = Session();
            session.Regions = VenuePlacementTests.AllMountain;
            session.BalanceTaler = 5_000_000;
            Assert.IsFalse(new BuildVenueCommand(VenueCatalogue.LegacyApresSkiDancingId, At, 0f).Execute(session).Built);
        }

        [Test]
        public void SecondVenueOnTheSameSpot_IsSpaceTaken()
        {
            var session = Session();
            session.BalanceTaler = 5_000_000;
            Assert.IsTrue(new BuildVenueCommand(VenueCatalogue.VillagePubId, At, 0f).Execute(session).Built);
            Assert.AreEqual(VenuePlacementIssue.SpaceTaken,
                session.CheckVenue(VenueCatalogue.Get(VenueCatalogue.PizzeriaId), At + new float2(5f, 0f), 0f).Issue);
        }

        [Test]
        public void SaveLoadAndSaveAgain_GivesIdenticalVenueData()
        {
            var session = MaintenanceTestWorld.Session();
            var pub = session.AddVenue(VenueCatalogue.VillagePubId, new float2(400f, 300f));
            var alm = session.AddVenue(VenueCatalogue.PartyAlmId, new float2(500f, 700f));
            var legacy = session.AddVenue(VenueCatalogue.LegacyApresSkiDancingId, new float2(600f, 700f));

            var once = SaveAndLoad(session);
            var twice = SaveAndLoad(once);

            foreach (var v in new[] { pub, alm, legacy })
            {
                var a = once.Venues.Find(v.Id);
                var b = twice.Venues.Find(v.Id);
                Assert.IsNotNull(a, v.DesignId);
                Assert.AreEqual(v.DesignId, b.DesignId);
                Assert.AreEqual(v.Position, a.Position);
                Assert.AreEqual(a.Position, b.Position);
                Assert.AreEqual(a.YawDegrees, b.YawDegrees);
                Assert.AreEqual(a.FloorHeight, b.FloorHeight);
            }

            Assert.IsTrue(twice.Venues.Find(legacy.Id).Design.IsLegacy);
        }

        [Test]
        public void TheVersion39Fixture_LoadsItsVenues_Unrotated()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v39.mgl")));
            Assert.AreEqual(39, header.FormatVersion);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.Greater(session.Venues.Count, 0);
            foreach (var v in session.Venues.All)
            {
                Assert.AreEqual(0f, v.YawDegrees, v.DesignId);
            }
        }
    }
}
