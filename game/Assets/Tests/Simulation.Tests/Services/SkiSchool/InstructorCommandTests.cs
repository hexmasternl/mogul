using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
using NUnit.Framework;

namespace Mogul.Tests.Services
{
    /// <summary>The ski-school-instructors spec: hiring and dismissing between 3 and 10 (assets-ski-school task 2.2).</summary>
    public sealed class InstructorCommandTests
    {
        private static GameSession SessionWithSchool(out BuiltSkiSchool school)
        {
            var session = BuildSkiSchoolCommandTests.Session(0.05f);
            Assert.IsTrue(new BuildSkiGardenCommand(BuildSkiSchoolCommandTests.GardenSpot, 0f).Execute(session).Built);
            var result = new BuildSkiSchoolCommand(BuildSkiSchoolCommandTests.SchoolSpot, 0f).Execute(session);
            Assert.IsTrue(result.Built, result.Placement.Issue.ToString());
            school = result.School;
            return session;
        }

        [Test]
        public void ANewSchool_Has3()
        {
            SessionWithSchool(out var school);
            Assert.AreEqual(3, school.Instructors);
        }

        [Test]
        public void SevenHires_Reach10_AndAn11thIsRefused()
        {
            var session = SessionWithSchool(out var school);
            var changes = 0;
            session.InstructorsChanged += s =>
            {
                Assert.AreSame(school, s);
                changes++;
            };

            for (var i = 0; i < 7; i++)
            {
                Assert.IsTrue(new HireInstructorCommand(school.Id).Execute(session), $"hire {i + 1}");
                Assert.AreEqual(4 + i, school.Instructors);
            }

            Assert.AreEqual(10, school.Instructors);
            Assert.AreEqual(7, changes);

            Assert.IsFalse(new HireInstructorCommand(school.Id).Execute(session));
            Assert.AreEqual(10, school.Instructors);
            Assert.AreEqual(7, changes, "no event for a refused hire");
        }

        [Test]
        public void DismissingAt3_IsRefused_AndAfterAHire_Allowed()
        {
            var session = SessionWithSchool(out var school);
            var changes = 0;
            session.InstructorsChanged += _ => changes++;

            Assert.IsFalse(new DismissInstructorCommand(school.Id).Execute(session));
            Assert.AreEqual(3, school.Instructors);
            Assert.AreEqual(0, changes);

            Assert.IsTrue(new HireInstructorCommand(school.Id).Execute(session));
            Assert.IsTrue(new DismissInstructorCommand(school.Id).Execute(session));
            Assert.AreEqual(3, school.Instructors);
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void AnUnknownSchool_IsRefused()
        {
            var session = SessionWithSchool(out var school);
            Assert.IsFalse(new HireInstructorCommand(school.Id + 100).Execute(session));
            Assert.IsFalse(new DismissInstructorCommand(school.Id + 100).Execute(session));
            Assert.AreEqual(3, school.Instructors);
        }
    }
}
