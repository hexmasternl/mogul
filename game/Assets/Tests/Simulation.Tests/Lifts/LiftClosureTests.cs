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

        // --- 1.3 Closing clears the queue, a closing lift winds down -------------------------------------------------

        [Test]
        public void Closing_ClearsTheQueue_RidersFinish_ThenTheTBarStops()
        {
            var session = BusyTBar(out var tow);
            var queued = Queued(session, tow.Id);
            Assert.IsTrue(session.CloseLift(tow.Id));

            Assert.AreEqual(0, Queued(session, tow.Id), $"the {queued} queued visitors leave at once");
            Assert.IsTrue(session.Visitors.IsLiftClosed(tow.Id), "its queue is closed");
            Assert.IsTrue(tow.State.Running, "it runs on for its riders");
            var riders = session.RidersOn(tow.Id);
            var steps = 0;
            while (session.RidersOn(tow.Id) > 0 && steps++ < 20000)
            {
                Assert.LessOrEqual(session.RidersOn(tow.Id), riders, "nobody boards");
                riders = session.RidersOn(tow.Id);
                Assert.AreEqual(0, Queued(session, tow.Id), "nobody joins the queue");
                Assert.AreEqual(LiftOperatingState.ClosingByPlayer, session.OperatingStateOf(tow.Id));
                session.Step();
            }

            Assert.AreEqual(0, session.RidersOn(tow.Id), "every rider got off at the top");
            session.Step();
            Assert.IsFalse(session.Maintenance.ConditionOf(tow.Id).Lift.IsDriveOn, "then it stops");
            Assert.AreEqual(LiftOperatingState.ClosedByPlayer, session.OperatingStateOf(tow.Id));
        }

        [Test]
        public void EmptyChairlift_ClosedWhilePaused_StopsAtOnce()
        {
            var session = LiftHoursOperationTests.SessionAt(10.0);
            var lift = MaintenanceTestWorld.Chair(session, new float2(1200f, 400f));
            session.Step();
            var drive = session.Maintenance.ConditionOf(lift.Id).Lift;
            Assert.IsTrue(drive.IsDriveOn);
            Assert.IsTrue(session.Speed.IsPaused, "the game is paused");

            Assert.IsTrue(session.CloseLift(lift.Id));
            Assert.IsTrue(session.IsClosedByPlayer(lift.Id), "closed before the game is resumed");
            Assert.IsFalse(drive.IsDriveOn, "nobody on it: it stops at once");
            Assert.IsTrue(drive.IsCableMoving, "with its normal smooth stop");
        }

        [Test]
        public void Gondola_WithARiderOnTheDownLeg_RunsOnUntilTheyAreOff()
        {
            var session = LiftHoursOperationTests.SessionAt(10.0);
            var gondola = GondolaMaintenanceTests.Gondola(session, new float2(1200f, 400f));
            session.Step();
            var drive = session.Maintenance.ConditionOf(gondola.Id).Lift;
            var group = session.Visitors.Registry.AddGroup(new VisitorGroup { Kind = VisitorKind.DayVisitor });
            var rider = session.Visitors.Registry.AddMember(group, new Visitor());
            rider.State = VisitorState.Riding;
            rider.LiftId = Mogul.Simulation.Lifts.Gondola.GondolaLegs.Id(gondola.Id, 1, 0); // top to base

            Assert.IsTrue(session.CloseLift(gondola.Id));
            Assert.IsTrue(drive.IsDriveOn, "a rider on the down leg keeps it running");
            Assert.AreEqual(LiftOperatingState.ClosingByPlayer, session.OperatingStateOf(gondola.Id));
            foreach (var leg in Mogul.Simulation.Lifts.Gondola.GondolaLegs.IdsOf(gondola))
            {
                Assert.IsTrue(session.Visitors.IsLiftClosed(leg), "every leg's queue is closed");
            }

            session.Visitors.Registry.RemoveGroup(group.Id);
            session.Step();
            Assert.IsFalse(drive.IsDriveOn, "it stops once nobody is on any leg");
        }

        // --- 1.4 Opening a lift, visitors avoid closed lifts ---------------------------------------------------------

        [Test]
        public void ReopenDuringTheDay_StartsSmoothly_AndItsQueueOpens()
        {
            var session = TBarAt(11.0, out var lift);
            Assert.IsTrue(session.CloseLift(lift.Id));
            LiftHoursOperationTests.RunUntil(session, At(Day, 11.1));
            var drive = session.Maintenance.ConditionOf(lift.Id).Lift;
            Assert.IsFalse(drive.IsCableMoving, "standing still");

            Assert.IsTrue(session.OpenLift(lift.Id));
            Assert.IsFalse(session.IsClosedByPlayer(lift.Id));
            Assert.IsFalse(session.Visitors.IsLiftClosed(lift.Id), "its queue opens");
            session.Step();
            Assert.IsTrue(drive.IsDriveOn, "it starts");
            Assert.AreEqual(LiftOperatingState.Open, session.OperatingStateOf(lift.Id));
        }

        [Test]
        public void ReopenWhileWindingDown_KeepsRunning_AndBoardingResumes()
        {
            var session = BusyTBar(out var tow, riders: 6);
            Assert.IsTrue(session.CloseLift(tow.Id));
            session.Step();
            Assert.Greater(session.RidersOn(tow.Id), 0, "still winding down");

            Assert.IsTrue(session.OpenLift(tow.Id));
            var drive = session.Maintenance.ConditionOf(tow.Id).Lift;
            var boarded = false;
            var riders = session.RidersOn(tow.Id);
            for (var i = 0; i < 3000 && !boarded; i++)
            {
                session.Step();
                Assert.IsTrue(drive.IsDriveOn, "it never stops");
                boarded = session.RidersOn(tow.Id) > riders;
                riders = session.RidersOn(tow.Id);
            }

            Assert.IsTrue(boarded, "boarding resumes");
        }

        [Test]
        public void ReopenAtNight_StaysStoppedUntil0830()
        {
            var session = TBarAt(20.0, out var lift);
            LiftHoursOperationTests.RunUntil(session, At(Day, 20.5));
            Assert.IsTrue(session.CloseLift(lift.Id));
            LiftHoursOperationTests.RunUntil(session, At(Day, 21.0));
            Assert.IsTrue(session.OpenLift(lift.Id));
            var drive = session.Maintenance.ConditionOf(lift.Id).Lift;

            LiftHoursOperationTests.RunUntil(session, At(Day + 1, 8.49));
            Assert.IsFalse(drive.IsDriveOn, "stopped through the night");
            Assert.AreEqual(LiftOperatingState.ClosedForHours, session.OperatingStateOf(lift.Id));
            LiftHoursOperationTests.RunUntil(session, At(Day + 1, 8.5) + 30);
            Assert.IsTrue(drive.IsDriveOn, "it opens at 08:30");
        }

        [Test]
        public void Visitors_AvoidAClosedLift_AndUseItAgainOnceOpened()
        {
            var session = BusyTBar(out var tow);
            Assert.IsTrue(session.CloseLift(tow.Id));
            var riders = session.RidersOn(tow.Id);
            for (var i = 0; i < 1200; i++)
            {
                session.Step();
                Assert.AreEqual(0, Queued(session, tow.Id), "nobody joins a closed lift's queue");
                Assert.LessOrEqual(session.RidersOn(tow.Id), riders, "nobody boards it");
                riders = session.RidersOn(tow.Id);
            }

            // Dropped at its base, visitors choose it again from their next decision once it is open.
            Assert.IsTrue(session.OpenLift(tow.Id));
            var world = session.VisitorWorld;
            var group = session.Visitors.Spawn(world, VisitorKind.DayVisitor, world.ParkingLots[0], 4, 1, session.Calendar.GameSeconds);
            foreach (var id in group.Members)
            {
                var v = session.Visitors.Registry.Find(id);
                v.Skill = VisitorSkill.Intermediate;
                v.PassUntilDay = VisitorSystem.DayOf(session.Calendar.GameSeconds);
                session.Visitors.DropAt(world, id, world.Network.LiftBase(tow.Id), session.Calendar.GameSeconds);
            }

            var used = false;
            for (var i = 0; i < 3000 && !used; i++)
            {
                session.Step();
                used = Queued(session, tow.Id) > 0 || session.RidersOn(tow.Id) > 0;
            }

            Assert.IsTrue(used, "the opened lift is used again");
        }

        // --- 2.1 Closed wait ----------------------------------------------------------------------------------------

        [Test]
        public void ClosedByThePlayer_WaitReadsClosed_WindingDownAndStopped_AndAddsNoPeak()
        {
            var session = BusyTBar(out var tow);
            var stats = session.Visitors.QueueStats;
            Assert.IsTrue(session.CloseLift(tow.Id));
            session.Step();
            var peak = stats.PeakOf(tow.Id);
            Assert.Greater(session.RidersOn(tow.Id), 0, "still winding down");
            Assert.AreEqual(LiftQueueStats.Closed, stats.WaitOf(tow.Id), "Closed while winding down");

            var steps = 0;
            while ((session.RidersOn(tow.Id) > 0 || tow.State.Running) && steps++ < 20000)
            {
                session.Step();
                Assert.AreEqual(LiftQueueStats.Closed, stats.WaitOf(tow.Id));
            }

            LiftHoursOperationTests.RunUntil(session, session.Calendar.GameSeconds + 600);
            Assert.AreEqual(LiftQueueStats.Closed, stats.WaitOf(tow.Id), "Closed once stopped");
            Assert.AreEqual(peak, stats.PeakOf(tow.Id), "a Closed wait adds nothing to the peak");
        }

        // --- 1.5 No cost or wear while closed --------------------------------------------------------------------------

        [Test]
        public void AClosedHour_CostsNothing_AndDoesNotWear()
        {
            var session = TBarAt(11.0, out var lift);
            Assert.IsTrue(session.CloseLift(lift.Id));
            LiftHoursOperationTests.RunUntil(session, At(Day, 11.1)); // the smooth stop is over
            var drive = session.Maintenance.ConditionOf(lift.Id).Lift;
            Assert.IsFalse(drive.IsCableMoving);
            var condition = session.Maintenance.ConditionOf(lift.Id).Percent;
            var balance = session.Ledger.BalanceTaler;

            LiftHoursOperationTests.RunUntil(session, At(Day, 12.1));

            Assert.AreEqual(0.0, session.RunningCostPerHourTaler(new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Lift, lift.Id)), "no running cost");
            Assert.AreEqual(condition, session.Maintenance.ConditionOf(lift.Id).Percent, "no wear");
            Assert.AreEqual(balance, session.Ledger.BalanceTaler, "nothing was charged for it");
        }

        [Test]
        public void AClosedLift_StillGetsItsYearlyInspection()
        {
            var session = InspectionTests.World(InspectionTests.At(2027, 3, 1, 10));
            for (var i = 0; i < 6; i++)
            {
                MaintenanceTestWorld.Chair(session, new float2(300f + 250f * i, 300f), 400f);
            }

            var lift = InspectionTests.TBar(session, 1900f);
            Assert.AreEqual(7, lift.Id);
            Assert.IsTrue(session.CloseLift(lift.Id));
            session.Maintenance.SetLastServiced(lift.Id, InspectionTests.At(2027, 10, 1));
            session.Calendar.Set(InspectionTests.At(2027, 10, 8, 6, 59));
            session.Inspections.StreamState = InspectionTests.PassSeed;
            var c = session.Inspections.CertificateOf(lift.Id);

            InspectionTests.RunTo(session, InspectionTests.At(2027, 10, 8, 9));

            Assert.AreEqual(2, c.History.Count, "the yearly inspection falls due and is carried out");
            Assert.IsTrue(c.History[1].Passed);
            Assert.IsFalse(session.Maintenance.ConditionOf(lift.Id).Lift.IsDriveOn, "the pass does not start a closed lift");
            Assert.IsTrue(session.IsClosedByPlayer(lift.Id));
        }
    }
}
