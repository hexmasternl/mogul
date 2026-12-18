using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Lifts;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Saving
{
    /// <summary>lift-opening-hours "Emptying lifts are saved" (game-play-lift-opening-hours task 2.4, format 41).</summary>
    public sealed class LiftHoursSaveTests
    {
        private static long Day => LiftHoursOperationTests.Day;

        [Test]
        public void RoundTripWhileEmptying_TheLiftRunsOn_BoardsItsQueue_AndStopsWhenEmpty()
        {
            var session = LiftHoursClosingTests.BusyTBar(15.5, out var tow, out var baseField, out var cover);
            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day, 17.5));
            session.Step();
            Assert.AreEqual(LiftOperatingState.Emptying, session.OperatingStateOf(tow.Id), "emptying after closing");
            Assert.Greater(session.VisitorsAtLift(tow.Id), 0);

            var snapshot = SaveFormat.FromJson(SaveFormat.ToJson(session.Capture()));
            CollectionAssert.AreEqual(new[] { tow.Id }, snapshot.EmptyingLifts);
            var restored = GameSession.Restore(snapshot, baseField, cover);
            restored.Maintenance.BreakdownScale = 0.0;

            Assert.IsTrue(restored.IsEmptying(tow.Id), "still emptying after the load");
            var back = restored.Lifts.TowLifts[0];
            restored.Step();
            Assert.IsTrue(back.State.Running, "it runs on");
            var steps = 0;
            while (restored.VisitorsAtLift(tow.Id) > 0 && steps++ < 40000)
            {
                Assert.IsTrue(back.State.Running, "it runs until its queue and line are empty");
                restored.Step();
            }

            Assert.AreEqual(0, restored.VisitorsAtLift(tow.Id), "it boarded its queue and carried them up");
            restored.Step();
            Assert.IsFalse(back.State.Running, "then it stops");
            Assert.AreEqual(LiftOperatingState.ClosedForHours, restored.OperatingStateOf(tow.Id));
        }

        [Test]
        public void OlderSaveWithoutTheFlag_LoadedAtNight_IdleLiftsStop()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0.0;
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            session.Calendar.Set(VisitorSystem.At(Day, 22.0));
            Assert.IsTrue(lift.State.Running, "running as lifts did all day before the lift hours");

            var snapshot = SaveFormat.FromJson(SaveFormat.ToJson(session.Capture()));
            snapshot.EmptyingLifts = null; // as an older save (format 39 and before) has it
            var restored = GameSession.Restore(snapshot, MaintenanceTestWorld.ValleyAndSlope(), new MapCover());
            restored.InPlayArea = _ => true;
            var back = restored.Lifts.TowLifts[0];
            Assert.AreEqual(0, restored.EmptyingLifts.Count, "no lift emptying");

            restored.Step();

            Assert.IsFalse(back.State.Running, "an idle lift stops at night");
            Assert.AreEqual(LiftOperatingState.ClosedForHours, restored.OperatingStateOf(back.Id));
            LiftHoursOperationTests.RunUntil(restored, VisitorSystem.At(Day + 1, 8.5) + 30);
            Assert.IsTrue(back.State.Running, "and runs from 08:30");
        }
    }
}
