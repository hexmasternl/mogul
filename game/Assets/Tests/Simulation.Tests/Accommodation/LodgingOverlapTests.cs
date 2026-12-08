using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Retail;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>
    /// Overlap between lodging and every other built building, in both directions (game-play-chalets-guesthouses-hostels
    /// task 2.2): all checks share <c>GameSession.BuildingFootprints()</c>.
    /// </summary>
    public sealed class LodgingOverlapTests
    {
        private static readonly float2 Centre = new float2(60f, 60f);
        private static readonly string ApartmentId = ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular);

        [Test]
        public void ApartmentPreview_OnAChalet_IsSpaceTaken()
        {
            var session = BuildLodgingCommandTests.Session();
            Assert.IsTrue(new BuildLodgingCommand("chalet.small", Centre, 0f).Execute(session).Built);
            var r = session.CheckApartment(ApartmentCatalogue.Get(ApartmentId), Centre + new float2(3f, 0f), 0f);
            Assert.AreEqual(PlacementIssue.SpaceTaken, r.Issue);
        }

        [Test]
        public void ChaletPreview_OnAnApartment_IsSpaceTaken()
        {
            var session = BuildLodgingCommandTests.Session();
            Assert.IsTrue(new BuildApartmentCommand(ApartmentId, Centre, 0f).Execute(session).Built);
            var r = session.CheckLodging(LodgingCatalogue.Get("chalet.small"), Centre + new float2(3f, 0f), 0f);
            Assert.AreEqual(PlacementIssue.SpaceTaken, r.Issue);
        }

        [Test]
        public void LodgingOnLodging_IsSpaceTaken_BesideItIsValid()
        {
            var session = BuildLodgingCommandTests.Session();
            Assert.IsTrue(new BuildLodgingCommand("guesthouse.small", Centre, 0f).Execute(session).Built);
            var hostel = LodgingCatalogue.Get("hostel.small");
            Assert.AreEqual(PlacementIssue.SpaceTaken, session.CheckLodging(hostel, Centre, 90f).Issue);
            // Guesthouse 12 m wide, hostel 14 m: touching edges side by side do not overlap.
            Assert.AreEqual(PlacementIssue.None, session.CheckLodging(hostel, Centre + new float2(13f, 0f), 0f).Issue);
        }

        [Test]
        public void ServiceAndRetailBuildings_SeeLodging_AndLodgingSeesThem()
        {
            var session = BuildLodgingCommandTests.Session();
            Assert.IsTrue(new BuildLodgingCommand("chalet.small", Centre, 0f).Execute(session).Built);
            var shop = RetailCatalogue.Get(RetailCatalogue.SlopeSideShopId);
            Assert.AreEqual(ServicePlacementIssue.SpaceTaken, session.CheckRetail(shop, Centre, 0f).Issue);

            var other = BuildLodgingCommandTests.Session();
            var at = Centre + new float2(30f, 30f);
            Assert.IsTrue(new BuildRetailCommand(RetailCatalogue.SlopeSideShopId, at, 0f).Execute(other).Built);
            Assert.AreEqual(PlacementIssue.SpaceTaken, other.CheckLodging(LodgingCatalogue.Get("chalet.small"), at, 0f).Issue);
        }
    }
}
