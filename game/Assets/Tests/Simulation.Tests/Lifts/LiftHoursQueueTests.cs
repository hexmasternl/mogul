using System.Collections.Generic;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using Mogul.Tests.Slopes;
using Mogul.Tests.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// lift-opening-hours "Early queueing" and "Queues close at closing time", lift-riding "Before opening"
    /// (game-play-lift-opening-hours task 3.1, design D3).
    /// </summary>
    public sealed class LiftHoursQueueTests
    {
        private static long Day => LiftHoursOperationTests.Day;

        public static GameSession World(double hour)
        {
            var session = SaveTestWorld.Rich(out _, out _);
            session.SetOpenToPublic(true);
            SlopeSaveTests.AddTwoSlopes(session);
            session.Calendar.Set(VisitorSystem.At(Day, hour));
            session.Maintenance.BreakdownScale = 0.0;
            VisitorSaveTests.AddVisitors(session);
            return session;
        }

        /// <summary>One intermediate day visitor with today's pass, put down at lift <paramref name="liftId"/>'s base.</summary>
        public static int DropOne(GameSession session, int liftId)
        {
            var world = session.VisitorWorld;
            var now = session.Calendar.GameSeconds;
            var group = session.Visitors.Spawn(world, VisitorKind.DayVisitor, world.ParkingLots[0], 1, 1, now);
            var id = group.Members[0];
            var v = session.Visitors.Registry.Find(id);
            v.Skill = VisitorSkill.Intermediate;
            v.PassUntilDay = VisitorSystem.DayOf(now);
            session.Visitors.DropAt(world, id, world.Network.LiftBase(liftId), now);
            return id;
        }

        private static int PlaceInQueue(GameSession session, int liftId, int visitorId) =>
            session.Visitors.Queues.TryGetValue(liftId, out var q) ? q.IndexOf(visitorId) : -1;

        [Test]
        public void EarlyQueueing_VisitorsStandInArrivalOrder_AndBoardInThatOrderFromOpening()
        {
            var session = World(8.0 + 5.0 / 60.0);
            var tow = session.Lifts.TowLifts[0];
            var boarded = new List<int>();
            var boardedAt = new List<long>();
            session.Visitors.LiftBoarded += id =>
            {
                boarded.Add(id);
                boardedAt.Add(session.Calendar.GameSeconds);
            };

            var a = DropOne(session, tow.Id);
            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day, 8.0 + 10.0 / 60.0));
            var b = DropOne(session, tow.Id);
            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day, 8.0 + 20.0 / 60.0));
            var c = DropOne(session, tow.Id);
            session.Step();

            Assert.AreEqual(LiftOperatingState.ClosedForHours, session.OperatingStateOf(tow.Id), "the T-bar is closed at 08:20");
            Assert.IsFalse(tow.State.Running);
            Assert.AreEqual(LiftQueueStats.Closed, session.Visitors.QueueStats.WaitOf(tow.Id), "the wait of the closed T-bar reads Closed");
            var pa = PlaceInQueue(session, tow.Id, a);
            var pb = PlaceInQueue(session, tow.Id, b);
            var pc = PlaceInQueue(session, tow.Id, c);
            Assert.GreaterOrEqual(pa, 0, "the 08:05 visitor queues at the closed lift");
            Assert.Greater(pb, pa, "the 08:10 visitor stands behind");
            Assert.Greater(pc, pb, "the 08:20 visitor stands behind both");

            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day, 8.5) - 3);
            Assert.AreEqual(0, boarded.Count, "nobody boards before 08:30");

            var steps = 0;
            while (!(boarded.Contains(a) && boarded.Contains(b) && boarded.Contains(c)) && steps++ < 20000)
            {
                session.Step();
            }

            Assert.IsTrue(boarded.IndexOf(a) >= 0 && boarded.IndexOf(a) < boarded.IndexOf(b) && boarded.IndexOf(b) < boarded.IndexOf(c),
                "they board front first, in the order they joined");
            foreach (var t in boardedAt)
            {
                Assert.GreaterOrEqual(t, VisitorSystem.At(Day, 8.5), "the first carrier after 08:30 takes the first riders");
            }
        }

        [Test]
        public void QueuesCloseAtClosingTime_ALateVisitorDoesNotJoin_TheQueuedOnesRide()
        {
            var session = LiftHoursClosingTests.BusyTBar(15.5, out var tow);
            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day, 17.0 + 29.0 / 60.0));
            var queued = new List<int>(session.Visitors.Queues.TryGetValue(tow.Id, out var q) ? q : new List<int>());
            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day, 17.0 + 31.0 / 60.0));

            var late = DropOne(session, tow.Id);
            session.Step();

            Assert.AreEqual(-1, PlaceInQueue(session, tow.Id, late), "a visitor reaching the queue at 17:31 does not join it");
            var steps = 0;
            while (session.VisitorsAtLift(tow.Id) > 0 && steps++ < 40000)
            {
                Assert.AreEqual(-1, PlaceInQueue(session, tow.Id, late));
                session.Step();
            }

            foreach (var id in queued)
            {
                var v = session.Visitors.Registry.Find(id);
                Assert.IsTrue(v == null || v.State != VisitorState.Queueing, "everyone queued at 17:29 rode");
            }

            Assert.AreEqual(0, session.VisitorsAtLift(tow.Id));
        }
    }
}
