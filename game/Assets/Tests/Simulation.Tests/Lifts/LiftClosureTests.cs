using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Maintenance;
using Mogul.Tests.Saving;
using Mogul.Tests.Slopes;
using Mogul.Tests.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>lift-closures spec: the player closes and opens a lift (game-play-close-lift tasks 1.1–1.5).</summary>
    public sealed class LiftClosureTests
    {
        private static readonly long Day = LiftHoursOperationTests.Day;

        private static long At(long day, double hour) => VisitorSystem.At(day, hour);

        /// <summary>A quiet world with a T-bar at <paramref name="hour"/> of the test day.</summary>
        private static GameSession TBarAt(double hour, out TowLift lift)
        {
            var session = LiftHoursOperationTests.SessionAt(hour);
            lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            session.Step();
            return session;
        }

        /// <summary>
        /// A save-test resort at 10:00 with 32 visitors sent to its T-bar, stepped until at least
        /// <paramref name="riders"/> ride it and <paramref name="queued"/> wait in its queue.
        /// </summary>
        public static GameSession BusyTBar(out TowLift tow, int riders = 4, int queued = 4)
        {
            var session = SaveTestWorld.Rich(out _, out _);
            session.SetOpenToPublic(true);
            SlopeSaveTests.AddTwoSlopes(session);
            session.Calendar.Set(At(Day, 10.0));
            session.Maintenance.BreakdownScale = 0.0;
            VisitorSaveTests.AddVisitors(session);
            var world = session.VisitorWorld;
            tow = session.Lifts.TowLifts[0];
            for (var g = 0; g < 8; g++)
            {
                var group = session.Visitors.Spawn(world, VisitorKind.DayVisitor, world.ParkingLots[0], 4, 1, session.Calendar.GameSeconds);
                foreach (var id in group.Members)
                {
                    var v = session.Visitors.Registry.Find(id);
                    v.Skill = VisitorSkill.Intermediate;
                    v.PassUntilDay = VisitorSystem.DayOf(session.Calendar.GameSeconds);
                    session.Visitors.DropAt(world, id, world.Network.LiftBase(tow.Id), session.Calendar.GameSeconds);
                }
            }

            for (var i = 0; i < 6000 && (session.RidersOn(tow.Id) < riders || Queued(session, tow.Id) < queued); i++)
            {
                session.Step();
            }

            Assert.GreaterOrEqual(session.RidersOn(tow.Id), riders, "riders on the line");
            Assert.GreaterOrEqual(Queued(session, tow.Id), queued, "a queue at the base");
            return session;
        }

        public static int Queued(GameSession session, int liftId) =>
            session.Visitors.Queues.TryGetValue(liftId, out var q) ? q.Count : 0;

        // --- 1.1 The player closes and opens a lift ------------------------------------------------------------------

        [Test]
        public void NewLift_IsNotClosed()
        {
            var session = TBarAt(10.0, out var lift);
            Assert.IsFalse(session.IsClosedByPlayer(lift.Id));
            Assert.AreEqual(LiftOperatingState.Open, session.OperatingStateOf(lift.Id));
            Assert.IsFalse(session.OpenLift(lift.Id), "nothing to open");
            Assert.IsFalse(session.CloseLift(999), "an unknown lift");
        }

        [Test]
        public void ClosedRunningLift_WithRiders_ReadsClosing()
        {
            var session = BusyTBar(out var tow);
            Assert.IsTrue(session.CloseLift(tow.Id));
            Assert.IsTrue(session.IsClosedByPlayer(tow.Id));
            Assert.IsFalse(session.CloseLift(tow.Id), "already closed");
            Assert.AreEqual(LiftOperatingState.ClosingByPlayer, session.OperatingStateOf(tow.Id));
        }

        [Test]
        public void ClosedLift_WithoutRiders_ReadsClosed()
        {
            var session = TBarAt(10.0, out var lift);
            Assert.IsTrue(session.CloseLift(lift.Id));
            Assert.AreEqual(LiftOperatingState.ClosedByPlayer, session.OperatingStateOf(lift.Id));
        }

        [Test]
        public void BrokenDownClosedLift_ReadsFault()
        {
            var session = TBarAt(10.0, out var lift);
            Assert.IsTrue(session.Maintenance.BreakDown(lift.Id));
            Assert.IsTrue(session.CloseLift(lift.Id), "closing a broken-down lift is allowed");
            Assert.AreEqual(LiftOperatingState.Fault, session.OperatingStateOf(lift.Id));
        }

        [Test]
        public void LiftUnderWorks_CannotBeClosed()
        {
            var session = TBarAt(10.0, out var lift);
            Assert.IsTrue(session.StartUpgradeWorks(lift.Id, LiftUpgradeCatalogue.HeavyDutySheavesId));
            Assert.IsFalse(session.CloseLift(lift.Id));
            Assert.IsFalse(session.IsClosedByPlayer(lift.Id));
        }
    }
}
