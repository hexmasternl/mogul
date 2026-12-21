using System.Linq;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>Spec terrain-cover: service road, walking paths and shacks on the 8 m default map.</summary>
    public sealed class GeneratorCoverTests
    {
        private static GeneratedMap Map => GeneratorFixture.Coarse;

        private static TerrainTrack Road => Map.Tracks[0];

        [Test]
        public void Road_IsFiveToSixMetresWide_AndStartsAtTheValleyEdge()
        {
            Assert.AreEqual(TrackKind.Road, Road.Kind);
            Assert.That(Road.Width, Is.InRange(5f, 6f));
            var start = Road.Start;
            Assert.That(start.y - Map.Regions.ValleyEdgeZ(start.x), Is.InRange(-30f, 30f), $"road starts at {start}");
        }

        [Test]
        public void Road_ReachesAboveTheTreeline()
        {
            var top = Road.Points.Max(p => Map.Heights.AltitudeAt(p.x, p.y));
            Assert.Greater(top, Mogul.Simulation.Terrain.MapProfile.Base.Treeline);
        }

        [Test]
        public void Road_NoTwentyMetreStretchSteeperThanTwelvePercent()
        {
            foreach (var road in Map.Tracks.Where(t => t.Kind == TrackKind.Road))
            {
                var (grade, at) = TrackCarver.SteepestStretch(Map.Heights, road.Points, 20f);
                Assert.LessOrEqual(grade, 0.12f, $"track {Map.Tracks.IndexOf(road)} of {Map.Tracks.Count}, {TrackCarver.Length(road.Points):0} m from {road.Start} to {road.End}: {grade:P1} at {at}");
            }
        }

        [Test]
        public void Road_GroundAcrossItIsLevel()
        {
            var points = TrackCarver.Resample(Road.Points, 10f);
            var worst = 0f;
            var worstAt = float2.zero;
            for (var i = 1; i < points.Count - 1; i++)
            {
                var along = math.normalize(points[i + 1] - points[i - 1]);
                var across = new float2(-along.y, along.x) * (Road.Width * 0.5f);
                var tilt = math.abs(Map.Heights.AltitudeAt(points[i].x + across.x, points[i].y + across.y)
                                    - Map.Heights.AltitudeAt(points[i].x - across.x, points[i].y - across.y));
                if (tilt > worst)
                {
                    worst = tilt;
                    worstAt = points[i];
                }
            }

            // Level means no more than a couple of degrees of cross-fall across the 5.5 m surface.
            Assert.LessOrEqual(worst / Road.Width, math.tan(math.radians(3f)), $"{worst:0.00} m cross-fall at {worstAt}");
        }

        [Test]
        public void Road_HasABranchToAShack()
        {
            var branches = Map.Tracks.Skip(1).Where(t => t.Kind == TrackKind.Road).ToList();
            Assert.IsTrue(branches.Any(b => Map.Shacks.Any(s => math.distance(b.End, s.Position) <= 15f)), "a road branch ends at a shack");
        }

        [Test]
        public void Paths_AtLeastTwo_EachEndingAtAShackOrViewpoint()
        {
            var paths = Map.Tracks.Where(t => t.Kind == TrackKind.Path).ToList();
            Assert.GreaterOrEqual(paths.Count, 2);
            foreach (var path in paths)
            {
                Assert.That(path.Width, Is.InRange(1.5f, 2.5f));
                var atShack = Map.Shacks.Any(s => math.distance(path.End, s.Position) <= 15f);
                var atViewpoint = Map.Viewpoints.Any(v => math.distance(path.End, v) <= 15f);
                Assert.IsTrue(atShack || atViewpoint, $"path ending at {path.End} leads to a shack or viewpoint");
            }
        }

        [Test]
        public void Shacks_ThreeToSix_OnLevelGroundNextToRoadOrPath()
        {
            Assert.That(Map.Shacks.Count, Is.InRange(3, 6));
            var tracks = new PolylineIndex();
            foreach (var track in Map.Tracks)
            {
                tracks.Add(track.Points);
            }

            foreach (var shack in Map.Shacks)
            {
                var p = shack.Position;
                Assert.AreEqual(MapRegion.Mountain, Map.Regions.Classify(p.x, p.y), $"shack at {p}");
                Assert.LessOrEqual(Map.Heights.SteepnessAt(p.x, p.y), 10f, $"shack at {p}");
                Assert.LessOrEqual(tracks.Distance(p, 15f), 15f, $"shack at {p}");
            }
        }
    }
}
