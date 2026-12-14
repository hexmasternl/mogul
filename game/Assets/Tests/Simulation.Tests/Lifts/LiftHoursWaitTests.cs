using System.Linq;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// lift-queues "Queued before opening", visitor-mood "Waiting for the lift to open" and "Lift stops after closing"
    /// (game-play-lift-opening-hours task 3.3, design D4 and D5).
    /// </summary>
    public sealed class LiftHoursWaitTests
    {
        private static long Day => LiftHoursOperationTests.Day;

        [Test]
        public void QueuedBeforeOpening_TheWaitCountsFromOpening_ForTheAverageAndForMood()
        {
            var session = LiftHoursQueueTests.World(8.0 + 5.0 / 60.0);
            var tow = session.Lifts.TowLifts[0];
            var id = LiftHoursQueueTests.DropOne(session, tow.Id);
            var v = session.Visitors.Registry.Find(id);
            Assert.AreEqual(VisitorState.Queueing, v.State, "queues at the closed T-bar at 08:05");
            var joinedAt = session.Visitors.MotionSeconds;

            double recorded = -1;
            double boardedAt = -1;
            session.Visitors.LiftBoardedAfter += (lift, waited) =>
            {
                if (lift == tow.Id && recorded < 0)
                {
                    recorded = waited;
                    boardedAt = session.Visitors.MotionSeconds;
                }
            };

            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day, 8.5));
            var openedAt = session.Visitors.MotionSeconds;
            var steps = 0;
            while (v.State == VisitorState.Queueing && steps++ < 20000)
            {
                session.Step();
            }

            Assert.AreNotEqual(VisitorState.Queueing, v.State, "boarded after opening");
            Assert.GreaterOrEqual(recorded, 0.0);
            Assert.Less(recorded, openedAt - joinedAt, "waiting before opening is not counted");
            Assert.AreEqual(boardedAt - openedAt, recorded, 1.0, "the wait counts from opening");
            Assert.IsFalse(v.Thoughts.Items.Any(t => t.Kind == ThoughtKind.LongWait), "no long-wait loss for waiting before opening");
            Assert.IsTrue(v.Thoughts.Items.Any(t => t.Kind == ThoughtKind.ShortWait), "a short wait after opening: their mood rises");
        }

        [Test]
        public void LiftStopsAfterClosing_NoLiftStoppedThought()
        {
            var session = LiftHoursClosingTests.BusyTBar(15.5, out var tow);
            LiftHoursOperationTests.RunUntil(session, VisitorSystem.At(Day, 17.5));
            var steps = 0;
            while ((session.VisitorsAtLift(tow.Id) > 0 || tow.State.Running) && steps++ < 40000)
            {
                session.Step();
            }

            Assert.IsFalse(tow.State.Running, "the T-bar stopped after emptying");
            LiftHoursOperationTests.RunUntil(session, session.Calendar.GameSeconds + 600);
            foreach (var v in session.Visitors.Registry.All)
            {
                Assert.IsFalse(v.Thoughts.Items.Any(t => t.Kind == ThoughtKind.LiftStoppedQueueing || t.Kind == ThoughtKind.LiftStoppedRiding),
                    "the closing stop writes no \"lift stopped\" thought");
            }
        }
    }
}
