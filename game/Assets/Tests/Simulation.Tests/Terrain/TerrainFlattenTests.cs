using System;
using System.Linq;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>Flatten surface maths (game-play-terrain-editor task 1.1).</summary>
    public sealed class TerrainFlattenTests
    {
        private const int Size = 151;
        private const float Spacing = 2f;
        private static readonly float2 Centre = new float2(150f, 150f);

        internal static HeightField Field(Func<float, float, float> altitude, int size = Size, float spacing = Spacing)
        {
            var f = new HeightField(size, size, spacing);
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    f[x, z] = altitude(x * spacing, z * spacing);
                }
            }

            return f;
        }

        internal static HeightField Slope(float degrees) => Field((x, z) => 1500f + (x - 150f) * math.tan(math.radians(degrees)));

        private static FlattenPlan Plan(HeightField field, float side, float2? centre = null) =>
            TerrainFlatten.Plan(field, centre ?? Centre, side, FlattenLimits.Default);

        [Test]
        public void TenDegrees_TwentyMetreSquare_IsFlatAtTheOldMean()
        {
            var field = Slope(10f);
            var plan = Plan(field, 20f);
            var inner = (int)(plan.HalfSide / Spacing);
            var cx = (int)(plan.Centre.x / Spacing);
            var cz = (int)(plan.Centre.y / Spacing);
            var mean = 0.0;
            var n = 0;
            for (var z = cz - inner; z <= cz + inner; z++)
            {
                for (var x = cx - inner; x <= cx + inner; x++)
                {
                    mean += field[x, z];
                    n++;
                }
            }

            mean /= n;
            plan.ApplyTo(field);
            for (var z = cz - inner; z <= cz + inner; z++)
            {
                for (var x = cx - inner; x <= cx + inner; x++)
                {
                    Assert.AreEqual(mean, field[x, z], 0.05f, $"sample {x}, {z}");
                }
            }

            Assert.AreEqual((float)mean, plan.FlatHeight, 1e-3f);
            Assert.Greater(plan.Volume, 0f);
            Assert.AreEqual(0f, field.SteepnessAt(plan.Centre.x, plan.Centre.y, 4f), 1e-3f, "no slope inside the square");
        }

        [Test]
        public void LevelGround_DoesNotMove()
        {
            var field = Field((x, z) => 1400f);
            var before = (float[])field.Heights.Clone();
            var plan = Plan(field, 20f);
            plan.ApplyTo(field);
            Assert.AreEqual(0f, plan.Volume, 1e-3f);
            Assert.AreEqual(0f, plan.DeepestChange, 1e-4f);
            for (var i = 0; i < before.Length; i++)
            {
                Assert.AreEqual(before[i], field.Heights[i], 0.05f);
            }
        }

        [Test]
        public void FifteenDegrees_TwentyMetreSquare_BandIsNoSteeperThan30Degrees()
        {
            var field = Slope(15f);
            var plan = Plan(field, 20f);
            plan.ApplyTo(field);
            var steepest = 0f;
            var r = plan.Region;
            for (var z = r.YMin; z < r.YMax - 1; z++)
            {
                for (var x = r.XMin; x < r.XMax - 1; x++)
                {
                    var gx = (field[x + 1, z] - field[x, z]) / Spacing;
                    var gz = (field[x, z + 1] - field[x, z]) / Spacing;
                    steepest = math.max(steepest, math.degrees(math.atan(math.sqrt(gx * gx + gz * gz))));
                }
            }

            Assert.LessOrEqual(steepest, 30f, $"band {plan.Band} m");
            Assert.GreaterOrEqual(plan.Band, 10f, "at least half the side");
            Assert.LessOrEqual(plan.Band, 30f);
        }

        /// <summary>
        /// A step would be a jump; the smoothstep band still curves one sample before its outer edge (about 0.14 m extra
        /// rise over 2 m on 15°), which is a bend, not a step. A smootherstep would meet 0.05 m there but cannot keep
        /// the band under 30° within the 30 m band limit.
        /// </summary>
        private const float MaxEdgeExcess = 0.2f;

        [Test]
        public void BandMeetsTheSquareAndTheUntouchedGround_WithoutAStep()
        {
            var original = Slope(15f);
            var field = original.Clone();
            var plan = Plan(field, 20f);
            plan.ApplyTo(field);
            var cz = (int)(plan.Centre.y / Spacing);
            var cx = (int)(plan.Centre.x / Spacing);
            var edgeIn = cx + (int)(plan.HalfSide / Spacing);
            var edgeOut = cx + (int)math.ceil((plan.HalfSide + plan.Band) / Spacing);
            foreach (var x in new[] { edgeIn, edgeOut - 1, edgeOut })
            {
                var before = math.abs(original[x + 1, cz] - original[x, cz]);
                var after = math.abs(field[x + 1, cz] - field[x, cz]);
                Assert.LessOrEqual(after, before + MaxEdgeExcess, $"step at x = {x}");
            }

            // Uphill side as well (the slope rises with x, so the inner edge going down is the other direction).
            var west = cx - (int)(plan.HalfSide / Spacing);
            Assert.LessOrEqual(math.abs(field[west, cz] - field[west - 1, cz]), math.abs(original[west, cz] - original[west - 1, cz]) + MaxEdgeExcess);
        }

        [Test]
        public void OutsideTheRegion_EverySampleIsBitIdentical()
        {
            var original = Slope(12f);
            var field = original.Clone();
            var plan = Plan(field, 36f, new float2(141f, 163f));
            plan.ApplyTo(field);
            var r = plan.Region;
            var changedInside = 0;
            for (var z = 0; z < Size; z++)
            {
                for (var x = 0; x < Size; x++)
                {
                    if (r.Contains(x, z))
                    {
                        changedInside += field[x, z] != original[x, z] ? 1 : 0;
                        continue;
                    }

                    Assert.AreEqual(BitConverter.SingleToInt32Bits(original[x, z]), BitConverter.SingleToInt32Bits(field[x, z]), $"{x}, {z}");
                }
            }

            Assert.Greater(changedInside, 0);
            foreach (var x in Enumerable.Range(0, Size))
            {
                foreach (var z in new[] { 0, Size - 1 })
                {
                    Assert.IsFalse(plan.Affects(new float2(x, z) * Spacing), "the band ends inside the region");
                }
            }
        }

        [Test]
        public void Plan_DoesNotChangeTheField()
        {
            var field = Slope(10f);
            var before = (float[])field.Heights.Clone();
            Plan(field, 40f);
            CollectionAssert.AreEqual(before, field.Heights);
        }

        [Test]
        public void SnapsTheCentreToASample_AndTheSideToWholeCells()
        {
            var plan = Plan(Slope(5f), 17f, new float2(151.3f, 148.9f));
            Assert.AreEqual(new float2(152f, 148f), plan.Centre);
            Assert.AreEqual(0f, plan.Side % Spacing, 1e-4f);
        }

        [Test]
        public void SizeSteps_AreTwoMetresTo20_ThenFour_AndClamp()
        {
            Assert.AreEqual(24, FlattenLimits.Sizes.Length);
            Assert.AreEqual(16f, FlattenLimits.Default.DefaultSide);
            Assert.AreEqual(18f, FlattenLimits.Larger(16f));
            Assert.AreEqual(24f, FlattenLimits.Larger(20f));
            Assert.AreEqual(20f, FlattenLimits.Smaller(24f));
            Assert.AreEqual(4f, FlattenLimits.Smaller(4f));
            Assert.AreEqual(80f, FlattenLimits.Larger(80f));
            Assert.AreEqual(4f, FlattenLimits.Default.MinSide);
            Assert.AreEqual(80f, FlattenLimits.Default.MaxSide);
            Assert.AreEqual(80f, FlattenLimits.Step(16f, 100));
        }

        [Test]
        public void ReachingPastTheMapEdge_IsMarkedOutside()
        {
            var plan = Plan(Slope(5f), 20f, new float2(6f, 150f));
            Assert.IsTrue(plan.OutsideMap);
            Assert.AreEqual(0, plan.Region.XMin);
            Assert.IsFalse(Plan(Slope(5f), 20f).OutsideMap);
        }
    }
}
