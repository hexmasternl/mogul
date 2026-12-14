using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The chairlift build commands (game-play-chairlift-build-and-lift-picker 3.4) on the gondola test world.</summary>
    public sealed class ChairLiftBuildCommandTests
    {
        private static float2 At(float along) => GondolaTestWorld.At(along);

        private static readonly float[] DoubleTowers = { 40f, 250f, 450f, 650f, 860f };

        private static readonly float[] DetachableTowers = { 40f, 300f, 550f, 800f, 1060f };

        private static GameSession Session() => GondolaTestWorld.Session(t => t.WithTree(At(450f) + new float2(0f, 20f)));

        [Test]
        public void ValidDouble_IsBuiltChargedAndRunning_WithItsCorridorOccupied()
        {
            var session = Session();
            var built = 0;
            session.ChairLiftBuilt += _ => built++;
            var balance = session.BalanceTaler;
            var occupiedBefore = session.Lifts.Occupied.Count;
            var result = new BuildChairLiftCommand(ChairLiftCatalogue.DoubleId, GondolaTestWorld.Base, At(900f), DoubleTowers).Execute(session);
            Assert.IsTrue(result.Built, string.Join(", ", result.Plan.Issues));
            Assert.AreEqual(balance - result.Quote.TotalTaler, session.BalanceTaler, "charged");
            Assert.AreEqual(1, result.Quote.Trees, "one tree in the corridor");
            Assert.AreEqual(1, result.Plan.ClearedTrees.Length);
            var lift = session.Lifts.FindChairLift(result.LiftId);
            Assert.IsNotNull(lift);
            Assert.IsTrue(lift.State.Running, "it starts");
            Assert.AreEqual(DoubleTowers.Length, lift.Line.Towers.Count);
            Assert.AreEqual(occupiedBefore + 3, session.Lifts.Occupied.Count, "stations and corridor are occupied");
            Assert.AreEqual(1, built);

            // Another line across its corridor is refused.
            var crossing = session.PlanChairLine(ChairLineSpec.From(ChairLiftCatalogue.Double), GondolaTestWorld.Base + new float2(-300f, 400f),
                GondolaTestWorld.Base + new float2(300f, 500f), new[] { 40f, 250f, 450f, 570f });
            Assert.IsTrue(crossing.Issues.Any(i => i.Kind == GondolaIssueKind.OtherLift));
        }

        [Test]
        public void ValidDetachable_IsBuilt()
        {
            var session = Session();
            session.DebugInvent("research.lifts.detachable-quad");
            var result = new BuildDetachableLiftCommand(DetachableLiftCatalogue.QuadId, GondolaTestWorld.Base, At(1100f), DetachableTowers).Execute(session);
            Assert.IsTrue(result.Built, string.Join(", ", result.Plan.Issues) + " " + result.Affordability.Kind);
            Assert.IsTrue(session.Lifts.FindDetachableLift(result.LiftId).State.Running);
        }

        [Test]
        public void LockedType_IsRefused_AndNothingChanges()
        {
            var session = Session();
            var balance = session.BalanceTaler;
            var result = new BuildChairLiftCommand(ChairLiftCatalogue.QuadId, GondolaTestWorld.Base, At(900f), DoubleTowers).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(AffordabilityKind.Locked, result.Affordability.Kind);
            AssertUnchanged(session, balance);
        }

        [Test]
        public void InvalidLine_IsRefused_AndNothingChanges()
        {
            var session = Session();
            var balance = session.BalanceTaler;
            var result = new BuildChairLiftCommand(ChairLiftCatalogue.DoubleId, GondolaTestWorld.Base, At(900f), new[] { 450f }).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.IsFalse(result.Plan.IsValid);
            AssertUnchanged(session, balance);
        }

        [Test]
        public void Unaffordable_IsRefused_AndNothingChanges()
        {
            var session = Session();
            session.Ledger.Set(1_000);
            var result = new BuildChairLiftCommand(ChairLiftCatalogue.DoubleId, GondolaTestWorld.Base, At(900f), DoubleTowers).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.IsFalse(result.Affordability.IsOk);
            AssertUnchanged(session, 1_000);
        }

        [Test]
        public void ABuiltChairlift_CountsAsALiftBuilt_ForTheFirstLiftMilestone()
        {
            // game-play-chairlift-build-and-lift-picker 5.1: chairlift builds count like tow, gondola and cable car builds.
            var session = Session();
            Assert.IsFalse(session.Milestones.IsCompleted(Mogul.Simulation.Milestones.MilestoneCatalogue.FirstLiftId));
            var result = new BuildChairLiftCommand(ChairLiftCatalogue.DoubleId, GondolaTestWorld.Base, At(900f), DoubleTowers).Execute(session);
            Assert.IsTrue(result.Built);
            Assert.IsTrue(session.Milestones.IsCompleted(Mogul.Simulation.Milestones.MilestoneCatalogue.FirstLiftId));
        }

        [Test]
        public void BuiltChairlifts_JoinTheVisitorNetwork_AndRunInTheSession()
        {
            // game-play-chairlift-build-and-lift-picker 6.1: visitors route to a built chairlift through its lift ends,
            // and the session steps it like the sandbox chairlifts the riding tests use.
            var session = Session();
            LiftHoursOperationTests.InsideLiftHours(session); // a new game starts at 08:00, before the lifts open
            session.DebugInvent("research.lifts.detachable-quad");
            var chair = new BuildChairLiftCommand(ChairLiftCatalogue.DoubleId, GondolaTestWorld.Base, At(900f), DoubleTowers).Execute(session);
            var detachable = new BuildDetachableLiftCommand(DetachableLiftCatalogue.QuadId, GondolaTestWorld.Base + new float2(400f, 0f),
                GondolaTestWorld.Base + new float2(400f, 1100f), DetachableTowers).Execute(session);
            Assert.IsTrue(chair.Built && detachable.Built, string.Join(", ", detachable.Plan.Issues));
            var ends = session.LiftEnds();
            Assert.IsTrue(ends.Any(e => e.LiftId == chair.LiftId), "the Double has lift ends");
            Assert.IsTrue(ends.Any(e => e.LiftId == detachable.LiftId), "the Detachable Quad has lift ends");
            var lift = session.Lifts.FindChairLift(chair.LiftId);
            var before = lift.State.CableOffset;
            for (var i = 0; i < 50; i++)
            {
                session.Step();
            }

            Assert.AreNotEqual(before, lift.State.CableOffset, "the cable runs");
        }

        private static void AssertUnchanged(GameSession session, long balance)
        {
            Assert.AreEqual(balance, session.BalanceTaler);
            Assert.AreEqual(0, session.Lifts.ChairLifts.Count + session.Lifts.DetachableLifts.Count);
            Assert.AreEqual(0, session.Lifts.Occupied.Count);
        }
    }
}
