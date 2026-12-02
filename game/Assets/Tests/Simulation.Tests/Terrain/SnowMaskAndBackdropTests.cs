using System.Linq;
using Mogul.Simulation.Snow;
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
        public void TheRockBlockerFollowsSteepness()
        {
            var map = GeneratorFixture.Coarse;
            int steep = 0, steepBlocked = 0, gentle = 0, gentleBlocked = 0;
            foreach (var p in Pixels(map))
            {
                var steepness = map.Heights.SteepnessAt(p.world.x, p.world.y);
                var blocked = Mask[p.index * 4 + 2] > 200;
                if (steepness > 45f)
                {
                    steep++;
                    steepBlocked += blocked ? 1 : 0;
                }
                else if (steepness < 30f)
                {
                    gentle++;
                    gentleBlocked += blocked ? 1 : 0;
                }
            }

            Assert.That(steep, Is.GreaterThan(0), "the coarse map has cliffs");
            Assert.That(steepBlocked, Is.EqualTo(steep));
            Assert.That(gentleBlocked, Is.Zero);
            Assert.That(gentle, Is.GreaterThan(0));
        }

        [Test]
        public void TheBackdropRingsTheMapFacingInwards()
        {
            var settings = GeneratorFixture.CoarseSettings();
            var (vertices, triangles) = BackdropBuilder.Build(settings);
            Assert.That(triangles.Length % 3, Is.Zero);
            Assert.That(triangles.All(t => t >= 0 && t < vertices.Length), Is.True);

            var centre = new float2(settings.MapSize * 0.5f);
            var halfDiagonal = settings.MapSize * math.SQRT2 * 0.5f;
            foreach (var v in vertices)
            {
                Assert.That(math.distance(v.xz, centre), Is.GreaterThan(halfDiagonal + 2000f), "beyond the map corners");
            }

            for (var t = 0; t < triangles.Length; t += 3)
            {
                var a = vertices[triangles[t]];
                var b = vertices[triangles[t + 1]];
                var c = vertices[triangles[t + 2]];
                var normal = math.cross(b - a, c - a);
                Assert.That(normal.y, Is.GreaterThan(0f), $"triangle {t / 3} faces the sky");

                // The slopes in front of the crest (the first two ring gaps of each segment) face the map.
                var gap = t / 3 % 8 / 2;
                if (gap < 2)
                {
                    var inward = centre - (a.xz + b.xz + c.xz) / 3f;
                    Assert.That(math.dot(normal.xz, inward), Is.GreaterThan(0f), $"triangle {t / 3} faces the map");
                }
            }
        }

        [Test]
        public void TheBackdropIsTallerBehindTheMountainAndDeterministic()
        {
            var settings = GeneratorFixture.CoarseSettings();
            var (vertices, _) = BackdropBuilder.Build(settings);
            var centre = new float2(settings.MapSize * 0.5f);
            var north = vertices.Where(v => v.z - centre.y > 5000f).Max(v => v.y);
            var south = vertices.Where(v => centre.y - v.z > 5000f).Max(v => v.y);
            Assert.That(north, Is.GreaterThan(south));
            Assert.That(north, Is.LessThan(4000f), "a backdrop, not a wall");
            Assert.That(BackdropBuilder.Build(settings).vertices, Is.EqualTo(vertices));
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
