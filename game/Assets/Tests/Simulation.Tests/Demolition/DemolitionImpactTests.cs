using System.Collections.Generic;
using Mogul.Simulation.Demolition;
using Mogul.Simulation.Structures;
using NUnit.Framework;

namespace Mogul.Tests.Demolition
{
    /// <summary>The network warnings before demolishing (game-play-demolish-move-structures task 4.1).</summary>
    public sealed class DemolitionImpactTests
    {
        // Zones: 1 T-bar top, 2 valley (T-bar and chairlift queue), 3 mid station, 4 chairlift top.
        private static List<ImpactLift> Lifts() => new List<ImpactLift>
        {
            new ImpactLift(1, "T-bar", new[] { 1 }, new[] { 2 }),
            new ImpactLift(2, "Chairlift", new[] { 4 }, new[] { 2 }),
        };

        [Test]
        public void StrandedSlope_IsListed_WhenItsOnlyWayInGoes()
        {
            var slopes = new List<ImpactSlope> { new ImpactSlope(1, "Waldweg", 1, 2), new ImpactSlope(2, "Panorama", 4, 2) };

            var warnings = DemolitionImpact.Warnings(Lifts(), slopes, 1, -1);

            CollectionAssert.Contains(warnings, "Waldweg can no longer be reached");
            CollectionAssert.DoesNotContain(warnings, "Panorama can no longer be reached");
        }

        [Test]
        public void LiftWithoutAWayDown_IsListed_WhenItsOnlySlopeGoes()
        {
            var slopes = new List<ImpactSlope> { new ImpactSlope(1, "Waldweg", 1, 2), new ImpactSlope(2, "Panorama", 4, 2) };

            var warnings = DemolitionImpact.Warnings(Lifts(), slopes, -1, 2);

            CollectionAssert.Contains(warnings, "Chairlift has no way down");
            Assert.AreEqual(1, warnings.Count, "the T-bar keeps its loop: no other warning");
        }

        [Test]
        public void LastLoop_WarnsThatVisitorsWillNoLongerSki()
        {
            var lifts = new List<ImpactLift> { new ImpactLift(1, "T-bar", new[] { 1 }, new[] { 2 }) };
            var slopes = new List<ImpactSlope> { new ImpactSlope(1, "Waldweg", 1, 2) };

            var warnings = DemolitionImpact.Warnings(lifts, slopes, 1, -1);

            CollectionAssert.Contains(warnings, DemolitionImpact.LastLoopWarning);
        }

        [Test]
        public void NothingDisconnected_GivesNoWarnings()
        {
            var lifts = new List<ImpactLift>(Lifts()) { new ImpactLift(3, "Second T-bar", new[] { 1 }, new[] { 2 }) };
            var slopes = new List<ImpactSlope> { new ImpactSlope(1, "Waldweg", 1, 2), new ImpactSlope(2, "Panorama", 4, 2) };

            CollectionAssert.IsEmpty(DemolitionImpact.Warnings(lifts, slopes, 3, -1));
        }

        [Test]
        public void APreExistingDeadEnd_IsNotBlamedOnTheDemolition()
        {
            // Lift 3 already has no slope at its top (zone 5), and slope "Lost" starts in an unreached zone 6.
            var lifts = new List<ImpactLift>(Lifts()) { new ImpactLift(3, "Dead end", new[] { 5 }, new[] { 2 }) };
            var slopes = new List<ImpactSlope> { new ImpactSlope(1, "Waldweg", 1, 2), new ImpactSlope(2, "Panorama", 4, 2), new ImpactSlope(3, "Lost", 6, 2) };

            var warnings = DemolitionImpact.Warnings(lifts, slopes, 1, -1);

            CollectionAssert.DoesNotContain(warnings, "Dead end has no way down");
            CollectionAssert.DoesNotContain(warnings, "Lost can no longer be reached");
        }

        [Test]
        public void AHotel_HasNoNetworkWarnings()
        {
            var session = DemolitionTestWorld.Hill();
            var lift = DemolitionTestWorld.BuildTBar(session);
            DemolitionTestWorld.BuildSlopeBeside(session, lift.Id);
            var hotel = DemolitionTestWorld.AddHotel(session);

            CollectionAssert.IsEmpty(session.QuoteDemolition(new StructureRef(StructureKind.Hotel, hotel.Id)).Warnings);
        }

        [Test]
        public void TheOnlyTBar_WithItsSlope_WarnsAboutTheLastLoop_InAGame()
        {
            var session = DemolitionTestWorld.Hill();
            var lift = DemolitionTestWorld.BuildTBar(session);
            DemolitionTestWorld.BuildSlopeBeside(session, lift.Id);

            var warnings = session.QuoteDemolition(new StructureRef(StructureKind.Lift, lift.Id)).Warnings;

            CollectionAssert.Contains(warnings, DemolitionImpact.LastLoopWarning);
        }
    }
}
