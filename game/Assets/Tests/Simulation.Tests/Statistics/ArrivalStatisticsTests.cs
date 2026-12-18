using System;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Statistics
{
    /// <summary>Arrivals and visitors present (game-play-statistics-panel task 1.2; "A busy day", arrivals).</summary>
    public sealed class ArrivalStatisticsTests
    {
        private static VisitorGroup AddGroup(VisitorRegistry registry, VisitorKind kind, int members, VisitorSkill skill)
        {
            var group = registry.AddGroup(new VisitorGroup { Kind = kind });
            for (var i = 0; i < members; i++)
            {
                registry.AddMember(group, new Visitor { Skill = skill });
            }

            return group;
        }

        [Test]
        public void ABusyDay_CountsStayAndDayArrivals_PerSkill()
        {
            var session = ResortStatisticsTests.NewSession(new DateTime(2027, 1, 14, 9, 0, 0));
            var registry = session.Visitors.Registry;
            for (var i = 0; i < 30; i++)
            {
                session.RecordArrivals(AddGroup(registry, VisitorKind.StayGuest, 4, VisitorSkill.Intermediate));
            }

            for (var i = 0; i < 40; i++)
            {
                session.RecordArrivals(AddGroup(registry, VisitorKind.DayVisitor, 2, i % 2 == 0 ? VisitorSkill.Beginner : VisitorSkill.Expert));
            }

            var today = session.Statistics.Today;
            Assert.AreEqual(120, today.StayArrivals);
            Assert.AreEqual(80, today.DayArrivals);
            Assert.AreEqual(200, today.Arrivals);
            Assert.AreEqual(40, today.ArrivalsBySkill[(int)VisitorSkill.Beginner]);
            Assert.AreEqual(120, today.ArrivalsBySkill[(int)VisitorSkill.Intermediate]);
            Assert.AreEqual(40, today.ArrivalsBySkill[(int)VisitorSkill.Expert]);
        }

        [Test]
        public void PeakInResort_FollowsTheMostVisitorsPresent_NotTheExpectedOnes()
        {
            var session = ResortStatisticsTests.NewSession(new DateTime(2027, 1, 14, 9, 0, 0));
            var registry = session.Visitors.Registry;
            var group = AddGroup(registry, VisitorKind.DayVisitor, 5, VisitorSkill.Novice);
            AddGroup(registry, VisitorKind.DayVisitor, 3, VisitorSkill.Novice); // still expected
            foreach (var id in group.Members)
            {
                registry.Find(id).State = VisitorState.Skiing;
            }

            Assert.AreEqual(5, registry.CountPresent());
            session.Statistics.SamplePresent(registry.CountPresent());
            session.Statistics.SamplePresent(2);
            Assert.AreEqual(5, session.Statistics.Today.PeakInResort);
        }
    }
}
