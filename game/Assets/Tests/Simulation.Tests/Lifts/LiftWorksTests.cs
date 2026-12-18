using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Maintenance;
using Mogul.Tests.Saving;
using Mogul.Tests.Slopes;
using Mogul.Tests.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>lift-works spec (game-play-lift-upgrades tasks 4.1–4.3, design §3).</summary>
    public sealed class LiftWorksTests
    {
        private static void RunGameSeconds(GameSession session, long seconds)
        {
            var until = session.Calendar.GameSeconds + seconds;
            while (session.Calendar.GameSeconds < until)
            {
                session.Step();
            }
        }

        private static void RunUntil(GameSession session, long gameSecondsOfDay)
        {
            var day = LiftWorksJob.SecondsPerDay;
            var now = session.Calendar.GameSeconds;
            var target = now - now % day + gameSecondsOfDay;
            if (target <= now)
            {
                target += day;
            }

            RunGameSeconds(session, target - now);
        }

        /// <summary>A quiet test world with a T-bar and the clock at <paramref name="hour"/> of the first day.</summary>
        private static GameSession TBarAt(double hour, out TowLift lift)
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0.0;
            lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            var now = session.Calendar.GameSeconds;
            var target = now - now % LiftWorksJob.SecondsPerDay + (long)(hour * 3600);
            if (target < now)
            {
                target += LiftWorksJob.SecondsPerDay;
            }

            session.Calendar.Set(target);
            return session;
        }

        // --- 4.1 Starting works --------------------------------------------------------------------------------------

        [Test]
        public void RidersFinishTheirRide_ThenTheLiftStops()
        {
            var session = SaveTestWorld.Rich(out _, out _);
            session.SetOpenToPublic(true);
            SlopeSaveTests.AddTwoSlopes(session);
            session.Calendar.Set(VisitorSystem.At(VisitorSim.DayOf(2027, 1, 12), 10.0));
            session.Maintenance.BreakdownScale = 0.0;
            VisitorSaveTests.AddVisitors(session);
            var world = session.VisitorWorld;
            var tow = session.Lifts.TowLifts[0];
            for (var g = 0; g < 8; g++)
            {
                var group = session.Visitors.Spawn(world, VisitorKind.DayVisitor, world.ParkingLots[0], 4, 1, session.Calendar.GameSeconds);
                foreach (var id in group.Members)
                {
                    session.Visitors.Registry.Find(id).Skill = VisitorSkill.Intermediate;
                    // With a pass for today: at 15 game seconds per simulation second the pass office serves 32 buyers
                    // too slowly (in motion time) for a queue to build at the base (game-play-game-speeds).
                    session.Visitors.Registry.Find(id).PassUntilDay = VisitorSystem.DayOf(session.Calendar.GameSeconds);
                    session.Visitors.DropAt(world, id, world.Network.LiftBase(tow.Id), session.Calendar.GameSeconds);
                }
            }

            int Queued() => session.Visitors.Queues.TryGetValue(tow.Id, out var q) ? q.Count : 0;
            for (var i = 0; i < 6000 && (session.RidersOn(tow.Id) < 4 || Queued() < 4); i++)
            {
                session.Step();
            }

            Assert.GreaterOrEqual(session.RidersOn(tow.Id), 4, "riders on the line");
            Assert.GreaterOrEqual(Queued(), 4, "a queue at the base");

            session.DebugInvent(LiftUpgradeCatalogue.StrongerDriveNode);
            Assert.IsTrue(session.StartUpgradeWorks(tow.Id, LiftUpgradeCatalogue.StrongerDriveId));

            Assert.AreEqual(0, Queued(), "the queue empties at once");
            Assert.AreEqual(LiftWorksPhase.Emptying, session.LiftWorks.Find(tow.Id).Phase);
            Assert.IsTrue(tow.State.Running, "the lift runs on for its riders");
            var riders = session.RidersOn(tow.Id);
            var steps = 0;
            while (session.RidersOn(tow.Id) > 0 && steps++ < 20000)
            {
                Assert.LessOrEqual(session.RidersOn(tow.Id), riders, "nobody boards");
                riders = session.RidersOn(tow.Id);
                Assert.AreEqual(0, Queued(), "nobody queues");
                session.Step();
            }

            Assert.AreEqual(0, session.RidersOn(tow.Id), "every rider reached the top");
            session.Step();
            Assert.IsFalse(tow.State.Running, "then the lift stops");
            Assert.AreEqual(LiftWorksPhase.Working, session.LiftWorks.Find(tow.Id).Phase);
            Assert.AreEqual(LiftUpgradeCatalogue.Get(LiftUpgradeCatalogue.StrongerDriveId).WorkDays * LiftWorksJob.SecondsPerDay,
                session.LiftWorks.Find(tow.Id).SecondsLeft, 120, "the work time counts from the stop");
        }

        [Test]
        public void StoppedLift_WorkTimeCountsAtOnce()
        {
            var session = TBarAt(22.0, out var lift);
            lift.Stop();
            Assert.IsTrue(session.StartUpgradeWorks(lift.Id, LiftUpgradeCatalogue.HeavyDutySheavesId));
            var job = session.LiftWorks.Find(lift.Id);
            Assert.AreEqual(LiftWorksPhase.Working, job.Phase);
            var start = session.Calendar.GameSeconds;

            RunGameSeconds(session, 3600);

            Assert.AreEqual(LiftWorksJob.SecondsPerDay - (session.Calendar.GameSeconds - start), job.SecondsLeft, "counted in game time, also at night");
        }

        [Test]
        public void EmptyRunningLift_StopsAtOnce_AndOneJobPerLift()
        {
            var session = TBarAt(11.0, out var lift);
            Assert.IsTrue(session.StartUpgradeWorks(lift.Id, LiftUpgradeCatalogue.HeavyDutySheavesId));
            Assert.AreEqual(LiftWorksPhase.Working, session.LiftWorks.Find(lift.Id).Phase);
            Assert.IsFalse(lift.State.Running);
            Assert.IsFalse(session.StartUpgradeWorks(lift.Id, LiftUpgradeCatalogue.ExtraCarriersId), "at most one works job");
            Assert.IsTrue(session.Visitors.IsLiftClosed(lift.Id), "its queue is closed");
        }

        [Test]
        public void DaysLeft_RoundUp()
        {
            var job = new LiftWorksJob(1, LiftWorksKind.Upgrade, LiftUpgradeCatalogue.StrongerDriveId, 3 * LiftWorksJob.SecondsPerDay);
            job.GetType().GetProperty(nameof(LiftWorksJob.SecondsLeft)).SetValue(job, (long)(1.5 * LiftWorksJob.SecondsPerDay));
            Assert.AreEqual(2, job.DaysLeft);
        }

        // --- 4.2 Nothing runs during works ---------------------------------------------------------------------------

        [Test]
        public void NoRunningCost_AndNoWear_ForAWholeHour()
        {
            var session = TBarAt(10.0, out var lift);
            var liftRef = new StructureRef(StructureKind.Lift, lift.Id);
            Assert.Greater(session.RunningCostPerHourTaler(liftRef), 0.0);
            lift.Stop();
            var others = session.RunningCostPerHourTaler();
            lift.Start();
            Assert.IsTrue(session.StartUpgradeWorks(lift.Id, LiftUpgradeCatalogue.StrongerDriveId));
            var condition = session.Maintenance.ConditionOf(lift.Id).Percent;

            RunGameSeconds(session, 3600);

            Assert.AreEqual(0.0, session.RunningCostPerHourTaler(liftRef));
            Assert.AreEqual(others, session.RunningCostPerHourTaler(), 1e-9);
            Assert.AreEqual(condition, session.Maintenance.ConditionOf(lift.Id).Percent, "no wear");
            Assert.AreEqual(LiftStatus.Running, session.Maintenance.ConditionOf(lift.Id).Status, "no breakdown");
            Assert.IsFalse(lift.State.Running);
        }

        [Test]
        public void AClaimedMechanic_GoesBack()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0;
            session.Maintenance.WearScale = 0;
            var garage = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot).Id;
            var lift = MaintenanceTestWorld.Chair(session, new float2(1200f, 400f));
            var mechanic = new HireMechanicCommand(garage).Execute(session);
            session.Maintenance.SetCondition(lift.Id, 70.0);
            session.Maintenance.FindWorkForIdleMechanics();
            Assert.AreEqual(lift.Id, mechanic.ClaimedLiftId);

            Assert.AreEqual(1, session.Maintenance.CancelJobsFor(lift.Id));

            Assert.AreEqual(0, mechanic.ClaimedLiftId);
            Assert.AreEqual(0, session.Maintenance.ConditionOf(lift.Id).ClaimedBy);
            Assert.AreEqual(MechanicActivity.Returning, mechanic.Activity);
        }

        // --- 4.3 Reopening -------------------------------------------------------------------------------------------

        [Test]
        public void ReopensOnItsOwn_InsideOpeningHours()
        {
            var session = TBarAt(11.0, out var lift);
            var reopened = -1;
            session.LiftReopened += id => reopened = id;
            Assert.IsTrue(session.StartUpgradeWorks(lift.Id, LiftUpgradeCatalogue.HeavyDutySheavesId)); // 1 day

            RunGameSeconds(session, LiftWorksJob.SecondsPerDay - 600);
            Assert.IsTrue(session.LiftWorks.IsUnderWorks(lift.Id), "still under works shortly before 11:00 the next day");
            RunGameSeconds(session, 1200);

            Assert.IsFalse(session.LiftWorks.HasWorks(lift.Id));
            Assert.IsTrue(lift.State.Running, "the lift runs again");
            Assert.IsTrue(session.LiftUpgrades.IsFitted(lift.Id, LiftUpgradeCatalogue.HeavyDutySheavesId));
            Assert.AreEqual(0.75, lift.Modifiers.WearFactor, 1e-12, "with the upgrade");
            Assert.IsFalse(session.Visitors.IsLiftClosed(lift.Id), "its queue reopens");
            Assert.AreEqual(lift.Id, reopened, "the notification is raised");
        }

        [Test]
        public void FinishesAtNight_OpensAtTheNextOpeningTime()
        {
            var session = TBarAt(22.0, out var lift);
            var reopened = 0;
            session.LiftReopened += _ => reopened++;
            Assert.IsTrue(session.StartUpgradeWorks(lift.Id, LiftUpgradeCatalogue.HeavyDutySheavesId));

            RunGameSeconds(session, LiftWorksJob.SecondsPerDay + 600); // 22:10 the next day
            Assert.AreEqual(LiftWorksPhase.Reopening, session.LiftWorks.Find(lift.Id).Phase);
            Assert.IsFalse(lift.State.Running, "it stays stopped");
            Assert.IsTrue(session.LiftUpgrades.IsFitted(lift.Id, LiftUpgradeCatalogue.HeavyDutySheavesId), "the upgrade took effect");
            Assert.AreEqual(0, reopened);

            RunUntil(session, (long)(8.0 * 3600));
            Assert.IsFalse(lift.State.Running, "still stopped at 8:00");
            RunUntil(session, (long)(8.5 * 3600) + 60);

            Assert.IsTrue(lift.State.Running, "then it runs");
            Assert.IsFalse(session.LiftWorks.HasWorks(lift.Id));
            Assert.AreEqual(1, reopened);
        }

        [Test]
        public void FinishesInTheLateAfternoon_RunsAndClosesAt1730LikeAnyLift()
        {
            var session = TBarAt(17.0, out var lift);
            Assert.IsTrue(session.StartUpgradeWorks(lift.Id, LiftUpgradeCatalogue.HeavyDutySheavesId)); // 1 day

            RunGameSeconds(session, LiftWorksJob.SecondsPerDay + 60); // 17:01 the next day
            Assert.IsFalse(session.LiftWorks.HasWorks(lift.Id), "reopened at 17:00");
            Assert.IsTrue(lift.State.Running, "it runs");
            Assert.IsFalse(session.Visitors.IsLiftClosed(lift.Id), "its queue reopens");

            RunUntil(session, (long)(17.5 * 3600) + 30);
            Assert.IsFalse(lift.State.Running, "nobody at it: it stops at 17:30 as any other lift");
        }

        [Test]
        public void FinishesAfterClosing_WithNobodyWaiting_DoesNotRestartLate()
        {
            var session = TBarAt(19.0, out var lift);
            Assert.IsTrue(session.StartUpgradeWorks(lift.Id, LiftUpgradeCatalogue.HeavyDutySheavesId));
            RunGameSeconds(session, LiftWorksJob.SecondsPerDay + 60);

            Assert.AreEqual(LiftWorksPhase.Reopening, session.LiftWorks.Find(lift.Id).Phase, "it waits for the next opening");
            Assert.IsFalse(lift.State.Running);
        }

        [Test]
        public void ExtraCarriers_FinishWithTheNewHangers()
        {
            var session = TBarAt(11.0, out var lift);
            var before = lift.CarrierCount;
            var rebuilt = -1;
            session.LiftRebuilt += id => rebuilt = id;
            Assert.IsTrue(session.StartUpgradeWorks(lift.Id, LiftUpgradeCatalogue.ExtraCarriersId)); // 2 days

            RunGameSeconds(session, 2 * LiftWorksJob.SecondsPerDay + 600);

            Assert.Greater(lift.CarrierCount, before);
            Assert.AreEqual(lift.Id, rebuilt);
            Assert.IsTrue(lift.State.Running);
        }
    }
}
