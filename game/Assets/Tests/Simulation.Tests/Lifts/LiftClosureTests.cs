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

        // --- 1.2 A closed lift stays closed ----------------------------------------------------------------------------

        [Test]
        public void ClosedAt1500_StaysStoppedNextMorning()
        {
            var session = TBarAt(15.0, out var lift);
            Assert.IsTrue(session.CloseLift(lift.Id));
            Assert.IsFalse(session.IsAbleToRun(lift.Id), "a closed lift is not able to run");
            Assert.IsFalse(session.HasFault(lift.Id), "but it has no fault");
            LiftHoursOperationTests.RunUntil(session, At(Day + 1, 8.5) + 60);
            Assert.IsFalse(lift.State.Running, "stays stopped at the morning opening");
            Assert.IsTrue(session.IsClosedByPlayer(lift.Id), "and closed");
            Assert.AreEqual(LiftOperatingState.ClosedByPlayer, session.OperatingStateOf(lift.Id));
        }

        [Test]
        public void ClosedByThePlayer_WorkingLift_StaysStoppedAtOpening()
        {
            var session = TBarAt(8.0, out var lift);
            var other = MaintenanceTestWorld.Chair(session, new float2(1200f, 400f));
            Assert.IsTrue(session.CloseLift(lift.Id));
            LiftHoursOperationTests.RunUntil(session, At(Day, 8.5) + 2);
            Assert.IsTrue(session.Maintenance.ConditionOf(other.Id).Lift.IsDriveOn, "the other lift opens");
            Assert.IsFalse(session.Maintenance.ConditionOf(lift.Id).Lift.IsDriveOn, "the closed one stays stopped");
        }

        [Test]
        public void RepairedWhileClosed_StaysStopped()
        {
            var session = LiftHoursOperationTests.SessionAt(10.0);
            session.Maintenance.WearScale = 0;
            var garage = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot).Id;
            var lift = MaintenanceTestWorld.Chair(session, new float2(1200f, 400f));
            session.Step();
            var mechanic = new Mogul.Simulation.Maintenance.HireMechanicCommand(garage).Execute(session);
            Assert.IsTrue(session.Maintenance.BreakDown(lift.Id));
            Assert.IsTrue(session.CloseLift(lift.Id));
            Assert.AreEqual(lift.Id, mechanic.ClaimedLiftId, "a mechanic still repairs a closed lift");
            var c = session.Maintenance.ConditionOf(lift.Id);
            for (var i = 0; i < 8 * 3600 && c.Status != Mogul.Simulation.Maintenance.LiftStatus.Running; i++)
            {
                session.Step();
            }

            Assert.AreEqual(Mogul.Simulation.Maintenance.LiftStatus.Running, c.Status, "repaired");
            Assert.IsTrue(session.Calendar.GameSeconds < At(Day, 17.0), "within the lift hours");
            session.Step();
            Assert.IsFalse(c.Lift.IsDriveOn, "it stays stopped");
            Assert.IsTrue(session.IsClosedByPlayer(lift.Id), "and closed");
        }
    }
}
