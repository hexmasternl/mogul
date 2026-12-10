using System.Linq;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Saving
{
    /// <summary>A tool-built chairlift survives a save and load with its corridor occupied (game-play-chairlift-build-and-lift-picker 3.5).</summary>
    public sealed class ChairLiftToolSaveTests
    {
        private static readonly float2 Base = new float2(1300f, 300f);
        private static readonly float2 Top = new float2(1300f, 1200f);

        private static GameSession Fresh()
        {
            var session = GameSession.FromMap(SaveTestWorld.BaseField().Clone(), SaveTestWorld.Cover());
            session.InPlayArea = _ => true;
            session.Ledger.Set(100_000_000);
            return session;
        }

        [Test]
        public void ARunningTriple_BuiltWithTheTool_LoadsWithItsCorridorOccupied()
        {
            var session = Fresh();
            Assert.IsTrue(session.DebugInvent("research.lifts.triple-chair"));
            var spec = ChairLineSpec.From(ChairLiftCatalogue.Triple);
            var towers = ChairLineChecker.FillInTowers(spec, Base, Top, new float[0], session.TowTerrain, session.GondolaSite());
            Assert.IsNotNull(towers);
            var result = new BuildChairLiftCommand(ChairLiftCatalogue.TripleId, Base, Top, towers).Execute(session);
            Assert.IsTrue(result.Built, string.Join(", ", result.Plan.Issues) + " " + result.Affordability.Kind);
            var occupied = session.Lifts.Occupied.Count;
            var lift = session.Lifts.FindChairLift(result.LiftId);
            lift.SetTargetSpeed(2.5f);

            var restored = Fresh();
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())));
            var back = restored.Lifts.FindChairLift(result.LiftId);
            Assert.IsNotNull(back);
            Assert.AreEqual(lift.Line.BaseGround, back.Line.BaseGround);
            Assert.AreEqual(lift.Line.TopGround, back.Line.TopGround);
            CollectionAssert.AreEqual(lift.Line.Towers.Select(t => (t.DistanceAlong, t.Height, t.Head)), back.Line.Towers.Select(t => (t.DistanceAlong, t.Height, t.Head)));
            Assert.AreEqual(2.5f, back.State.TargetSpeed);
            Assert.IsTrue(back.State.Running);
            Assert.AreEqual(occupied, restored.Lifts.Occupied.Count, "the corridor is in the occupancy again");

            var crossing = restored.PlanChairLine(ChairLineSpec.From(ChairLiftCatalogue.Double), new float2(1000f, 700f), new float2(1600f, 760f),
                new[] { 40f, 250f, 450f, 560f });
            Assert.IsTrue(crossing.Issues.Any(i => i.Kind == GondolaIssueKind.OtherLift), "a new line through its corridor is blocked");
        }
    }
}
