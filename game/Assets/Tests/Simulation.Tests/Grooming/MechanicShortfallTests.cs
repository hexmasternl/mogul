using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Mogul warning" with drivers: short of mechanics or of groomers (game-play-mechanic-pool task 2.3).</summary>
    public sealed class MechanicShortfallTests
    {
        /// <summary>Every slope last groomed on 29 November, then the night of 3 December up to the warning at 08:00 on the 4th.</summary>
        private static List<Notification> NightAndMorning(GameSession session)
        {
            foreach (var g in session.Grooming.Slopes)
            {
                g.LastGroomedDay = Day(11, 29);
            }

            var raised = new List<Notification>();
            using var feed = new MaintenanceNotificationFeed(session.Maintenance, null, session);
            feed.Raised += raised.Add;
            GroomerDriverTests.Step(session, At(12, 4, 8), 120);
            return raised.Where(n => n.Title.Contains("moguls")).ToList();
        }

        [Test]
        public void ShortOfMechanics_SaysToHire_CountsTheUndrivenGroomers_AndOffersOpenStaff()
        {
            var session = GroomerDriverTests.TwoGarages(14, out _, out _);
            new HireMechanicCommand().Execute(session);
            new HireMechanicCommand().Execute(session);

            var raised = NightAndMorning(session);

            Assert.AreEqual(4, session.Grooming.GroomersLastNight);
            Assert.AreEqual(2, session.Grooming.DriversLastNight);
            Assert.AreEqual(1, raised.Count);
            StringAssert.Contains("Hire more mechanics: 2 of 4 groomers had no driver last night.", raised[0].Message);
            Assert.AreEqual(MogulWarning.OpenStaffLabel, raised[0].ActionLabel);
            Assert.AreEqual(NotificationActions.OpenStaff, raised[0].ActionId);
        }

        [Test]
        public void SkippedWhileAGroomerWasParked_IsFlagged_AndGroomingClearsTheFlag()
        {
            var session = GroomerDriverTests.TwoGarages(14, out _, out _);
            new HireMechanicCommand().Execute(session);
            new HireMechanicCommand().Execute(session);

            NightAndMorning(session);

            var groomed = session.Grooming.Slopes.Where(g => g.LastGroomedDay == Day(12, 3)).ToList();
            var skipped = session.Grooming.Slopes.Where(g => g.LastGroomedDay != Day(12, 3)).ToList();
            Assert.That(groomed, Is.Not.Empty);
            Assert.That(skipped, Is.Not.Empty);
            Assert.IsTrue(skipped.All(g => g.LastNightResult == GroomingNightResult.NoDriver));
            Assert.IsTrue(groomed.All(g => g.LastNightResult != GroomingNightResult.NoDriver));
        }

        [Test]
        public void ShortOfGroomers_SaysToBuildAnotherGarage_WithoutOpenStaff()
        {
            var session = NightRunStepTests.Resort(14, out _, mechanics: 3);

            var raised = NightAndMorning(session);

            Assert.AreEqual(2, session.Grooming.DriversLastNight, "every groomer driven");
            Assert.AreEqual(1, raised.Count);
            StringAssert.Contains("Build another maintenance garage for more groomers", raised[0].Message);
            Assert.IsFalse(raised[0].HasAction);
            Assert.IsTrue(session.Grooming.Slopes.All(g => g.LastNightResult != GroomingNightResult.NoDriver));
        }

        [Test]
        public void NoGarage_ComesBeforeMechanics()
        {
            var session = NightRunStepTests.Resort(2, out _, garage: false);

            var raised = NightAndMorning(session);

            Assert.AreEqual(1, raised.Count);
            StringAssert.Contains("Build a maintenance garage", raised[0].Message);
            Assert.IsFalse(raised[0].HasAction);
        }

        [Test]
        public void OpenStaff_RunsTheStaffLink()
        {
            var opened = 0;
            var before = ResearchLinks.OpenStaff;
            ResearchLinks.OpenStaff = () => opened++;
            try
            {
                NotificationDrawerController.DefaultAction(NotificationActions.OpenStaff)?.Invoke();
            }
            finally
            {
                ResearchLinks.OpenStaff = before;
            }

            Assert.AreEqual(1, opened);
        }
    }
}
