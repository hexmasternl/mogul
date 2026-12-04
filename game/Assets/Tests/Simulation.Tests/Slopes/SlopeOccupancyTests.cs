using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Terrain;
using Mogul.UI.Build.Apartment;
using Mogul.UI.Build.TowLift;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>Built slopes block other buildings (game-play-slope-creator task 2.3).</summary>
    public sealed class SlopeOccupancyTests
    {
        private static void AddSlope(GameSession session, float2 from, float2 to, float width = 30f)
        {
            var network = session.SlopeNetwork;
            var a = network.AddZone(from, 60f);
            var b = network.AddZone(to, 60f);
            network.AddSlope(new Slope(network.NextSlopeId, a.Id, b.Id, new[] { from, to }, width, session.Field));
        }

        [Test]
        public void ApartmentOnASlopeIsRefusedWithTheSlopeReason()
        {
            var session = GameSession.FromMap(Mogul.Tests.Accommodation.ApartmentPlacementTests.Field((x, z) => 1500f, 201, 2f), new MapCover());
            var design = ApartmentCatalogue.Get(ApartmentCatalogue.IdOf(ApartmentSize.Medium, ApartmentVariant.Regular));
            Assert.That(session.CheckApartment(design, new float2(60f, 120f), 0f).IsValid, Is.True, "Valid before the slope is built.");

            AddSlope(session, new float2(60f, 220f), new float2(60f, 20f));
            var check = session.CheckApartment(design, new float2(60f, 120f), 0f);
            Assert.That(check.Issue, Is.EqualTo(PlacementIssue.OnSlope));
            Assert.That(ApartmentIssueText.Format(check.Issue), Is.EqualTo("This spot is on a slope."));
            Assert.That(session.CheckApartment(design, new float2(170f, 120f), 0f).IsValid, Is.True, "Beside the slope is fine.");
        }

        [Test]
        public void LiftStationOnASlopeIsRefused()
        {
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            AddSlope(session, new float2(400f, 300f), new float2(800f, 300f));
            var plan = session.PlanTowLine(TowLiftCatalogue.TBar, SlopeLiftConnectionTests.TBarBase, SlopeLiftConnectionTests.TBarTop);
            Assert.That(plan.Issues.Select(i => i.Kind), Has.Member(TowLineIssueKind.Slope));
            Assert.That(TowLineIssueText.Format(plan.Issues.First(i => i.Kind == TowLineIssueKind.Slope), TowLiftCatalogue.TBar), Is.EqualTo("A station is on a slope."));
        }

        [Test]
        public void TowTrackMayCrossUnderNothingButStationsCount()
        {
            // A slope across the middle of the line does not stop the stations (only stations are blocked).
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            AddSlope(session, new float2(400f, 500f), new float2(800f, 500f));
            var plan = session.PlanTowLine(TowLiftCatalogue.TBar, SlopeLiftConnectionTests.TBarBase, SlopeLiftConnectionTests.TBarTop);
            Assert.That(plan.Issues.Select(i => i.Kind), Has.No.Member(TowLineIssueKind.Slope));
        }
    }
}
