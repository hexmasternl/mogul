using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Lifts
{
    /// <summary>The spec scenarios of tow-lift-line: checks, their order, the base-only check and cleared trees (task 2.3).</summary>
    public sealed class TowLineCheckTests
    {
        private sealed class Lifts : ILiftOccupancy
        {
            public Lifts(params TowLinePlan[] plans) => Occupied = plans.SelectMany(p => p.Occupied).ToArray();

            public IReadOnlyList<OrientedRect> Occupied { get; }
        }

        private static string Describe(TowLinePlan plan) => string.Join(", ", plan.Issues);

        [Test]
        public void ValidLine_300mButtonOnAnEven15DegreeSlope_HasNoReasons()
        {
            var plan = Solve(SyntheticTowTerrain.Slope(15f), TopFor(300f, 15f));
            Assert.IsTrue(plan.IsValid, Describe(plan));
            Assert.IsEmpty(plan.Issues);
        }

        [Test]
        public void TooSteep_A34DegreeStep_IsInvalidAndMarkedAtTheStep()
        {
            var plan = Solve(SyntheticTowTerrain.SlopeWithStep(15f, Base.y + 100f, Base.y + 120f, 34f), TopFor(300f, 15f));
            Assert.IsFalse(plan.IsValid);
            var steep = plan.Issues.First(i => i.Kind == TowLineIssueKind.TooSteep);
            Assert.AreEqual(34f, steep.Actual, 1f);
            Assert.AreEqual(30f, steep.Limit);
            Assert.That(steep.DistanceAlong, Is.InRange(95f, 125f), "marked at the step");
        }

        [Test]
        public void TooLong_620mButton_IsInvalid_ButValidAsATBar()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            var top = TopFor(620f, 15f);
            var button = Solve(terrain, top);
            var issue = button.Issues.Single();
            Assert.AreEqual(TowLineIssueKind.TooLong, issue.Kind);
            Assert.AreEqual(620f, issue.Actual, 0.5f);
            Assert.AreEqual(500f, issue.Limit);
            var tbar = Solve(terrain, top, TowLiftCatalogue.TBar);
            Assert.IsTrue(tbar.IsValid, Describe(tbar));
        }

        [Test]
        public void TooShort_40mButton_IsInvalid()
        {
            var plan = Solve(SyntheticTowTerrain.Slope(15f), TopFor(40f, 15f));
            var issue = plan.Issues.Single(i => i.Kind == TowLineIssueKind.TooShort);
            Assert.AreEqual(40f, issue.Actual, 0.5f);
            Assert.AreEqual(50f, issue.Limit);
        }

        [Test]
        public void TopLowerThanBase_IsInvalid_AndThatReasonComesFirst()
        {
            var plan = Solve(SyntheticTowTerrain.Slope(15f), Base - new float2(0f, 150f));
            Assert.IsFalse(plan.IsValid);
            Assert.AreEqual(TowLineIssueKind.NotUphill, plan.Issues[0].Kind, Describe(plan));
        }

        [Test]
        public void BaseOnA20DegreeBank_IsLevelled_AndACliffIsTooSteepToLevel()
        {
            var issues = TowLineSolver.CheckBase(Base, SyntheticTowTerrain.Slope(20f), null, null, out var levelling);
            Assert.IsEmpty(issues, "20 degree ground is levelled (lift-station-levelling)");
            Assert.IsNotNull(levelling);
            Assert.IsEmpty(TowLineSolver.CheckBase(Base, SyntheticTowTerrain.Slope(15f), null, null, out var none), "15 degree ground is fine");
            Assert.IsNull(none, "ground that passes is not levelled");
            Assert.AreEqual(TowLineIssueKind.BaseTooSteepToLevel, TowLineSolver.CheckBase(Base, SyntheticTowTerrain.Slope(60f)).Single().Kind);
        }

        [Test]
        public void TopStationOn18DegreeGround_IsLevelled()
        {
            var top = TopFor(300f, 15f);
            var plan = Solve(SyntheticTowTerrain.SlopeWithStep(15f, top.y - 15f, top.y + 40f, 18f), top);
            Assert.IsFalse(plan.Issues.Any(i => i.Kind == TowLineIssueKind.TopGround || i.Kind == TowLineIssueKind.BaseGround), Describe(plan));
            Assert.AreEqual(1, plan.Levellings.Count, Describe(plan));
            Assert.Greater(plan.Levellings[0].Area.Centre.y, top.y, "the top apron lies beyond the station");
        }

        [Test]
        public void ShackInTheCorridor_IsInvalid_AndTheShackIsMarked()
        {
            var shack = Base + new float2(2f, 150f);
            var plan = Solve(SyntheticTowTerrain.Slope(15f).WithShack(shack), TopFor(300f, 15f));
            var issue = plan.Issues.Single();
            Assert.AreEqual(TowLineIssueKind.Shack, issue.Kind);
            Assert.Less(math.distance(issue.Position, shack), 1f, "marked at the shack");
        }

        [Test]
        public void ShackBesideTheCorridor_IsFine()
        {
            var plan = Solve(SyntheticTowTerrain.Slope(15f).WithShack(Base + new float2(14f, 150f)), TopFor(300f, 15f));
            Assert.IsTrue(plan.IsValid, Describe(plan));
        }

        [Test]
        public void RockInTheCorridor_IsInvalid()
        {
            var plan = Solve(SyntheticTowTerrain.Slope(15f).WithRock(Base + new float2(1f, 100f)), TopFor(300f, 15f));
            Assert.AreEqual(TowLineIssueKind.Rocks, plan.Issues.Single().Kind);
        }

        [Test]
        public void RoadAcrossTheCorridor_IsInvalid()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            terrain.Road.Add(Base + new float2(-100f, 150f));
            terrain.Road.Add(Base + new float2(100f, 150f));
            var plan = Solve(terrain, TopFor(300f, 15f));
            var issue = plan.Issues.Single();
            Assert.AreEqual(TowLineIssueKind.Road, issue.Kind);
            Assert.AreEqual(150f, issue.DistanceAlong, 5f);
        }

        [Test]
        public void CrossingARegisteredLift_IsInvalid()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            var first = Solve(terrain, TopFor(300f, 15f));
            Assert.IsTrue(first.IsValid, Describe(first));
            var crossing = TowLineSolver.Solve(
                new TowLineRequest(TowLiftCatalogue.Button, Base + new float2(-60f, 100f), Base + new float2(60f, 220f)),
                terrain, new Lifts(first));
            Assert.AreEqual(TowLineIssueKind.OtherLift, crossing.Issues.Single().Kind, Describe(crossing));

            var parallel = TowLineSolver.Solve(
                new TowLineRequest(TowLiftCatalogue.Button, Base + new float2(30f, 0f), TopFor(300f, 15f) + new float2(30f, 0f)),
                terrain, new Lifts(first));
            Assert.IsTrue(parallel.IsValid, "a lift 30 m to the side is fine: " + Describe(parallel));
        }

        [Test]
        public void Forest_ClearsOnlyTheTreesInsideTheCorridor()
        {
            var terrain = SyntheticTowTerrain.Slope(15f)
                .WithTree(Base + new float2(0.5f, 120f))   // 0: on the line
                .WithTree(Base + new float2(10f, 120f))    // 1: outside
                .WithTree(Base + new float2(-2.5f, 200f))  // 2: inside, down side
                .WithTree(Base + new float2(-6f, 60f));    // 3: outside
            var plan = Solve(terrain, TopFor(300f, 15f));
            Assert.IsTrue(plan.IsValid, Describe(plan));
            CollectionAssert.AreEqual(new[] { 0, 2 }, plan.ClearedTrees);

            terrain.RemovedTrees.UnionWith(plan.ClearedTrees);
            var again = Solve(terrain, TopFor(300f, 15f));
            Assert.IsEmpty(again.ClearedTrees, "removed trees are gone");
        }

        [Test]
        public void TooLongAndTooSteep_ReportsBoth_TooLongFirst()
        {
            var plan = Solve(SyntheticTowTerrain.SlopeWithStep(15f, Base.y + 200f, Base.y + 220f, 34f), TopFor(620f, 15f));
            Assert.AreEqual(TowLineIssueKind.TooLong, plan.Issues[0].Kind, Describe(plan));
            Assert.IsTrue(plan.Issues.Any(i => i.Kind == TowLineIssueKind.TooSteep));
        }

        [Test]
        public void OutsideTheMap_IsInvalid()
        {
            var plan = Solve(SyntheticTowTerrain.Slope(15f), new float2(500f, 2100f));
            Assert.AreEqual(TowLineIssueKind.OutsideMap, plan.Issues.Single().Kind);
        }
    }
}
