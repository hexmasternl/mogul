using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using Mogul.Tests.Slopes;
using Mogul.Tests.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// lift-opening-hours "Run until empty after closing" and lift-riding "After closing" (game-play-lift-opening-hours
    /// task 2.2, design D2).
    /// </summary>
    public sealed class LiftHoursClosingTests
    {
        private static long Day => LiftHoursOperationTests.Day;

        /// <summary>
        /// The save test world with two slopes and 32 intermediate visitors with a pass dropped at the T-bar's base at
        /// <paramref name="hour"/>, stepped until at least four ride and four queue.
        /// </summary>
        public static GameSession BusyTBar(double hour, out TowLift tow) => BusyTBar(hour, out tow, out _, out _);

        public static GameSession BusyTBar(double hour, out TowLift tow, out Mogul.Simulation.Terrain.HeightField baseField,
            out Mogul.Simulation.Terrain.Generation.MapCover cover)
        {
            var session = SaveTestWorld.Rich(out baseField, out cover);
            session.SetOpenToPublic(true);
            SlopeSaveTests.AddTwoSlopes(session);
            session.Calendar.Set(VisitorSystem.At(Day, hour));
            session.Maintenance.BreakdownScale = 0.0;
            VisitorSaveTests.AddVisitors(session);
            var world = session.VisitorWorld;
            tow = session.Lifts.TowLifts[0];
            for (var g = 0; g < 8; g++)
            {
                var group = session.Visitors.Spawn(world, VisitorKind.DayVisitor, world.ParkingLots[0], 4, 1, session.Calendar.GameSeconds);
                foreach (var id in group.Members)
                {
                    session.Visitors.Registry.Find(id).Skill = VisitorSkill.Intermediate;
                    session.Visitors.Registry.Find(id).PassUntilDay = VisitorSystem.DayOf(session.Calendar.GameSeconds);
                    session.Visitors.DropAt(world, id, world.Network.LiftBase(tow.Id), session.Calendar.GameSeconds);
                }
            }

            for (var i = 0; i < 6000 && (session.RidersOn(tow.Id) < 4 || Queued(session, tow.Id) < 4); i++)
            {
                session.Step();
            }

            Assert.GreaterOrEqual(session.RidersOn(tow.Id), 4, "riders on the line");
            Assert.GreaterOrEqual(Queued(session, tow.Id), 4, "a queue at the base");
            return session;
        }

        public static int Queued(GameSession session, int liftId) =>
            session.Visitors.Queues.TryGetValue(liftId, out var q) ? q.Count : 0;

        [Test]
        public void Emptying_TheTBarRunsUntilItsQueueAndLineAreEmpty_ThenStops()
        {
            var session = BusyTBar(15.5, out var tow);
            Assert.Less(session.Calendar.GameSeconds, VisitorSystem.At(Day, 17.5), "set up before closing");
            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day, 17.5));
            session.Step();

            Assert.Greater(session.VisitorsAtLift(tow.Id), 0, "visitors queued or riding at closing");
            Assert.AreEqual(LiftOperatingState.Emptying, session.OperatingStateOf(tow.Id));
            Assert.IsTrue(tow.State.Running, "it keeps running for them");

            var queued = Queued(session, tow.Id);
            var steps = 0;
            while (session.VisitorsAtLift(tow.Id) > 0 && steps++ < 40000)
            {
                Assert.IsTrue(tow.State.Running, "it runs while visitors wait or ride");
                Assert.LessOrEqual(Queued(session, tow.Id), queued, "nobody joins the queue after closing");
                queued = Queued(session, tow.Id);
                session.Step();
            }

            Assert.AreEqual(0, session.VisitorsAtLift(tow.Id), "the queue boarded and every rider got off at the top");
            session.Step();
            Assert.IsFalse(tow.State.Running, "then the T-bar stops");
            Assert.AreEqual(LiftOperatingState.ClosedForHours, session.OperatingStateOf(tow.Id));
            Assert.IsFalse(session.IsEmptying(tow.Id));
            foreach (var v in session.Visitors.Registry.All)
            {
                Assert.IsFalse(v.State == VisitorState.Riding && v.LiftId == tow.Id, "nobody is left on its line");
            }
        }

        /// <summary>What a mechanic finishing a repair does (MaintenanceSystem.FinishWork): 100 %, Running, started.</summary>
        public static void Repair(GameSession session, int liftId)
        {
            var c = session.Maintenance.ConditionOf(liftId);
            session.Maintenance.SetCondition(liftId, 100.0);
            typeof(LiftCondition).GetProperty(nameof(LiftCondition.Status)).SetValue(c, LiftStatus.Running);
            c.Lift.Start();
        }

        [Test]
        public void LateRestart_RepairedWithRidersWaiting_CarriesThemAndStops()
        {
            var session = BusyTBar(15.5, out var tow);
            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day, 17.0 + 10.0 / 60.0));
            Assert.Greater(session.VisitorsAtLift(tow.Id), 0, "visitors queued or riding at 17:10");
            Assert.IsTrue(session.Maintenance.BreakDown(tow.Id));
            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day, 18.0));
            Assert.IsFalse(tow.State.Running);
            Assert.AreEqual(LiftOperatingState.Fault, session.OperatingStateOf(tow.Id));
            Assert.AreEqual(LiftQueueStats.Stopped, session.Visitors.QueueStats.WaitOf(tow.Id), "a broken lift reads Stopped, not Closed");
            var waiting = session.VisitorsAtLift(tow.Id);
            Assert.Greater(waiting, 0, "visitors still wait for it or sit on its line at 18:00");

            Repair(session, tow.Id);
            session.Step();

            Assert.AreEqual(LiftOperatingState.Emptying, session.OperatingStateOf(tow.Id), "it restarts late for them");
            Assert.IsTrue(tow.State.Running);
            var steps = 0;
            while (session.VisitorsAtLift(tow.Id) > 0 && steps++ < 40000)
            {
                Assert.IsTrue(tow.State.Running, "it runs until it is empty");
                session.Step();
            }

            Assert.AreEqual(0, session.VisitorsAtLift(tow.Id), "it carried them");
            session.Step();
            Assert.IsFalse(tow.State.Running, "then it stops");
            Assert.AreEqual(LiftOperatingState.ClosedForHours, session.OperatingStateOf(tow.Id));
        }

        [Test]
        public void LateRestart_RepairedWithNobodyWaiting_StaysStoppedUntil0830()
        {
            var session = LiftHoursOperationTests.SessionAt(17.0);
            var lift = Mogul.Tests.Maintenance.MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new Unity.Mathematics.float2(400f, 400f), 600f);
            session.Step();
            Assert.IsTrue(session.Maintenance.BreakDown(lift.Id));
            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day, 18.0));

            Repair(session, lift.Id);
            for (var i = 0; i < 20; i++)
            {
                session.Step();
                Assert.IsFalse(lift.State.Running, "it does not restart after closing for nobody");
            }

            Assert.AreEqual(LiftOperatingState.ClosedForHours, session.OperatingStateOf(lift.Id));
            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day + 1, 8.5) + 30);
            Assert.IsTrue(lift.State.Running, "it runs from 08:30 the next morning");
        }

        [Test]
        public void AlreadyEmpty_StopsAtOnceAtClosing()
        {
            var session = LiftHoursOperationTests.SessionAt(17.4);
            var lift = Mogul.Tests.Maintenance.MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new Unity.Mathematics.float2(400f, 400f), 600f);
            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day, 17.5) - 5);
            Assert.IsTrue(lift.State.Running, "open until 17:30");

            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day, 17.5));

            Assert.IsFalse(lift.State.Running, "the step reaching 17:30 stops it with its normal smooth stop");
            Assert.Greater(lift.State.Speed, 0f, "slowing down smoothly, not jumping to a standstill");
            Assert.AreEqual(LiftOperatingState.ClosedForHours, session.OperatingStateOf(lift.Id));
        }
    }
}
