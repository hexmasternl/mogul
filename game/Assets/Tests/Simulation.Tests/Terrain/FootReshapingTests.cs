using System.Globalization;
using System.Linq;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>Spec base-terrain, "Foot reshaping leaves the upper mountain unchanged" (game-terrain-gentler-mountain-foot).</summary>
    public sealed class FootReshapingTests
    {
        /// <summary>
        /// Heights of the 8 m map from the code default settings, on a 9 × 9 grid every 512 m (row by row from the
        /// south-west corner), as generator version 1 made them before the foot reshaping was added.
        /// </summary>
        private static readonly float[] VersionOneHeights =
        {
            1237.094f, 1200.422f, 1199.702f, 1199.365f, 1199.461f, 1200.494f, 1200.318f, 1199.890f, 1237.114f, 1237.118f, 1199.368f, 1199.519f, 1200.130f, 1199.988f, 1199.781f, 1200.353f, 1200.115f, 1237.054f, 1324.565f, 1252.155f, 1252.971f, 1267.129f, 1247.016f, 1288.463f, 1283.116f, 1270.046f, 1401.289f, 1536.234f, 1352.073f, 1437.598f, 1513.687f, 1518.125f, 1518.540f, 1490.044f, 1411.499f, 1641.839f, 1620.900f, 1466.568f, 1563.058f, 1724.984f, 1864.987f, 1853.330f, 1709.577f, 1579.305f, 1596.534f, 1553.313f, 1603.316f, 2047.168f, 2048.697f, 2142.014f, 2174.929f, 1984.109f, 1921.807f, 1775.768f, 1599.249f, 1641.916f, 1941.166f, 2136.977f, 2492.470f, 2474.432f, 2117.753f, 1922.379f, 1990.926f, 1716.516f, 1604.321f, 1837.641f, 2240.836f, 2566.480f, 2551.040f, 2212.873f, 1917.795f, 1784.126f, 1542.054f, 1779.758f, 2000.269f, 2311.008f, 2605.834f, 2551.325f, 2309.379f, 2134.104f, 1782.665f
        };

        private static GeneratedMap _defaults;

        private static GeneratedMap Defaults => _defaults ??= BaseMapGenerator.Generate(new BaseMapSettings { Spacing = 8f });

        private static BaseMapSettings FootOn() => new BaseMapSettings
        {
            Spacing = 8f,
            FootTopZ = 1500f,
            FootTopBlend = 60f,
            FootValleyShift = 80f,
            FootTargetGradeDegrees = 22f,
            FootDetailAmplitude = 3f,
        };

        [Test]
        public void UpperMountainUnchanged_OnlyTheBandDiffers()
        {
            var on = FootOn();
            var with = BaseMapGenerator.GenerateLandform(on).Heights;
            var without = BaseMapGenerator.GenerateLandform(new BaseMapSettings { Spacing = 8f }).Heights;
            int outside = 0, inside = 0, changedInside = 0;
            for (var z = 0; z < with.SizeZ; z++)
            {
                for (var x = 0; x < with.SizeX; x++)
                {
                    var px = x * with.Spacing;
                    var pz = z * with.Spacing;
                    if (pz >= on.FootTopZ + with.Spacing || px < on.FootMinX - on.FootSideBlend || px > on.FootMaxX + on.FootSideBlend)
                    {
                        outside++;
                        Assert.AreEqual(without[x, z], with[x, z], 0.01f, $"unchanged at ({px}, {pz})");
                    }
                    else if (px >= on.FootMinX && px <= on.FootMaxX && pz > 900f && pz < on.FootTopZ - on.FootTopBlend)
                    {
                        inside++;
                        if (math.abs(without[x, z] - with[x, z]) > 1f)
                        {
                            changedInside++;
                        }
                    }
                }
            }

            Assert.Greater(outside, with.Heights.Length / 2);
            Assert.Greater(changedInside, inside / 2, "the foot band is reshaped");
        }

        [Test]
        public void SameFootSettingsGiveTheSameMapTwice()
        {
            var first = BaseMapGenerator.GenerateLandform(FootOn()).Heights.Heights;
            var second = BaseMapGenerator.GenerateLandform(FootOn()).Heights.Heights;
            Assert.AreEqual(first.Length, second.Length);
            for (var i = 0; i < first.Length; i++)
            {
                Assert.AreEqual(first[i], second[i], 0.01f, $"sample {i}");
            }
        }

        [Test]
        public void ReshapedFoot_IsNoSteeperThanItsTargetGrade()
        {
            var on = FootOn();
            var field = BaseMapGenerator.GenerateLandform(on).Heights;
            var steepest = 0f;
            for (var z = 160f; z <= 1350f; z += 16f)
            {
                for (var x = on.FootMinX + 32f; x <= on.FootMaxX - 32f; x += 16f)
                {
                    steepest = math.max(steepest, field.SteepnessAt(x, z));
                }
            }

            Assert.Less(steepest, 30f, "the start area below the band's top line is buildable for a tow lift");
        }

        [Test]
        public void ValleyEdge_ShiftsSouthAcrossTheStartAreaOnly()
        {
            var off = new MapRegions(new BaseMapSettings());
            var on = new MapRegions(new BaseMapSettings { FootValleyShift = 80f, FootSideBlend = 200f });

            for (var x = 0f; x <= 4096f; x += 16f)
            {
                Assert.AreEqual(off.ValleyEdgeZ(x), on.BaseValleyEdgeZ(x), 1e-3f, $"base edge at x {x}");
                if (x < 1448f - 200f || x > 2648f + 200f)
                {
                    Assert.AreEqual(off.ValleyEdgeZ(x), on.ValleyEdgeZ(x), 1e-3f, $"edge outside the band at x {x}");
                }
                else if (x >= 1448f && x <= 2648f)
                {
                    Assert.AreEqual(off.ValleyEdgeZ(x) - 80f, on.ValleyEdgeZ(x), 1e-3f, $"edge inside the band at x {x}");
                }
                else
                {
                    var shift = off.ValleyEdgeZ(x) - on.ValleyEdgeZ(x);
                    Assert.That(shift, Is.InRange(0f, 80f), $"edge in the side blend at x {x}");
                }
            }

            Assert.AreEqual(off.ValleyEdgeZ(2048f) - 80f, on.ValleyEdgeZ(2048f), 1e-3f, "the centre of the start area");
            var oldEdge = off.ValleyEdgeZ(2048f);
            Assert.AreEqual(MapRegion.Valley, off.Classify(2048f, oldEdge - 40f));
            Assert.AreEqual(MapRegion.Apron, on.Classify(2048f, oldEdge - 40f), "40 m below the old edge is now apron");
            Assert.AreEqual(MapRegion.Valley, on.Classify(2048f, oldEdge - 100f));

            // The edge never moves south of FootValleyEdgeMinZ (the main road's valley-floor strip).
            var floored = new MapRegions(new BaseMapSettings { FootValleyShift = 80f, FootValleyEdgeMinZ = 480f });
            for (var x = 0f; x <= 4096f; x += 16f)
            {
                var expected = math.max(on.ValleyEdgeZ(x), math.min(off.ValleyEdgeZ(x), 480f));
                Assert.AreEqual(expected, floored.ValleyEdgeZ(x), 1e-3f, $"floored edge at x {x}");
                Assert.GreaterOrEqual(floored.ValleyEdgeZ(x), math.min(off.ValleyEdgeZ(x), 480f) - 1e-3f);
            }
        }

        [Test]
        public void ReshapingOff_DefaultSettingsGiveTheVersionOneHeights()
        {
            var field = Defaults.Heights;
            var actual = new float[81];
            for (var z = 0; z < 9; z++)
            {
                for (var x = 0; x < 9; x++)
                {
                    actual[z * 9 + x] = field[x * 64, z * 64];
                }
            }

            var listing = string.Join(", ", actual.Select(h => h.ToString("0.000", CultureInfo.InvariantCulture) + "f"));
            Assert.AreEqual(81, VersionOneHeights.Length, listing);
            for (var i = 0; i < actual.Length; i++)
            {
                Assert.AreEqual(VersionOneHeights[i], actual[i], 0.01f, $"sample {i}");
            }
        }
    }
}
