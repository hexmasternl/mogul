using System.Linq;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>Where a slope's marker poles stand (game-play-slope-snow-markers task 2.1).</summary>
    public sealed class SlopeMarkersTests
    {
        private const float ZoneDiameter = 60f;

        private static (SlopeNetwork Network, HeightField Field) Network()
        {
            var field = FlattenCheckTests.Slope(15f);
            var session = GameSession.FromMap(field, new Mogul.Simulation.Terrain.Generation.MapCover());
            return (session.SlopeNetwork, field);
        }

        /// <summary>A straight slope south from (1500, 2500) whose run is <paramref name="run"/> m.</summary>
        private static Slope Straight(SlopeNetwork network, HeightField field, float run, SlopeZone start = null)
        {
            start ??= network.AddZone(new float2(1500f, 2500f), ZoneDiameter);
            var end = network.AddZone(start.Centre + new float2(0f, -(run + ZoneDiameter)), ZoneDiameter);
            var slope = new Slope(network.NextSlopeId, start.Id, end.Id, new[] { start.Centre, end.Centre }, 30f, field);
            network.AddSlope(slope);
            return slope;
        }

        [Test]
        public void LongRun_HasPairsAboutEvery50Metres_FromStartToEnd()
        {
            var (network, field) = Network();
            var slope = Straight(network, field, 600f);
            var sections = network.SectionsOf(slope);
            Assert.That(sections.Run, Is.EqualTo(600f).Within(1f));

            var markers = SlopeMarkers.Place(network, slope, field);
            var alongs = markers.Select(m => m.Along).Distinct().OrderBy(a => a).ToArray();
            Assert.That(markers.Count, Is.EqualTo(alongs.Length * 2), "poles stand in pairs");
            Assert.That(alongs.Length, Is.InRange(11, 14), "about one pair every 50 m over 600 m");
            for (var i = 1; i < alongs.Length; i++)
            {
                Assert.That(alongs[i] - alongs[i - 1], Is.InRange(40f, 60f), "about 50 m apart");
            }

            Assert.That(alongs[0] - sections.OfficialStart, Is.LessThan(30f), "the first pair stands near the official start");
            Assert.That(sections.OfficialEnd - alongs[alongs.Length - 1], Is.LessThan(30f), "the last pair stands near the official end");
            Assert.That(alongs.All(a => a >= sections.OfficialStart && a <= sections.OfficialEnd), "only along the run");
            foreach (var pair in markers.GroupBy(m => m.Along))
            {
                Assert.That(pair.Select(m => m.Side).OrderBy(s => s), Is.EqualTo(new[] { -1, 1 }), "one pole on each side");
            }
        }

        [Test]
        public void ShortRun_HasOnePair()
        {
            var (network, field) = Network();
            var slope = Straight(network, field, 30f);
            var markers = SlopeMarkers.Place(network, slope, field);
            Assert.That(markers.Count, Is.EqualTo(2), "a 30 m run has one pair");
            Assert.That(markers[0].Side, Is.Not.EqualTo(markers[1].Side));
        }

        [Test]
        public void NoPoleStandsInAZone_IncludingASharedZone()
        {
            var (network, field) = Network();
            var top = network.AddZone(new float2(1500f, 2500f), ZoneDiameter);
            var slopes = new[]
            {
                Straight(network, field, 300f, top),
                SlopeTo(network, field, top, new float2(1300f, 2150f)),
                SlopeTo(network, field, top, new float2(1700f, 2150f)),
            };

            foreach (var slope in slopes)
            {
                var markers = SlopeMarkers.Place(network, slope, field);
                Assert.That(markers.Count, Is.GreaterThanOrEqualTo(2));
                foreach (var m in markers)
                {
                    foreach (var zone in network.Zones)
                    {
                        Assert.That(math.distance(m.Position, zone.Centre), Is.GreaterThan(zone.Radius), $"slope {slope.Id}'s pole at {m.Along:F0} m is outside zone {zone.Id}");
                    }
                }
            }
        }

        [Test]
        public void EachPole_IsHalfWidthPlusOneMetreFromTheCentreLine_OnTheGround()
        {
            var (network, field) = Network();
            var slope = Straight(network, field, 400f);
            foreach (var m in SlopeMarkers.Place(network, slope, field))
            {
                var centre = slope.Profile.PointAt(m.Along);
                Assert.That(math.distance(m.Position, centre), Is.EqualTo(slope.HalfWidth + SlopeMarkers.EdgeOffset).Within(0.01f));
                Assert.That(m.Altitude, Is.EqualTo(field.AltitudeAt(m.Position.x, m.Position.y)).Within(0.001f), "the foot is on the ground");
                Assert.That(math.length(m.Facing), Is.EqualTo(1f).Within(1e-3f));
            }
        }

        private static Slope SlopeTo(SlopeNetwork network, HeightField field, SlopeZone start, float2 endCentre)
        {
            var end = network.AddZone(endCentre, ZoneDiameter);
            var slope = new Slope(network.NextSlopeId, start.Id, end.Id, new[] { start.Centre, end.Centre }, 30f, field);
            network.AddSlope(slope);
            return slope;
        }
    }
}
