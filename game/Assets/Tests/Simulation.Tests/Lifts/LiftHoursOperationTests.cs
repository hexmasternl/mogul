using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Maintenance;
using Mogul.Tests.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// lift-opening-hours "Lifts run only when open or emptying" and "Lifts open at opening time", and the operation
    /// scenarios of every lift type (game-play-lift-opening-hours task 2.1, design D2).
    /// </summary>
    public sealed class LiftHoursOperationTests
    {
        public static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        public static long At(long day, double hour) => VisitorSystem.At(day, hour);

        /// <summary>Steps <paramref name="session"/> until the clock reaches <paramref name="gameSeconds"/>.</summary>
        public static void RunUntil(GameSession session, long gameSeconds)
        {
            while (session.Calendar.GameSeconds < gameSeconds)
            {
                session.Step();
            }
        }

        /// <summary>
        /// Moves a new session's clock from 08:00 to 10:00 the same day, inside the lift hours, for tests of lifts running
        /// in the session (a new game starts at 08:00, before the lifts open).
        /// </summary>
        public static void InsideLiftHours(GameSession session) =>
            session.Calendar.Set(VisitorSystem.At(VisitorSystem.DayOf(session.Calendar.GameSeconds), 10.0));

        /// <summary>A quiet maintenance world without breakdowns, the clock at <paramref name="hour"/> on the test day.</summary>
        public static GameSession SessionAt(double hour)
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0.0;
            session.Calendar.Set(At(Day, hour));
            return session;
        }

        private static MaintainedLift Drive(GameSession session, int liftId)
        {
            session.Maintenance.State.Sync(session.Lifts);
            return session.Maintenance.ConditionOf(liftId).Lift;
        }

        /// <summary>The lift stands still until 08:30 the next morning and then starts smoothly.</summary>
        private static void AssertStillUntilNextOpening(GameSession session, int liftId)
        {
            var drive = Drive(session, liftId);
            for (var i = 0; i < 20; i++)
            {
                session.Step();
                Assert.IsFalse(drive.IsCableMoving, "it never moves after being built outside the hours");
            }

            RunUntil(session, At(Day + 1, 8.49));
            Assert.IsFalse(drive.IsDriveOn, "still stopped shortly before 08:30");
            Assert.IsFalse(drive.IsCableMoving);
            Assert.AreEqual(LiftOperatingState.ClosedForHours, session.OperatingStateOf(liftId));

            RunUntil(session, At(Day + 1, 8.5) + 30);
            Assert.IsTrue(drive.IsDriveOn, "it starts at 08:30");
            Assert.IsTrue(drive.IsCableMoving, "and speeds up smoothly");
            Assert.AreEqual(LiftOperatingState.Open, session.OperatingStateOf(liftId));
        }

        [Test]
        public void Night_AStoppedTBar_StandsStill_WithoutRunningCostOrWear()
        {
            var session = SessionAt(17.0);
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            var drive = Drive(session, lift.Id);
            RunUntil(session, At(Day, 17.6));
            Assert.IsFalse(drive.IsDriveOn, "nobody on it: it stopped at closing");

            RunUntil(session, At(Day + 1, 7.0 + 59.0 / 60.0));
            var condition = session.Maintenance.ConditionOf(lift.Id).Percent;
            var balance = session.Ledger.BalanceTaler;
            Assert.IsFalse(drive.IsCableMoving, "still at 07:59");
            Assert.AreEqual(0.0, session.RunningCostPerHourTaler(new StructureRef(StructureKind.Lift, lift.Id)), "no running cost");

            RunUntil(session, At(Day + 1, 8.25));
            Assert.IsFalse(drive.IsCableMoving, "still at 08:15");
            Assert.AreEqual(condition, session.Maintenance.ConditionOf(lift.Id).Percent, "no wear");
            Assert.AreEqual(balance, session.Ledger.BalanceTaler, "nothing was charged for it");
        }

        [Test]
        public void BuiltInTheEvening_AChairlift_StaysStoppedUntil0830()
        {
            var session = SessionAt(19.0);
            var lift = MaintenanceTestWorld.Chair(session, new float2(1200f, 400f));
            AssertStillUntilNextOpening(session, lift.Id);
        }

        [Test]
        public void MorningOpening_WorkingLiftsStart_TheBrokenOneStaysStopped()
        {
            var session = SessionAt(8.0);
            var a = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            var b = MaintenanceTestWorld.Chair(session, new float2(1200f, 400f));
            var broken = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(800f, 400f), 600f);
            session.Step();
            Assert.IsTrue(session.Maintenance.BreakDown(broken.Id), "breaks down while the hours keep it stopped");

            RunUntil(session, At(Day, 8.5) - 2);
            Assert.IsFalse(Drive(session, a.Id).IsDriveOn, "closed at 08:29");
            Assert.IsFalse(Drive(session, b.Id).IsDriveOn, "closed at 08:29");

            RunUntil(session, At(Day, 8.5) + 2);
            Assert.IsTrue(Drive(session, a.Id).IsDriveOn, "the T-bar starts at 08:30");
            Assert.IsTrue(Drive(session, b.Id).IsDriveOn, "the chairlift starts at 08:30");
            Assert.IsFalse(Drive(session, broken.Id).IsDriveOn, "the broken-down lift stays stopped");
            Assert.AreEqual(LiftOperatingState.Fault, session.OperatingStateOf(broken.Id));
        }

        [Test]
        public void TowLift_BuiltAfterClosing_StandsStillUntil0830()
        {
            var session = SessionAt(18.0);
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            AssertStillUntilNextOpening(session, lift.Id);
        }

        [Test]
        public void FixedGripChair_SetUpBeforeOpening_StartsAt0830()
        {
            var session = SessionAt(8.0 + 10.0 / 60.0);
            var lift = MaintenanceTestWorld.Chair(session, new float2(1200f, 400f));
            var drive = Drive(session, lift.Id);
            session.Step();
            Assert.IsFalse(drive.IsCableMoving, "stands still at 08:10");
            RunUntil(session, At(Day, 8.49));
            Assert.IsFalse(drive.IsCableMoving, "until 08:30");
            RunUntil(session, At(Day, 8.5) + 30);
            Assert.IsTrue(drive.IsDriveOn && drive.IsCableMoving, "then it starts smoothly");
        }

        [Test]
        public void Detachable_SetUpAfterClosing_StandsStillUntil0830()
        {
            var session = SessionAt(20.0);
            var lift = MaintenanceTestWorld.Detachable(session, new float2(1200f, 400f));
            AssertStillUntilNextOpening(session, lift.Id);
        }

        [Test]
        public void Gondola_BuiltAfterClosing_StandsStillUntil0830()
        {
            var session = SessionAt(18.5);
            var lift = GondolaMaintenanceTests.Gondola(session, new float2(1200f, 400f));
            AssertStillUntilNextOpening(session, lift.Id);
        }

        [Test]
        public void CableCar_BuiltAtNight_StaysStillUntil0830()
        {
            var session = CableCarBuildTests.Session();
            session.Maintenance.BreakdownScale = 0.0;
            session.Calendar.Set(At(Day, 22.0));
            var result = CableCarBuildTests.Build(session);
            Assert.IsTrue(result.Built);
            AssertStillUntilNextOpening(session, session.Lifts.CableCars[0].Id);
        }
    }
}
