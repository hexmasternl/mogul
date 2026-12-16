using System;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Statistics;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// The HUD's visitor counts (game-ui-hud-updates task 1.1; game-hud "Visitors pill shows resort and slope counts"):
    /// Resort counts every visitor present, accommodation included; Slopes counts skiing, queueing, riding and lessons.
    /// </summary>
    public sealed class VisitorCountTests
    {
        [Test]
        public void EveryState_CountsTowardsResortAndSlopesAsSpecified()
        {
            var session = ResortStatisticsTests.NewSession(new DateTime(2027, 1, 14, 10, 0, 0));
            var registry = session.Visitors.Registry;
            var states = (VisitorState[])Enum.GetValues(typeof(VisitorState));
            var group = registry.AddGroup(new VisitorGroup { Kind = VisitorKind.StayGuest });
            foreach (var state in states)
            {
                registry.AddMember(group, new Visitor()).State = state;
            }

            // Every state but Expected is present; only skiing, queueing, riding and lessons are on the slopes.
            Assert.AreEqual(states.Length - 1, session.VisitorsInResort);
            Assert.AreEqual(4, session.VisitorsOnSlopes);
            Assert.AreEqual(registry.CountPresent(), session.VisitorsInResort);
            Assert.AreEqual(registry.CountOnSlopes(), session.VisitorsOnSlopes);
        }

        [Test]
        public void BusyMorning_CountsSkiersQueueingAndRidingOnTheSlopes()
        {
            var session = ResortStatisticsTests.NewSession(new DateTime(2027, 1, 14, 10, 0, 0));
            var registry = session.Visitors.Registry;
            var group = registry.AddGroup(new VisitorGroup { Kind = VisitorKind.StayGuest });
            void Add(VisitorState state, int n)
            {
                for (var i = 0; i < n; i++)
                {
                    registry.AddMember(group, new Visitor()).State = state;
                }
            }

            Add(VisitorState.Skiing, 200);
            Add(VisitorState.Queueing, 100);
            Add(VisitorState.Riding, 70);
            Add(VisitorState.InLesson, 10);
            Add(VisitorState.InAccommodation, 500);
            Add(VisitorState.InVenue, 200);
            Add(VisitorState.Walking, 160);
            Add(VisitorState.Expected, 40);

            Assert.AreEqual(1240, session.VisitorsInResort);
            Assert.AreEqual(380, session.VisitorsOnSlopes);
        }

        [Test]
        public void Night_AllInAccommodation_SlopesIsZero()
        {
            var session = ResortStatisticsTests.NewSession(new DateTime(2027, 1, 14, 23, 0, 0));
            var registry = session.Visitors.Registry;
            var group = registry.AddGroup(new VisitorGroup { Kind = VisitorKind.StayGuest });
            for (var i = 0; i < 12; i++)
            {
                registry.AddMember(group, new Visitor()).State = VisitorState.InAccommodation;
            }

            Assert.AreEqual(12, session.VisitorsInResort);
            Assert.AreEqual(0, session.VisitorsOnSlopes);
        }

        [Test]
        public void RemovedVisitors_AreNotCounted()
        {
            var session = ResortStatisticsTests.NewSession(new DateTime(2027, 1, 14, 10, 0, 0));
            var registry = session.Visitors.Registry;
            var group = registry.AddGroup(new VisitorGroup { Kind = VisitorKind.DayVisitor });
            registry.AddMember(group, new Visitor()).State = VisitorState.Skiing;
            registry.RemoveGroup(group.Id);

            Assert.AreEqual(0, session.VisitorsInResort);
            Assert.AreEqual(0, session.VisitorsOnSlopes);
        }
    }
}
