using System;
using System.Collections.Generic;
using Mogul.Simulation.Statistics;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Statistics
{
    /// <summary>The complaint counter and its two sources (game-play-statistics-panel task 1.6).</summary>
    public sealed class ComplaintStatisticsTests
    {
        private const int Dorfbahn = 1;

        [Test]
        public void LongWait_Of22Minutes_IsOneComplaintAtTheLift()
        {
            var stats = new ResortStatistics(new DateTime(2027, 1, 14));
            stats.RecordBoarding(Dorfbahn, 22 * 60.0);
            stats.RecordBoarding(Dorfbahn, 10 * 60.0);
            stats.RecordBoarding(Dorfbahn, 15 * 60.0); // not more than 15 minutes

            Assert.AreEqual(1, stats.Today.ComplaintsOf(ComplaintKind.LongWait, StatPlace.Lift(Dorfbahn)));
            Assert.AreEqual(0, stats.Today.ComplaintsOf(ComplaintKind.LongWait, StatPlace.Lift(Dorfbahn + 1)));
        }

        [Test]
        public void BreakdownWithAQueue_Counts30QueueingAnd12Riding()
        {
            var session = ResortStatisticsTests.NewSession(new DateTime(2027, 1, 14, 11, 0, 0));
            var registry = session.Visitors.Registry;
            var group = registry.AddGroup(new VisitorGroup { Kind = VisitorKind.DayVisitor });
            var queue = new List<int>();
            for (var i = 0; i < 30; i++)
            {
                var v = registry.AddMember(group, new Visitor { Skill = VisitorSkill.Novice });
                v.State = VisitorState.Queueing;
                queue.Add(v.Id);
            }

            for (var i = 0; i < 12; i++)
            {
                var v = registry.AddMember(group, new Visitor { Skill = VisitorSkill.Novice });
                v.State = VisitorState.Riding;
                v.LiftId = Dorfbahn;
            }

            var other = registry.AddMember(group, new Visitor { Skill = VisitorSkill.Novice });
            other.State = VisitorState.Riding;
            other.LiftId = Dorfbahn + 1;
            session.Visitors.Queues[Dorfbahn] = queue;

            session.OnLiftStopped(Dorfbahn);

            Assert.AreEqual(42, session.Statistics.Today.ComplaintsOf(ComplaintKind.LiftStopped, StatPlace.Lift(Dorfbahn)));
            Assert.AreEqual(42, session.Statistics.Today.ComplaintTotal);
        }
    }
}
