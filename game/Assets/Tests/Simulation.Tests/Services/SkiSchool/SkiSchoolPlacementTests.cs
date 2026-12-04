using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services
{
    /// <summary>The ski-school-placement spec for the school building, on synthetic height fields (assets-ski-school task 1.4).</summary>
    public sealed class SkiSchoolPlacementTests
    {
        private const float Floor = 1200f;
        private static readonly float2 At = new float2(300f, 300f);

        private static HeightField Field(System.Func<float, float, float> altitude) => ServiceBuildingPlacementTests.Field(altitude);

        private static SkiSchoolPlacementResult Check(HeightField field, float2? at = null, float yaw = 0f,
            IReadOnlyList<BuildingFootprint> built = null, TreeGridIndex trees = null) =>
            SkiSchoolPlacement.Evaluate(field, at ?? At, yaw, built, trees);

        /// <summary>
        /// A plane of <paramref name="degrees"/> through <see cref="At"/>, turned so the relief over the 16 × 10 m
        /// footprint (yaw 0) is <paramref name="relief"/>: relief = tan(degrees) × (16 |cos φ| + 10 |sin φ|).
        /// </summary>
        private static HeightField Plane(float degrees, float relief)
        {
            var g = math.tan(math.radians(degrees));
            var alpha = math.atan2(10f, 16f);
            var phi = alpha + math.acos(relief / g / math.sqrt(16f * 16f + 10f * 10f));
            var dir = new float2(math.cos(phi), math.sin(phi));
            return Field((x, z) => Floor + g * math.dot(new float2(x, z) - At, dir));
        }

        [Test]
        public void SixDegrees_With1Point2mRelief_IsValid_WithTheFloorAtTheHighestSample()
        {
            var field = Plane(6f, 1.2f);
            var r = Check(field);
            Assert.AreEqual(SkiPlacementIssue.None, r.Issue);
            Assert.AreEqual(1.2f, r.FloorAltitude - r.MinGroundAltitude, 0.01f);
            var highest = float.MinValue;
            foreach (var corner in r.Outline)
            {
                highest = math.max(highest, field.AltitudeAt(corner.x, corner.y));
            }

            Assert.AreEqual(highest, r.FloorAltitude, 1e-3f, "a plane is highest at a corner, which is a sample");
        }

        [Test]
        public void EightDegrees_With2Point4mRelief_IsTooUneven()
        {
            var r = Check(Plane(8f, 2.4f));
            Assert.AreEqual(SkiPlacementIssue.TooUneven, r.Issue);
            Assert.AreEqual(2.4f, r.FloorAltitude - r.MinGroundAltitude, 0.01f);
        }

        [Test]
        public void TwelveDegrees_IsTooSteep_BeforeTooUneven()
        {
            var r = Check(Field((x, z) => Floor + z * math.tan(math.radians(12f))));
            Assert.AreEqual(SkiPlacementIssue.TooSteep, r.Issue);
            Assert.Greater(r.FloorAltitude - r.MinGroundAltitude, 2f, "also too uneven; too steep is reported first");
        }

        [Test]
        public void OverlappingABuiltGarden_IsSpaceTaken()
        {
            var garden = SkiGardenPlacement.Footprint(At + new float2(12f, 0f), 0f);
            Assert.AreEqual(SkiPlacementIssue.SpaceTaken, Check(Field((x, z) => Floor), built: new[] { garden }).Issue);
            // The school spans x 292 … 308; a garden from 308 to 328 only touches it.
            var touching = SkiGardenPlacement.Footprint(At + new float2(18f, 0f), 0f);
            Assert.AreEqual(SkiPlacementIssue.None, Check(Field((x, z) => Floor), built: new[] { touching }).Issue);
        }

        [Test]
        public void OffTheMap_IsOutsideTheMap()
        {
            Assert.AreEqual(SkiPlacementIssue.OutsideMap, Check(Field((x, z) => Floor), at: new float2(300f, 596f)).Issue);
        }

        [Test]
        public void TwoCalls_GiveEqualResults()
        {
            var field = Field((x, z) => Floor + z * 0.05f + 0.3f * math.sin(x / 9f));
            var trees = new TreeGridIndex(new[] { At, At + new float2(3f, -4f), At + new float2(30f, 0f) });
            var built = new List<BuildingFootprint> { SkiGardenPlacement.Footprint(At + new float2(40f, 0f), 10f) };
            var a = Check(field, yaw: 25f, built: built, trees: trees);
            var b = Check(field, yaw: 25f, built: built, trees: trees);
            Assert.AreEqual(a.Issue, b.Issue);
            Assert.AreEqual(a.FloorAltitude, b.FloorAltitude);
            Assert.AreEqual(a.MinGroundAltitude, b.MinGroundAltitude);
            CollectionAssert.AreEqual(a.Outline, b.Outline);
            CollectionAssert.AreEqual(new[] { 0, 1 }, a.Trees);
            CollectionAssert.AreEqual(a.Trees, b.Trees);
        }
    }
}
