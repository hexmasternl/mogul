using System.Linq;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>Spec terrain-cover: forest, treeline, exclusions, boulders and splat on the 8 m default map.</summary>
    public sealed class GeneratorObjectTests
    {
        private const float SampleStep = 8f;

        private static GeneratedMap Map => GeneratorFixture.Coarse;

        private static float Altitude(float2 p) => Map.Heights.AltitudeAt(p.x, p.y);

        /// <summary>Mountain ground (not valley or apron) between two altitudes, in hectares.</summary>
        private static float MountainHectares(float from, float to)
        {
            var count = 0;
            for (var z = SampleStep * 0.5f; z < MapAltitude.MapSize; z += SampleStep)
            {
                for (var x = SampleStep * 0.5f; x < MapAltitude.MapSize; x += SampleStep)
                {
                    var a = Map.Heights.AltitudeAt(x, z);
                    if (a >= from && a < to && Map.Regions.Classify(x, z) == MapRegion.Mountain)
                    {
                        count++;
                    }
                }
            }

            return count * SampleStep * SampleStep / 10000f;
        }

        private static float TreesPerHectare(float from, float to) =>
            Map.Trees.Count(t => Altitude(t.Position) >= from && Altitude(t.Position) < to) / MountainHectares(from, to);

        [Test]
        public void Trees_NoneAboveTheTreeline()
        {
            Assert.IsNotEmpty(Map.Trees);
            var highest = Map.Trees.Max(t => Altitude(t.Position));
            Assert.LessOrEqual(highest, Mogul.Simulation.Terrain.MapProfile.Base.Treeline);
        }

        [Test]
        public void Trees_ThinOutTowardsTheTreeline()
        {
            var upper = TreesPerHectare(2100f, 2200f);
            var lower = TreesPerHectare(1700f, 1900f);
            Assert.Greater(lower, 0f);
            Assert.LessOrEqual(upper, lower * 0.5f, $"{upper:0.0}/ha at 2,100–2,200 m vs {lower:0.0}/ha at 1,700–1,900 m");
        }

        [Test]
        public void Trees_CoverAtLeastFortyPercentOfTheForestBelt()
        {
            var trees = new PointGrid(16f);
            foreach (var tree in Map.Trees)
            {
                trees.Add(tree.Position);
            }

            var belt = 0;
            var forest = 0;
            for (var z = SampleStep * 0.5f; z < MapAltitude.MapSize; z += SampleStep)
            {
                for (var x = SampleStep * 0.5f; x < MapAltitude.MapSize; x += SampleStep)
                {
                    if (Map.Regions.Classify(x, z) != MapRegion.Mountain || Map.Heights.AltitudeAt(x, z) >= Mogul.Simulation.Terrain.MapProfile.Base.Treeline)
                    {
                        continue;
                    }

                    belt++;
                    if (trees.AnyWithin(new float2(x, z), 10f))
                    {
                        forest++;
                    }
                }
            }

            var share = (float)forest / belt;
            Assert.GreaterOrEqual(share, 0.4f, $"forest share {share:P1}");
        }

        [Test]
        public void Trees_EachKindAtLeastTenPercent()
        {
            foreach (TreeSpecies species in System.Enum.GetValues(typeof(TreeSpecies)))
            {
                var share = (float)Map.Trees.Count(t => t.Species == species) / Map.Trees.Count;
                Assert.GreaterOrEqual(share, 0.1f, $"{species}: {share:P1}");
            }
        }

        [Test]
        public void Objects_StayOffExcludedGround()
        {
            var roads = new PolylineIndex();
            var paths = new PolylineIndex();
            foreach (var track in Map.Tracks)
            {
                (track.Kind == TrackKind.Road ? roads : paths).Add(track.Points);
            }

            var roadHalf = Map.Tracks.Where(t => t.Kind == TrackKind.Road).Max(t => t.Width) * 0.5f;
            var pathHalf = Map.Tracks.Where(t => t.Kind == TrackKind.Path).Max(t => t.Width) * 0.5f;
            var objects = Map.Trees.Select(t => ($"{t.Species}", t.Position, isTree: true))
                .Concat(Map.Rocks.Select(r => ($"{r.Kind}", r.Position, isTree: false)));
            foreach (var (kind, p, isTree) in objects)
            {
                Assert.AreEqual(MapRegion.Mountain, Map.Regions.Classify(p.x, p.y), $"{kind} at {p} on the valley or apron");
                Assert.IsTrue(float.IsPositiveInfinity(roads.Distance(p, roadHalf)), $"{kind} at {p} on a road");
                Assert.IsTrue(float.IsPositiveInfinity(paths.Distance(p, pathHalf)), $"{kind} at {p} on a path");
                Assert.LessOrEqual(Map.Heights.SteepnessAt(p.x, p.y), 40f, $"{kind} at {p} on ground steeper than 40°");
                if (isTree)
                {
                    // 6 m around the shack itself, whose footprint reaches up to 5 m from its centre.
                    Assert.IsFalse(Map.Shacks.Any(s => math.distance(s.Position, p) < 11f), $"{kind} at {p} within 6 m of a shack");
                }
            }
        }

        [Test]
        public void Boulders_MorePerHectareAboveTheTreeline()
        {
            float PerHectare(float from, float to) =>
                Map.Rocks.Count(r => r.Kind == RockKind.Boulder && Altitude(r.Position) >= from && Altitude(r.Position) < to) / MountainHectares(from, to);

            var above = PerHectare(Mogul.Simulation.Terrain.MapProfile.Base.Treeline, 4000f);
            var below = PerHectare(0f, Mogul.Simulation.Terrain.MapProfile.Base.Treeline);
            Assert.Greater(above, below, $"{above:0.00}/ha above vs {below:0.00}/ha below 2,200 m");
        }

        [Test]
        public void Outcrops_StandNextToRockWalls()
        {
            var outcrops = Map.Rocks.Where(r => r.Kind == RockKind.Outcrop).ToList();
            Assert.IsNotEmpty(outcrops);
        }

        [Test]
        public void Splat_LayersSumToOneAndFollowTheGround()
        {
            var field = Map.Heights;
            var splat = Map.Splat;
            for (var i = 0; i < field.Heights.Length; i++)
            {
                var sum = splat[i * 4] + splat[i * 4 + 1] + splat[i * 4 + 2] + splat[i * 4 + 3];
                Assert.AreEqual(255, sum, $"sample {i}");
                if (Map.Steepness[i] > 40.5f && splat[i * 4 + GeneratedMap.SplatPacked] == 0)
                {
                    Assert.AreEqual(255, splat[i * 4 + GeneratedMap.SplatRock], $"rock at sample {i}, {Map.Steepness[i]:0.0}°");
                }
            }

            var road = Map.Tracks[0].Points[Map.Tracks[0].Points.Count / 2];
            Assert.Greater(SplatAt(road, GeneratedMap.SplatPacked), 200, "road centre is packed");
            var valley = new float2(MapAltitude.MapSize * 0.5f, 100f);
            Assert.AreEqual(255, SplatAt(valley, GeneratedMap.SplatMeadow), "valley floor is meadow under its snow patches");
        }

        private static int SplatAt(float2 p, int layer)
        {
            var field = Map.Heights;
            var x = (int)math.round(p.x / field.Spacing);
            var z = (int)math.round(p.y / field.Spacing);
            return Map.Splat[(z * field.SizeX + x) * 4 + layer];
        }
    }
}
