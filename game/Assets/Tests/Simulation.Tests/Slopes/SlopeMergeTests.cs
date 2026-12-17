using System.Linq;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>The merge candidate and merge point while drawing (game-play-slope-merging task 2.1).</summary>
    public sealed class SlopeMergeTests
    {
        /// <summary>A session on a 15° hill with built slope 1 from (600, 1000) down to (600, 400), 30 m wide.</summary>
        internal static GameSession WithHost(out Slope host, Mogul.Simulation.Terrain.HeightField field = null)
        {
            var session = GameSession.FromMap(field ?? FlattenCheckTests.Slope(15f), new MapCover());
            session.InPlayArea = _ => true;
            var result = session.BuildSlope(new SlopeRequest(new float2(600f, 1000f), 60f, new float2(600f, 400f), 60f));
            Assert.That(result.Built, Is.True, string.Join(", ", result.Estimate.Plan.Issues.Select(i => i.Text)));
            host = result.Slope;
            return session;
        }

        /// <summary>A slope from (300, 1000) bending into the host's strip around z 700 and on to the host's end zone.</summary>
        internal static SlopeRequest IntoHost(Slope host, float width = 30f) =>
            new SlopeRequest(new float2(300f, 1000f), 60f, new float2(600f, 400f), 60f, new[] { new float2(450f, 850f), new float2(600f, 700f) }, width,
                0, host.EndZoneId);

        [Test]
        public void SameEndZone_OverlappingOnTheWay_IsACandidate()
        {
            var session = WithHost(out var host);

            var merge = session.EstimateSlope(IntoHost(host)).Merge;

            Assert.That(merge, Is.Not.Null);
            Assert.That(merge.Host, Is.SameAs(host));
            var sections = session.SlopeNetwork.SectionsOf(host);
            Assert.That(sections.OfficialEnd - (sections.OfficialStart + merge.HostDistance), Is.GreaterThan(200f), "Well above the host's end.");
            Assert.That(math.abs(merge.MergePoint.x - 600f), Is.EqualTo(15f).Within(1.5f), "The merge point is where the line enters the strip.");
            Assert.That(merge.JunctionCentre.x, Is.EqualTo(600f).Within(0.5f), "The junction lies on the host's centre line.");
            Assert.That(merge.JunctionDiameter, Is.EqualTo(40f));
            Assert.That(merge.JunctionZoneId, Is.EqualTo(0));
        }

        [Test]
        public void DifferentEndZone_IsNoCandidate()
        {
            var session = WithHost(out var host);
            var request = new SlopeRequest(new float2(300f, 1000f), 60f, new float2(800f, 400f), 60f,
                new[] { new float2(450f, 850f), new float2(600f, 700f) });

            Assert.That(session.EstimateSlope(request).Merge, Is.Null);
        }

        [Test]
        public void OverlapOnlyNearTheBottom_IsNoCandidate()
        {
            var session = WithHost(out var host);
            // Runs west of the host and enters its strip about 30 m above its official end (z 430).
            var request = new SlopeRequest(new float2(300f, 1000f), 60f, new float2(600f, 400f), 60f,
                new[] { new float2(400f, 700f), new float2(540f, 465f), new float2(590f, 460f) }, 30f, 0, host.EndZoneId);

            Assert.That(session.EstimateSlope(request).Merge, Is.Null);
        }

        [Test]
        public void SharedStartZone_DoesNotCountAsAnEntry()
        {
            var session = WithHost(out var host);
            // Starts in the host's start zone, runs beside it, then ends in the host's end zone.
            var request = new SlopeRequest(new float2(600f, 1000f), 60f, new float2(600f, 400f), 60f, new[] { new float2(640f, 900f), new float2(640f, 500f) }, 30f,
                host.StartZoneId, host.EndZoneId);

            var merge = session.EstimateSlope(request).Merge;

            Assert.That(merge == null || merge.Along > 60f, Is.True, "No merge right below the shared start zone.");
        }
    }
}
