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
        internal static void AddSlope(GameSession session, float2 from, float2 to, float width = 30f, float zones = 60f)
        {
            var network = session.SlopeNetwork;
            var a = network.AddZone(from, zones);
            var b = network.AddZone(to, zones);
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
            Assert.That(TowLineIssueText.Format(plan.Issues.First(i => i.Kind == TowLineIssueKind.Slope), TowLiftCatalogue.TBar), Is.EqualTo("A slope is in the way."));
        }

        [Test]
        public void TowTrackAcrossTheMiddleOfASlopeIsInvalid()
        {
            // A 660 m slope (600 m run) across the T-bar's line; the track crosses it 200 m below the official start.
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            AddSlope(session, new float2(370f, 500f), new float2(1030f, 500f));
            var plan = session.PlanTowLine(TowLiftCatalogue.TBar, SlopeLiftConnectionTests.TBarBase, SlopeLiftConnectionTests.TBarTop);
            var issue = plan.Issues.FirstOrDefault(i => i.Kind == TowLineIssueKind.Slope);
            Assert.That(plan.Issues.Select(i => i.Kind), Has.Member(TowLineIssueKind.Slope));
            Assert.That(TowLineIssueText.Format(issue, TowLiftCatalogue.TBar), Is.EqualTo("A slope is in the way."));
            Assert.That(issue.Position.y, Is.InRange(460f, 540f), "The crossing is marked on the line.");
        }

        [Test]
        public void TopStationInAStartZoneWithTheTrackOverTheFirst50MetresIsValid()
        {
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            // The 80 m start zone around (600, 720) holds the top station; the slope leaves eastwards, away from the track.
            AddSlope(session, new float2(600f, 720f), new float2(1000f, 600f), 30f, 80f);
            var plan = session.PlanTowLine(TowLiftCatalogue.TBar, SlopeLiftConnectionTests.TBarBase, SlopeLiftConnectionTests.TBarTop);
            Assert.That(plan.Issues.Select(i => i.Kind), Has.No.Member(TowLineIssueKind.Slope));
        }

        [Test]
        public void TowTrackSixMetresBesideTheMiddleIsInvalid()
        {
            // A slope running beside the track: strip edge 6 m from the corridor's centre line.
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            AddSlope(session, new float2(621f, 900f), new float2(621f, 100f));
            var plan = session.PlanTowLine(TowLiftCatalogue.TBar, SlopeLiftConnectionTests.TBarBase, SlopeLiftConnectionTests.TBarTop);
            Assert.That(plan.Issues.Select(i => i.Kind), Has.Member(TowLineIssueKind.Slope));
        }

        [Test]
        public void ApartmentInAnEndZoneIsRefusedWithTheSlopeReason()
        {
            var session = GameSession.FromMap(Mogul.Tests.Accommodation.ApartmentPlacementTests.Field((x, z) => 1500f, 201, 2f), new MapCover());
            var design = ApartmentCatalogue.Get(ApartmentCatalogue.IdOf(ApartmentSize.Medium, ApartmentVariant.Regular));
            // Beside the strip (edge at x 75) but inside the 60 m end zone around (60, 100).
            var spot = new float2(88f, 100f);
            Assert.That(session.CheckApartment(design, spot, 0f).IsValid, Is.True, "Valid before the slope is built.");

            AddSlope(session, new float2(60f, 300f), new float2(60f, 100f));
            var check = session.CheckApartment(design, spot, 0f);
            Assert.That(check.Issue, Is.EqualTo(PlacementIssue.OnSlope));
            Assert.That(ApartmentIssueText.Format(check.Issue), Is.EqualTo("This spot is on a slope."));
        }

        [Test]
        public void LiftStationInAZoneIsAllowed()
        {
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            // A slope coming in diagonally whose 80 m end zone holds the T-bar's base station.
            AddSlope(session, new float2(900f, 1000f), new float2(620f, 290f), 30f, 80f);
            var plan = session.PlanTowLine(TowLiftCatalogue.TBar, SlopeLiftConnectionTests.TBarBase, SlopeLiftConnectionTests.TBarTop);
            Assert.That(plan.Issues.Select(i => i.Kind), Has.No.Member(TowLineIssueKind.Slope));
        }
    }
}
