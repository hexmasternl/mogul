using System.Linq;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>The snow mask and backdrop written next to the base map (design §6 and §9).</summary>
    public sealed class SnowMaskAndBackdropTests
    {
        private const int Size = 128;
        private static byte[] _mask;

        private static byte[] Mask => _mask ??= SnowMaskBuilder.Build(GeneratorFixture.Coarse, Size);

        [Test]
        public void TheMaskIsRgbaOverTheWholeMapAndDeterministic()
        {
            Assert.That(Mask.Length, Is.EqualTo(Size * Size * 4));
            Assert.That(SnowMaskBuilder.Build(GeneratorFixture.Coarse, Size), Is.EqualTo(Mask));
            for (var i = 3; i < Mask.Length; i += 4)
            {
                Assert.That(Mask[i], Is.EqualTo(255), "alpha");
            }
        }

        [Test]
        public void SusceptibilityIsEvenlySpreadOverTheValley()
        {
            var map = GeneratorFixture.Coarse;
            var values = Pixels(map).Where(p => SnowMaskBuilder.ValleyWeight(map.Regions, map.Settings, p.world.x, p.world.y) >= 1f)
                .Select(p => Mask[p.index * 4] / 255f).ToList();
            Assert.That(values.Count, Is.GreaterThan(500), "valley pixels");
            foreach (var level in new[] { 0.25f, 0.5f, 0.75f })
            {
                var share = values.Count(v => v < level) / (float)values.Count;
                Assert.That(share, Is.EqualTo(level).Within(0.03f), $"share below {level}");
            }
        }

        [Test]
        public void BaseCoverIsTheValleyBaseOnTheFloorAndTheMountainBaseHigherUp()
        {
            var map = GeneratorFixture.Coarse;
            var valley = SnowCoverage.GroundBase(1f) * 255f;
            var mountain = SnowCoverage.GroundBase(0f) * 255f;
            var sawValley = false;
            var sawMountain = false;
            foreach (var p in Pixels(map))
            {
                var weight = SnowMaskBuilder.ValleyWeight(map.Regions, map.Settings, p.world.x, p.world.y);
                if (weight >= 1f)
                {
                    Assert.That(Mask[p.index * 4 + 1], Is.EqualTo(valley).Within(1f));
                    sawValley = true;
                }
                else if (weight <= 0f)
                {
                    Assert.That(Mask[p.index * 4 + 1], Is.EqualTo(mountain).Within(1f));
                    sawMountain = true;
                }
            }

            Assert.That(sawValley && sawMountain, Is.True);
        }

        [Test]
        public void TheBlueChannelEncodesSteepness()
        {
            var map = GeneratorFixture.Coarse;
            int steep = 0, gentle = 0;
            foreach (var p in Pixels(map))
            {
                var steepness = map.Heights.SteepnessAt(p.world.x, p.world.y);
                var decoded = SnowCoverage.DecodeSteepness(Mask[p.index * 4 + 2] / 255f);
                if (steepness < SnowCoverage.SteepnessEncodeMin)
                {
                    gentle++;
                    Assert.That(Mask[p.index * 4 + 2], Is.Zero, "flatter than 30° encodes as 0");
                }
                else if (steepness <= SnowCoverage.SteepnessEncodeMax)
                {
                    steep++;
                    Assert.That(decoded, Is.EqualTo(steepness).Within(0.2f));
                }
            }

            Assert.That(steep, Is.GreaterThan(0), "the coarse map has cliffs");
            Assert.That(gentle, Is.GreaterThan(0));
        }

        [Test]
        public void TheBackdropStartsAtTheMapEdgeUnderTheTerrainAndFacesUp()
        {
            var map = GeneratorFixture.Coarse;
            var (vertices, triangles) = BackdropBuilder.Build(map.Settings, map.Heights);
            const int rings = 6;
            Assert.That(vertices.Length, Is.EqualTo((BackdropBuilder.Segments + 1) * rings));
            Assert.That(triangles.Length % 3, Is.Zero);
            Assert.That(triangles.All(t => t >= 0 && t < vertices.Length), Is.True);

            var size = map.Settings.MapSize;
            for (var s = 0; s <= BackdropBuilder.Segments; s++)
            {
                // The inner ring lies on the map's edge, just under the terrain there.
                var edge = vertices[s * rings];
                var onEdge = math.min(math.min(edge.x, size - edge.x), math.min(edge.z, size - edge.z));
                Assert.That(onEdge, Is.EqualTo(BackdropBuilder.EdgeTuck).Within(0.01f), $"segment {s} on the edge");
                var ground = map.Heights.AltitudeAt(edge.x, edge.z) - Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor;
                Assert.That(edge.y, Is.EqualTo(ground - BackdropBuilder.EdgeTuck).Within(0.01f), $"segment {s} under the terrain edge");

                // The outer rings lie well beyond the map corners.
                var centre = new float2(size * 0.5f);
                for (var r = 1; r < rings; r++)
                {
                    Assert.That(math.distance(vertices[s * rings + r].xz, centre), Is.GreaterThan(size * math.SQRT2 * 0.5f + 2000f));
                }
            }

            for (var t = 0; t < triangles.Length; t += 3)
            {
                var a = vertices[triangles[t]];
                var normal = math.cross(vertices[triangles[t + 1]] - a, vertices[triangles[t + 2]] - a);
                Assert.That(normal.y, Is.Not.EqualTo(0f), $"triangle {t / 3} is not edge-on");
                Assert.That(math.sign(normal.y), Is.EqualTo(math.sign(math.cross(vertices[triangles[1]] - vertices[triangles[0]], vertices[triangles[2]] - vertices[triangles[0]]).y)),
                    $"triangle {t / 3} winds like the others");
            }
        }

        [Test]
        public void TheBackdropIsTallerBehindTheMountainAndDeterministic()
        {
            var map = GeneratorFixture.Coarse;
            var (vertices, _) = BackdropBuilder.Build(map.Settings, map.Heights);
            var centre = new float2(map.Settings.MapSize * 0.5f);
            var north = vertices.Where(v => v.z - centre.y > 5000f).Max(v => v.y);
            var south = vertices.Where(v => centre.y - v.z > 5000f).Max(v => v.y);
            Assert.That(north, Is.GreaterThan(south));
            Assert.That(north, Is.LessThan(4000f), "a backdrop, not a wall");
            Assert.That(BackdropBuilder.Build(map.Settings, map.Heights).vertices, Is.EqualTo(vertices));
        }

        private static System.Collections.Generic.IEnumerable<(int index, float2 world)> Pixels(GeneratedMap map)
        {
            var cell = map.Settings.MapSize / Size;
            for (var z = 0; z < Size; z++)
            {
                for (var x = 0; x < Size; x++)
                {
                    yield return (z * Size + x, new float2(x + 0.5f, z + 0.5f) * cell);
                }
            }
        }
    }
}
