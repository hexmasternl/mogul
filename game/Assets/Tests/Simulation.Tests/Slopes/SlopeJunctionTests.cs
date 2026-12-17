using System.Linq;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>Junction zones on a host slope and the network queries through them (game-play-slope-merging task 1.1).</summary>
    public sealed class SlopeJunctionTests
    {
        internal static readonly float2 HostTop = new float2(600f, 1000f);
        internal static readonly float2 HostBottom = new float2(600f, 400f);

        /// <summary>A network with host slope 1 from <see cref="HostTop"/> to <see cref="HostBottom"/>, 30 m wide.</summary>
        internal static SlopeNetwork Host(HeightField field, out Slope host)
        {
            var network = new SlopeNetwork();
            var top = network.AddZone(HostTop, 60f);
            var bottom = network.AddZone(HostBottom, 60f);
            host = new Slope(network.NextSlopeId, top.Id, bottom.Id, new[] { top.Centre, bottom.Centre }, 30f, field);
            network.AddSlope(host);
            return network;
        }

        /// <summary>Merges a straight slope from <paramref name="from"/> into <paramref name="host"/> at <paramref name="runDistance"/>.</summary>
        internal static Slope Merge(SlopeNetwork network, HeightField field, Slope host, float2 from, float runDistance, float width = 30f)
        {
            var start = network.ZoneAt(from) ?? network.AddZone(from, 60f);
            var junction = network.AddJunctionZone(host, runDistance);
            var slope = new Slope(network.NextSlopeId, start.Id, junction.Id, new[] { start.Centre, junction.Centre }, width, field);
            network.AddSlope(slope);
            return slope;
        }

        [Test]
        public void EndZoneOnAnotherSlope_IsAJunctionZoneOnItsPath()
        {
            var field = FlattenCheckTests.Slope(15f);
            var network = Host(field, out var host);
            var merged = Merge(network, field, host, new float2(300f, 1000f), 250f);

            var zone = network.FindZone(merged.EndZoneId);
            Assert.That(zone.IsJunction, Is.True);
            Assert.That(zone.HostSlopeId, Is.EqualTo(host.Id));
            Assert.That(zone.HostDistance, Is.EqualTo(250f).Within(0.01f));
            Assert.That(zone.Diameter, Is.EqualTo(40f), "A 30 m host gives a 40 m junction zone.");
            // The host's official start is 30 m below its top centre, so 250 m along its run is 280 m from the top.
            Assert.That(math.distance(zone.Centre, new float2(600f, 720f)), Is.LessThan(0.5f));
            Assert.That(math.distance(network.HostPointOf(zone), zone.Centre), Is.LessThan(0.01f));
            Assert.That(network.FindZone(host.StartZoneId).IsJunction, Is.False);
        }

        [Test]
        public void WayOnFromAJunction_IsTheHostEnteredAtItsDistance()
        {
            var field = FlattenCheckTests.Slope(15f);
            var network = Host(field, out var host);
            var merged = Merge(network, field, host, new float2(300f, 1000f), 250f);

            Assert.That(network.WayOnFrom(merged.EndZoneId, out var way, out var distance), Is.True);
            Assert.That(way, Is.SameAs(host));
            Assert.That(distance, Is.EqualTo(250f).Within(0.01f));
            Assert.That(network.WayOnAfter(merged, out way, out distance), Is.True);
            Assert.That(way, Is.SameAs(host));
            Assert.That(network.WayOnFrom(host.EndZoneId, out _, out _), Is.False, "An ordinary zone has no way on through a junction.");
            Assert.That(network.WayOnAfter(host, out _, out _), Is.False);
        }

        [Test]
        public void QueryFromAJunction_ListsMergedSlopesAndJunctionZones()
        {
            var field = FlattenCheckTests.Slope(15f);
            var network = Host(field, out var host);
            var low = Merge(network, field, host, new float2(900f, 1000f), 400f);
            var high = Merge(network, field, host, new float2(300f, 1000f), 250f);

            Assert.That(network.SlopesMergedInto(host.Id).Select(s => s.Id), Is.EqualTo(new[] { low.Id, high.Id }));
            Assert.That(network.JunctionZonesOn(host.Id).Select(z => z.HostDistance), Is.EqualTo(new[] { 250f, 400f }).Within(0.01f));
            Assert.That(network.SlopesMergedInto(low.Id), Is.Empty);
            Assert.That(network.SlopesInto(network.FindZone(high.EndZoneId).Id).Single(), Is.SameAs(high));
        }
    }
}
