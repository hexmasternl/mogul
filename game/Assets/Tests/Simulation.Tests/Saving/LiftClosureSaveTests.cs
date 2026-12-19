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
    /// <summary>lift-closures "Closures are saved" (game-play-close-lift task 3.1, format 44).</summary>
    public sealed class LiftClosureSaveTests
    {
        private static GameSession RoundTrip(GameSession session, Mogul.Simulation.Terrain.HeightField field, MapCover cover)
        {
            var restored = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), field, cover);
            restored.Maintenance.BreakdownScale = 0.0;
            return restored;
        }

        [Test]
        public void RoundTrip_AStoppedClosedTBar_IsClosedAndStandingStill()
        {
            var session = LiftHoursOperationTests.SessionAt(11.0);
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            session.Step();
            Assert.IsTrue(session.CloseLift(lift.Id));
            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(LiftHoursOperationTests.Day, 11.1));

            var snapshot = SaveFormat.FromJson(SaveFormat.ToJson(session.Capture()));
            CollectionAssert.AreEqual(new[] { lift.Id }, snapshot.ClosedLifts);
            var restored = GameSession.Restore(snapshot, MaintenanceTestWorld.ValleyAndSlope(), new MapCover());
            restored.InPlayArea = _ => true;
            Assert.IsTrue(restored.IsClosedByPlayer(lift.Id));
            restored.Step();
            var back = restored.Lifts.TowLifts[0];
            Assert.IsFalse(back.State.Running, "standing still");
            Assert.AreEqual(LiftOperatingState.ClosedByPlayer, restored.OperatingStateOf(back.Id));
        }

        [Test]
        public void RoundTrip_AClosedLiftWindingDown_KeepsWindingDown()
        {
            var session = LiftClosureTests.BusyTBar(out var tow);
            Assert.IsTrue(session.CloseLift(tow.Id));
            session.Step();
            Assert.Greater(session.RidersOn(tow.Id), 0);

            var restored = RoundTrip(session, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.IsTrue(restored.IsClosedByPlayer(tow.Id));
            Assert.AreEqual(LiftOperatingState.ClosingByPlayer, restored.OperatingStateOf(tow.Id));
            Assert.IsTrue(restored.Visitors.IsLiftClosed(tow.Id), "its queue stays closed");
            var back = restored.Lifts.TowLifts[0];
            var steps = 0;
            while (restored.RidersOn(tow.Id) > 0 && steps++ < 20000)
            {
                Assert.IsTrue(back.State.Running, "it runs on for its riders");
                Assert.AreEqual(0, LiftClosureTests.Queued(restored, tow.Id));
                restored.Step();
            }

            restored.Step();
            Assert.IsFalse(back.State.Running, "then it stops");
            Assert.AreEqual(LiftOperatingState.ClosedByPlayer, restored.OperatingStateOf(tow.Id));
        }

        [Test]
        public void OlderSave_LoadsWithNoLiftClosed_AndUnknownIdsAreDropped()
        {
            var session = LiftHoursOperationTests.SessionAt(11.0);
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            Assert.IsTrue(session.CloseLift(lift.Id));

            var snapshot = SaveFormat.FromJson(SaveFormat.ToJson(session.Capture()));
            snapshot.ClosedLifts = null; // as an older save (format 43 and before) has it
            var restored = GameSession.Restore(snapshot, MaintenanceTestWorld.ValleyAndSlope(), new MapCover());
            Assert.AreEqual(0, restored.ClosedLifts.Count, "no lift closed");

            snapshot.ClosedLifts = new System.Collections.Generic.List<int> { lift.Id, 999 };
            restored = GameSession.Restore(snapshot, MaintenanceTestWorld.ValleyAndSlope(), new MapCover());
            CollectionAssert.AreEqual(new[] { lift.Id }, restored.ClosedLifts, "the unknown id is dropped");
        }
    }
}
