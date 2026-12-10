using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain.Editing;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Lifts
{
    /// <summary>Tow line stations levelled instead of refused (game-play-lift-station-levelling task 2.1).</summary>
    public sealed class TowStationLevellingTests
    {
        /// <summary>A slope along +Z made of pieces: from each start z on, the given steepness.</summary>
        internal static SyntheticTowTerrain Pieces(params (float FromZ, float Degrees)[] pieces) =>
            new SyntheticTowTerrain((x, z) =>
            {
                var h = 1500f;
                for (var i = 0; i < pieces.Length; i++)
                {
                    var from = i == 0 ? 0f : pieces[i].FromZ;
                    var to = i + 1 < pieces.Length ? pieces[i + 1].FromZ : float.MaxValue;
                    var run = math.clamp(z, from, to) - from;
                    h += run * math.tan(math.radians(pieces[i].Degrees));
                }

                return h;
            });

        private static string Describe(TowLinePlan plan) => string.Join(", ", plan.Issues);

        [Test]
        public void BaseOn20Degrees_IsValidWithALevelling()
        {
            var terrain = Pieces((0f, 20f), (Base.y + 25f, 15f));
            var plan = Solve(terrain, TopFor(300f, 15f));
            Assert.IsTrue(plan.IsValid, Describe(plan));
            Assert.AreEqual(1, plan.Levellings.Count);
            var level = plan.Levellings[0];
            Assert.Less(level.Area.Centre.y, Base.y, "the base apron lies behind the station, away from the line");
            Assert.AreEqual(level.FlatHeight, plan.BaseAltitude, 1e-2f, "the station stands on the levelled height");
            Assert.LessOrEqual(level.DeepestChange, 8f);
        }

        [Test]
        public void BaseOn6Degrees_GetsNoLevelling()
        {
            var plan = Solve(SyntheticTowTerrain.Slope(6f), TopFor(300f, 6f));
            Assert.IsTrue(plan.IsValid, Describe(plan));
            CollectionAssert.IsEmpty(plan.Levellings);
        }

        [Test]
        public void BaseOnACliff_DeeperThan8m_IsTooSteepToLevel()
        {
            var terrain = Pieces((0f, 48f), (Base.y + 20f, 15f));
            var plan = Solve(terrain, TopFor(300f, 15f));
            Assert.IsTrue(plan.Issues.Any(i => i.Kind == TowLineIssueKind.BaseTooSteepToLevel), Describe(plan));
            CollectionAssert.IsEmpty(plan.Levellings);
        }

        [Test]
        public void LevellingOverABuiltLift_IsRefusedWithItsReason()
        {
            var terrain = Pieces((0f, 20f), (Base.y + 25f, 15f));
            var lifts = new OrientedRect[] { new OrientedRect(Base + new float2(-15f, 0f), new float2(0f, 1f), 30f, 2f) };
            var site = new LevellingSite { Lifts = new Rects(lifts) };
            var plan = TowLineSolver.Solve(new TowLineRequest(TowLiftCatalogue.Button, Base, TopFor(300f, 15f)), terrain, new Rects(new OrientedRect[0]), site);
            var issue = plan.Issues.Single(i => i.Kind == TowLineIssueKind.Levelling);
            Assert.AreEqual((float)LevellingIssue.LiftInTheWay, issue.Actual);
            Assert.AreEqual(0f, issue.Limit, "the base station");
        }

        [Test]
        public void A34DegreeStep_StillFails_WithBothStationsLevelled()
        {
            var top = TopFor(300f, 15f);
            var terrain = Pieces((0f, 20f), (Base.y + 25f, 15f), (Base.y + 100f, 34f), (Base.y + 120f, 15f), (top.y - 20f, 20f));
            var plan = Solve(terrain, new float2(top.x, top.y - 20f));
            Assert.AreEqual(2, plan.Levellings.Count, Describe(plan));
            var issue = plan.Issues.Single(i => i.Kind == TowLineIssueKind.TooSteep);
            Assert.AreEqual(34f, issue.Actual, 1f);
        }

        private sealed class Rects : ILiftOccupancy
        {
            public Rects(OrientedRect[] rects) => All = rects;

            private OrientedRect[] All { get; }

            public System.Collections.Generic.IReadOnlyList<OrientedRect> Occupied => All;
        }
    }
}
