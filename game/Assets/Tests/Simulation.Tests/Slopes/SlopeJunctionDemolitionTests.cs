using Mogul.Simulation.Demolition;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Slopes
{
    /// <summary>slope-junctions "Demolishing merged slopes" (game-play-slope-merging task 3.4).</summary>
    public sealed class SlopeJunctionDemolitionTests
    {
        /// <summary>Host slope down x = 600 (blue above z 750, red below) with a blue slope merged 200 m along from (500, 1000).</summary>
        private static GameSession HostWithMerged(out Slope host, out Slope merged)
        {
            var field = SlopeJunctionColourTests.TwoPitches(750f, 16f, 24f);
            var session = GameSession.FromMap(field, new MapCover());
            session.Calendar.Set(At(12, 1, 10));
            var network = session.SlopeNetwork;
            var top = network.AddZone(SlopeJunctionTests.HostTop, 60f);
            var bottom = network.AddZone(SlopeJunctionTests.HostBottom, 60f);
            host = new Slope(network.NextSlopeId, top.Id, bottom.Id, new[] { top.Centre, bottom.Centre }, 30f, field);
            network.AddSlope(host);
            merged = SlopeJunctionTests.Merge(network, field, host, new float2(500f, 1000f), 200f);
            return session;
        }

        [Test]
        public void HostDemolished_LeavesTheJunctionAsAnOrdinaryEndZone_AndTheMergedSlopeBlueAgain()
        {
            var session = HostWithMerged(out var host, out var merged);
            var junctionId = merged.EndZoneId;
            Assert.That(merged.Colour, Is.EqualTo(PisteColour.Red), "raised while merged");

            Assert.That(session.Demolish(new StructureRef(StructureKind.Slope, host.Id)), Is.EqualTo(DemolitionOutcome.Removed));

            var zone = session.SlopeNetwork.FindZone(junctionId);
            Assert.That(zone, Is.Not.Null, "the merged slope still ends in its zone");
            Assert.That(zone.IsJunction, Is.False);
            Assert.That(zone.HostSlopeId, Is.EqualTo(0));
            Assert.That(session.SlopeNetwork.WayOnFrom(junctionId, out _, out _), Is.False, "a dead end: no way on");
            Assert.That(zone.EntranceLifts.Count, Is.EqualTo(0), "and no lift queue");
            Assert.That(merged.Colour, Is.EqualTo(PisteColour.Blue), "its own steepness colour again");
            Assert.That(session.SlopeNetwork.FindSlope(merged.Id), Is.SameAs(merged));
        }

        [Test]
        public void TopDemolished_RemovesTheUnusedJunctionZone_AndLeavesTheHostUnchanged()
        {
            var session = HostWithMerged(out var host, out var merged);
            var junctionId = merged.EndZoneId;
            var hostColour = host.Colour;
            var zones = session.SlopeNetwork.Zones.Count;

            Assert.That(session.Demolish(new StructureRef(StructureKind.Slope, merged.Id)), Is.EqualTo(DemolitionOutcome.Removed));

            Assert.That(session.SlopeNetwork.FindZone(junctionId), Is.Null, "the junction zone goes with its last slope");
            Assert.That(session.SlopeNetwork.Zones.Count, Is.EqualTo(zones - 2), "the merged slope's start and junction zones");
            Assert.That(session.SlopeNetwork.FindSlope(host.Id), Is.SameAs(host));
            Assert.That(host.Colour, Is.EqualTo(hostColour));
            Assert.That(session.SlopeNetwork.SlopesMergedInto(host.Id), Is.Empty);
        }

        [Test]
        public void HostConfirmation_ListsTheMergedSlopesThatBecomeDeadEnds()
        {
            var session = HostWithMerged(out var host, out var merged);

            var hostQuote = session.QuoteDemolition(new StructureRef(StructureKind.Slope, host.Id));
            var mergedQuote = session.QuoteDemolition(new StructureRef(StructureKind.Slope, merged.Id));

            Assert.That(hostQuote.Warnings, Has.Exactly(1).EndsWith(" will become a dead end"), "the merged slope is listed");
            Assert.That(hostQuote.Warnings, Has.Some.EqualTo(DemolitionImpact.DeadEndText(session.QuoteDemolition(new StructureRef(StructureKind.Slope, merged.Id)).Name)).Or.Some.EqualTo(DemolitionImpact.DeadEndText("Slope " + merged.Id)));
            Assert.That(mergedQuote.Warnings, Has.None.Contains("dead end"), "demolishing the merged slope strands nothing");
        }
    }
}
