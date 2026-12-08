using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Lifts
{
    /// <summary>Building tow lifts through the session (task 3.3).</summary>
    public sealed class BuildTowLiftCommandTests
    {
        private static GameSession Session(out SyntheticTowTerrain terrain)
        {
            terrain = SyntheticTowTerrain.Slope(15f)
                .WithTree(Base + new float2(0.5f, 120f))
                .WithTree(Base + new float2(10f, 120f))
                .WithTree(Base + new float2(-2f, 200f));
            return new GameSession(terrain, terrain.RemovedTrees);
        }

        [Test]
        public void ValidCommand_AddsOneLift_AndClearsTheCorridorTrees()
        {
            var session = Session(out var terrain);
            var cleared = new List<int[]>();
            session.TreesCleared += cleared.Add;
            var result = new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, Base, TopFor(300f, 15f)).Execute(session);
            Assert.IsTrue(result.Built, string.Join(", ", result.Plan.Issues));
            Assert.AreEqual(1, session.Lifts.TowLifts.Count);
            Assert.AreSame(result.Lift, session.Lifts.TowLifts[0]);
            Assert.AreEqual(1, cleared.Count);
            CollectionAssert.AreEqual(new[] { 0, 2 }, cleared[0]);
            CollectionAssert.AreEquivalent(new[] { 0, 2 }, terrain.RemovedTrees, "the terrain no longer has those trees");
            Assert.IsTrue(result.Lift.State.Running, "a built lift starts running");
        }

        [Test]
        public void InvalidCommand_ChangesNothing()
        {
            var session = Session(out var terrain);
            var cleared = 0;
            session.TreesCleared += _ => cleared++;
            var result = new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, Base, TopFor(620f, 15f)).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(TowLineIssueKind.TooLong, result.Plan.Issues[0].Kind);
            Assert.IsEmpty(session.Lifts.TowLifts);
            Assert.IsEmpty(session.Lifts.Occupied);
            Assert.AreEqual(0, cleared);
            Assert.IsEmpty(terrain.RemovedTrees);
        }

        [Test]
        public void SecondLiftCrossingTheFirst_IsRefused()
        {
            var session = Session(out _);
            Assert.IsTrue(new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, Base, TopFor(300f, 15f)).Execute(session).Built);
            var crossing = new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, Base + new float2(-60f, 100f), Base + new float2(60f, 220f)).Execute(session);
            Assert.IsFalse(crossing.Built);
            Assert.IsTrue(crossing.Plan.Issues.Any(i => i.Kind == TowLineIssueKind.OtherLift));
            Assert.AreEqual(1, session.Lifts.TowLifts.Count);

            session.DebugInvent(Mogul.Simulation.Research.ResearchCatalogue.TBarLiftId); // the T-bar needs research (game-play-research-panel)
            var beside = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, Base + new float2(40f, 0f), TopFor(400f, 15f) + new float2(40f, 0f)).Execute(session);
            Assert.IsTrue(beside.Built, string.Join(", ", beside.Plan.Issues));
            Assert.AreEqual(2, session.Lifts.TowLifts.Count);
            Assert.AreNotEqual(session.Lifts.TowLifts[0].Id, session.Lifts.TowLifts[1].Id);
        }

        [Test]
        public void Session_AdvancesBuiltLiftsInFixedSteps()
        {
            var session = Session(out _);
            var lift = new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, Base, TopFor(300f, 15f)).Execute(session).Lift;
            Assert.AreEqual(0, session.Advance(0.05));
            Assert.AreEqual(1, session.Advance(0.05));
            session.Advance(10.0);
            Assert.AreEqual(101, session.Clock.Steps);
            Assert.AreEqual(2.5f, lift.State.Speed, 1e-4f);
            Assert.Greater(lift.State.CableOffset, 0.0);
        }
    }
}
