using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services
{
    /// <summary>The ski-school-placement spec for the garden, on synthetic height fields (assets-ski-school task 1.3).</summary>
    public sealed class SkiGardenPlacementTests
    {
        private const float Floor = 1200f;
        private static readonly float2 At = new float2(300f, 300f);

        private static HeightField Field(System.Func<float, float, float> altitude) => ServiceBuildingPlacementTests.Field(altitude);

        /// <summary>A plane rising <paramref name="gradient"/> along Z.</summary>
        private static HeightField Slope(float gradient) => Field((x, z) => Floor + z * gradient);

        private static SkiGardenPlacementResult Check(HeightField field, float2? at = null, float yaw = 0f,
            IReadOnlyList<BuildingFootprint> built = null, TreeGridIndex trees = null) =>
            SkiGardenPlacement.Evaluate(field, at ?? At, yaw, built, trees);

        [Test]
        public void FlatGround_IsValid()
        {
            var r = Check(Field((x, z) => Floor));
            Assert.AreEqual(SkiPlacementIssue.None, r.Issue);
            Assert.IsTrue(r.IsValid);
            Assert.AreEqual(0f, r.MaxGradient, 1e-5f);
        }

        [TestCase(0.12f, 0f)]
        [TestCase(0.16f, 45f)]
        [TestCase(0.20f, 90f)]
        [TestCase(0.20f, 195f)]
        public void GentleSlopes_Of12To20Percent_AreValid(float gradient, float yaw)
        {
            var r = Check(Slope(gradient), yaw: yaw);
            Assert.AreEqual(SkiPlacementIssue.None, r.Issue);
            Assert.AreEqual(gradient, r.MaxGradient, 1e-3f);
        }

        [Test]
        public void APatchOf35Percent_UnderPartOfTheGarden_IsTooSteep()
        {
            // Flat up to z = 310, then 35 % upward: the top 10 m of the garden (z 280 … 320) stand on it.
            var r = Check(Field((x, z) => Floor + math.max(0f, z - 310f) * 0.35f));
            Assert.AreEqual(SkiPlacementIssue.TooSteep, r.Issue);
            Assert.AreEqual(0.35f, r.MaxGradient, 1e-3f);
        }

        [Test]
        public void ThirtyPercent_IsStillValid()
        {
            Assert.AreEqual(SkiPlacementIssue.None, Check(Slope(0.30f)).Issue);
        }

        [Test]
        public void ACornerOffTheMap_IsOutsideTheMap_BeforeTooSteep()
        {
            var r = Check(Slope(0.5f), at: new float2(8f, 300f));
            Assert.AreEqual(SkiPlacementIssue.OutsideMap, r.Issue);
            Assert.AreEqual(4, r.Outline.Length);
            Assert.AreEqual(0, r.Netting.Length);
        }

        [Test]
        public void OverlappingABuiltSchool_IsSpaceTaken_ButTooSteepComesFirst()
        {
            var school = new BuildingFootprint(At + new float2(5f, 12f), 30f, SkiSchoolCatalogue.SchoolItem.FootprintM);
            Assert.AreEqual(SkiPlacementIssue.SpaceTaken, Check(Field((x, z) => Floor), built: new[] { school }).Issue);
            Assert.AreEqual(SkiPlacementIssue.TooSteep, Check(Slope(0.4f), built: new[] { school }).Issue);
        }

        [Test]
        public void ASchoolTouchingAtAnEdge_IsValid()
        {
            // The garden spans x 290 … 310; the school (16 m wide) from 310 to 326.
            var school = new BuildingFootprint(At + new float2(18f, 0f), 0f, SkiSchoolCatalogue.SchoolItem.FootprintM);
            Assert.AreEqual(SkiPlacementIssue.None, Check(Field((x, z) => Floor), built: new[] { school }).Issue);
        }

        [Test]
        public void TheTreesInside_AreCounted_AndNoOthers()
        {
            var trees = new TreeGridIndex(new[]
            {
                At, At + new float2(9f, 19f), At + new float2(-9.5f, -19.5f), // inside
                At + new float2(10.5f, 0f), At + new float2(0f, 20.5f), // just outside
            });
            var r = Check(Field((x, z) => Floor), trees: trees);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, r.Trees);
        }

        [Test]
        public void TheNettingAndConveyor_LieOnTheGround()
        {
            var field = Field((x, z) => Floor + z * 0.18f + 0.8f * math.sin(x / 7f) * math.cos(z / 5f));
            var r = Check(field, yaw: 20f);
            Assert.AreEqual(60, r.Netting.Length, "every 2 m around 120 m of outline");
            foreach (var p in r.Netting)
            {
                Assert.AreEqual(field.AltitudeAt(p.x, p.z), p.y, 1e-4f);
            }

            Assert.AreEqual(16, r.ConveyorGround.Length, "30 m sampled every 2 m");
            Assert.AreEqual(30f, math.distance(r.ConveyorBottom.xz, r.ConveyorTop.xz), 1e-3f);
            for (var k = 0; k < r.ConveyorGround.Length; k++)
            {
                var g = r.ConveyorGround[k];
                Assert.AreEqual(field.AltitudeAt(g.x, g.z), g.y, 1e-4f);
                var belt = r.BeltAltitude(k / (float)(r.ConveyorGround.Length - 1));
                Assert.GreaterOrEqual(belt, g.y - SkiGardenPlacement.MaxConveyorCutM - 1e-3f, "the belt never cuts more than 0.1 m in");
            }
        }

        [Test]
        public void TwoCalls_GiveEqualResults()
        {
            var field = Field((x, z) => Floor + z * 0.15f + 0.5f * math.sin(x / 9f));
            var trees = new TreeGridIndex(new[] { At, At + new float2(3f, -4f) });
            var built = new List<BuildingFootprint> { new BuildingFootprint(At + new float2(40f, 0f), 10f, SkiSchoolCatalogue.SchoolItem.FootprintM) };
            var a = Check(field, yaw: 35f, built: built, trees: trees);
            var b = Check(field, yaw: 35f, built: built, trees: trees);
            Assert.AreEqual(a.Issue, b.Issue);
            Assert.AreEqual(a.MaxGradient, b.MaxGradient);
            CollectionAssert.AreEqual(a.Outline, b.Outline);
            CollectionAssert.AreEqual(a.Netting, b.Netting);
            CollectionAssert.AreEqual(a.ConveyorGround, b.ConveyorGround);
            Assert.AreEqual(a.ConveyorBottom, b.ConveyorBottom);
            Assert.AreEqual(a.ConveyorTop, b.ConveyorTop);
            CollectionAssert.AreEqual(a.Trees, b.Trees);
        }
    }
}
