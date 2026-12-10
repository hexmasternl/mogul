using Mogul.Simulation.Lifts;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>The station levelling planner (game-play-lift-station-levelling task 1.2).</summary>
    public sealed class StationLevellingTests
    {
        private const float Spacing = 2f;

        /// <summary>A 10 × 10 m footprint centred at (150, 150) facing north (+z), on a slope rising to the north.</summary>
        private static OrientedRect Footprint(float yawDegrees = 0f)
        {
            math.sincos(math.radians(yawDegrees), out var s, out var c);
            return new OrientedRect(new float2(150f, 150f), new float2(s, c), 5f, 5f);
        }

        private static HeightField NorthSlope(float degrees) =>
            TerrainFlattenTests.Field((x, z) => 1500f + (z - 150f) * math.tan(math.radians(degrees)));

        [Test]
        public void Apron_GrowsTheFootprintOnTheGivenSides()
        {
            var f = Footprint();
            var behind = StationLevelling.WithApron(f, ApronSides.Behind);
            Assert.AreEqual(9f, behind.HalfLength, 1e-4f);
            Assert.AreEqual(146f, behind.Centre.y, 1e-4f);
            var ahead = StationLevelling.WithApron(f, ApronSides.Ahead);
            Assert.AreEqual(154f, ahead.Centre.y, 1e-4f);
            var across = StationLevelling.WithApron(f, ApronSides.Across);
            Assert.AreEqual(13f, across.HalfWidth, 1e-4f);
            Assert.AreEqual(5f, across.HalfLength, 1e-4f);
        }

        [Test]
        public void TwentyDegrees_AreaIsFlatAtTheMeanOfTheGroundItCovered()
        {
            var field = NorthSlope(20f);
            var plan = StationLevelling.Plan(field, Footprint(), ApronSides.Behind, FlattenLimits.Default);
            var mean = 0.0;
            var n = 0;
            for (var z = 0; z < field.SizeZ; z++)
            {
                for (var x = 0; x < field.SizeX; x++)
                {
                    if (plan.DistanceToArea(new float2(x, z) * Spacing) <= 1e-4f)
                    {
                        mean += field[x, z];
                        n++;
                    }
                }
            }

            Assert.Greater(n, 0);
            Assert.AreEqual(mean / n, plan.FlatHeight, 1e-3f);
            plan.ApplyTo(field);
            for (var z = plan.Region.YMin; z < plan.Region.YMax; z++)
            {
                for (var x = plan.Region.XMin; x < plan.Region.XMax; x++)
                {
                    if (plan.DistanceToArea(new float2(x, z) * Spacing) <= 1e-4f)
                    {
                        Assert.AreEqual(plan.FlatHeight, field[x, z], 1e-3f);
                    }
                }
            }

            Assert.Less(field.SteepnessAt(150f, 146f, Spacing), 0.5f);
        }

        [Test]
        public void TwentyDegrees_NoStepAtEitherBandEdge_BandAtMostThirtyDegrees_BeyondUntouched()
        {
            var field = NorthSlope(20f);
            var before = (float[])field.Heights.Clone();
            var plan = StationLevelling.Plan(field, Footprint(), ApronSides.Ahead, FlattenLimits.Default);
            Assert.GreaterOrEqual(plan.Band, FlattenLimits.Default.BandMin);
            plan.ApplyTo(field);
            var cap = math.tan(math.radians(30f)) + 1e-3f;
            var maxStep = 0f;
            for (var z = 1; z < field.SizeZ - 1; z++)
            {
                for (var x = 1; x < field.SizeX - 1; x++)
                {
                    var d = plan.DistanceToArea(new float2(x, z) * Spacing);
                    if (d > plan.Band + 1e-3f)
                    {
                        Assert.AreEqual(before[z * field.SizeX + x], field[x, z], 0f, "ground beyond the band changed");
                        continue;
                    }

                    if (d <= 0f)
                    {
                        continue;
                    }

                    var gx = (field[x + 1, z] - field[x, z]) / Spacing;
                    var gz = (field[x, z + 1] - field[x, z]) / Spacing;
                    Assert.LessOrEqual(math.sqrt(gx * gx + gz * gz), cap, $"band too steep at ({x}, {z})");
                    maxStep = math.max(maxStep, math.abs(field[x, z + 1] - field[x, z]));
                }
            }

            // No ledge: no neighbouring pair in the band differs by more than the 30° rise over one cell.
            Assert.LessOrEqual(maxStep, cap * Spacing);
        }

        [Test]
        public void DiagonalStation_LevelsTheTurnedRectangle()
        {
            var field = NorthSlope(18f);
            var footprint = Footprint(45f);
            var plan = StationLevelling.Plan(field, footprint, ApronSides.Behind, FlattenLimits.Default);
            plan.ApplyTo(field);
            var area = plan.Area;
            Assert.AreEqual(45f, math.degrees(math.atan2(area.AxisZ.x, area.AxisZ.y)), 1e-3f);
            for (var i = 0; i < 4; i++)
            {
                // Just inside each corner of the turned area the ground is at the flat height.
                var p = math.lerp(area.Corner(i), area.Centre, 0.15f);
                Assert.AreEqual(plan.FlatHeight, field.AltitudeAt(p.x, p.y), 0.05f, $"corner {i}");
            }

            // Behind the station (apron side, south-west) is levelled; well outside the band is not.
            var apron = footprint.Centre - footprint.AxisZ * 9f;
            Assert.AreEqual(plan.FlatHeight, field.AltitudeAt(apron.x, apron.y), 0.05f);
            Assert.Less(plan.DeepestChange, 8f);
        }

        [Test]
        public void FlatGround_MovesNoEarth()
        {
            var field = NorthSlope(0f);
            var plan = StationLevelling.Plan(field, Footprint(), ApronSides.Behind, FlattenLimits.Default);
            Assert.AreEqual(0f, plan.Volume, 1e-3f);
            Assert.AreEqual(0f, plan.DeepestChange, 1e-4f);
        }
    }
}
