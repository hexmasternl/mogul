using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>Line frame, poles and heights on synthetic terrain (tow lift task 2.2).</summary>
    public sealed class TowLineSolverTests
    {
        public static readonly float2 Base = new float2(500f, 200f);

        /// <summary>The top position for a line of <paramref name="length"/> metres (3D) up an even slope rising along +Z.</summary>
        public static float2 TopFor(float length, float slopeDegrees) =>
            Base + new float2(0f, length * math.cos(math.radians(slopeDegrees)));

        public static TowLinePlan Solve(SyntheticTowTerrain terrain, float2 top, TowLiftType? type = null) =>
            TowLineSolver.Solve(new TowLineRequest(type ?? TowLiftCatalogue.Button, Base, top), terrain);

        [Test]
        public void EvenSlope_300m_GetsNinePoles30mApart_AtAbout6m()
        {
            var plan = Solve(SyntheticTowTerrain.Slope(15f), TopFor(300f, 15f));
            Assert.IsTrue(plan.IsValid, string.Join(", ", plan.Issues));
            Assert.AreEqual(300f, plan.Length, 0.5f);
            Assert.AreEqual(9, plan.Poles.Length);
            var spacing3d = 30f;
            for (var i = 0; i < plan.Poles.Length; i++)
            {
                var expected = (i + 1) * plan.HorizontalLength / 10f;
                Assert.AreEqual(expected, plan.Poles[i].DistanceAlong, 1e-3f, $"pole {i}");
                Assert.AreEqual(6f, plan.Poles[i].Height, 0.51f, $"pole {i} height");
            }

            Assert.AreEqual(spacing3d, plan.Length / 10f, 0.1f);
            Assert.GreaterOrEqual(plan.MinClearance, 3.5f);
            Assert.LessOrEqual(plan.MaxClearance, 8f);
        }

        [Test]
        public void ShortLine_50m_GetsOnePoleInTheMiddle()
        {
            var plan = Solve(SyntheticTowTerrain.Slope(15f), TopFor(50f, 15f));
            Assert.IsTrue(plan.IsValid, string.Join(", ", plan.Issues));
            Assert.AreEqual(1, plan.Poles.Length);
            Assert.AreEqual(plan.HorizontalLength / 2f, plan.Poles[0].DistanceAlong, 1e-3f);
        }

        [Test]
        public void Hump_GetsAnInsertedPole_AndKeepsTheCableClear()
        {
            // A rounded hump in the middle of the third 30 m span: no pole heights over that span keep the cable
            // 3.5–8 m above both the hump and the slope beside it, so a pole goes on the hump. (Any hump that needs
            // an extra pole under the spec's figures also breaks the 30° or 5° downhill check on its flanks, so the
            // plan as a whole is not asserted valid; see tasks.md 2.2.)
            var even = Solve(SyntheticTowTerrain.Slope(15f), TopFor(300f, 15f));
            var mid = (even.Poles[1].DistanceAlong + even.Poles[2].DistanceAlong) / 2f;
            var plan = Solve(SyntheticTowTerrain.SlopeWithBump(15f, Base.y + mid, 4.5f, 14f), TopFor(300f, 15f));
            Assert.IsFalse(plan.Issues.Any(i => i.Kind == TowLineIssueKind.CableClearance), string.Join(", ", plan.Issues));
            Assert.AreEqual(10, plan.Poles.Length, "one pole added");
            Assert.IsTrue(plan.Poles.Any(p => math.abs(p.DistanceAlong - mid) < 0.01f), "the added pole stands on the hump");
            Assert.GreaterOrEqual(plan.MinClearance, 3.45f);
            Assert.LessOrEqual(plan.MaxClearance, 8.05f, "the span costs and the 2 m track profile sample different points");
        }

        [Test]
        public void Dip_KeepsTheCableWithin8m()
        {
            var even = Solve(SyntheticTowTerrain.Slope(15f), TopFor(300f, 15f));
            var mid = (even.Poles[3].DistanceAlong + even.Poles[4].DistanceAlong) / 2f;
            var plan = Solve(SyntheticTowTerrain.SlopeWithBump(15f, Base.y + mid, -3f, 14f), TopFor(300f, 15f));
            Assert.IsTrue(plan.IsValid, string.Join(", ", plan.Issues));
            Assert.LessOrEqual(plan.MaxClearance, 8f);
            Assert.GreaterOrEqual(plan.MinClearance, 3.5f);
        }

        [Test]
        public void SharpRidge_IsTooUneven_AndMarkedAtTheRidge()
        {
            var even = Solve(SyntheticTowTerrain.Slope(15f), TopFor(300f, 15f));
            var ridge = even.Poles[4].DistanceAlong + 7f;
            var plan = Solve(SyntheticTowTerrain.SlopeWithBump(15f, Base.y + ridge, 7f, 2.5f), TopFor(300f, 15f));
            Assert.IsFalse(plan.IsValid);
            var issue = plan.Issues.Single(i => i.Kind == TowLineIssueKind.CableClearance);
            Assert.AreEqual(ridge, issue.DistanceAlong, 4f, "marked at the ridge");
        }

        [Test]
        public void SameStations_GiveTheSamePlan()
        {
            var terrain = SyntheticTowTerrain.SlopeWithBump(15f, Base.y + 120f, 3f, 12f);
            var a = Solve(terrain, TopFor(400f, 15f));
            var b = Solve(terrain, TopFor(400f, 15f));
            CollectionAssert.AreEqual(a.Poles, b.Poles);
            CollectionAssert.AreEqual(a.Issues, b.Issues);
            Assert.AreEqual(a.Length, b.Length);
            Assert.AreEqual(a.LoopLength, b.LoopLength);
        }

        [Test]
        public void Frame_PutsTheUpSideToTheRight_AndStationsFaceAlongTheLine()
        {
            var plan = TowLineSolver.Solve(new TowLineRequest(TowLiftCatalogue.Button, Base, Base + new float2(150f, 150f)),
                new SyntheticTowTerrain((x, z) => 1500f + (x + z) * 0.2f));
            Assert.AreEqual(45f, plan.YawDegrees, 1e-3f, "base looks north-east, up the line");
            Assert.AreEqual(new float2(math.SQRT2 / 2f, -math.SQRT2 / 2f).x, plan.Frame.Right.x, 1e-4f);
            Assert.AreEqual(-math.SQRT2 / 2f, plan.Frame.Right.y, 1e-4f, "right of north-east is south-east");
        }
    }
}
