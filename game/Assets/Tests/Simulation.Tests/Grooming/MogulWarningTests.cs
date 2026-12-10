using System.Collections.Generic;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Mogul warning" (task 3.2).</summary>
    public sealed class MogulWarningTests
    {
        private static List<Notification> Morning(Mogul.Simulation.Session.GameSession session, int month, int day)
        {
            var raised = new List<Notification>();
            using var feed = new MaintenanceNotificationFeed(session.Maintenance, null, session);
            feed.Raised += raised.Add;
            session.Grooming.Step(At(month, day, 7, 59), At(month, day, 8));
            return raised;
        }

        [Test]
        public void OneMissedSlope_GivesOneWarning_SuggestingAnotherGarage()
        {
            var session = NightRunStepTests.Resort(1, out var slopes);
            session.Grooming.Of(slopes[0].Id).LastGroomedDay = Day(12, 3); // 4 days ago on the morning of 7 December

            var raised = Morning(session, 12, 8);

            Assert.That(raised.Count, Is.EqualTo(1));
            Assert.That(raised[0].Severity, Is.EqualTo(NotificationSeverity.Warning));
            Assert.That(raised[0].Title, Is.EqualTo("Slope " + slopes[0].Id + " has turned into moguls"));
            StringAssert.Contains("Build another maintenance garage", raised[0].Message);
            Assert.That(raised[0].WorldFocus, Is.Not.Null, "Show me goes to the slope");
        }

        [Test]
        public void SwitchedOffSlope_GivesNoWarning()
        {
            var session = NightRunStepTests.Resort(1, out var slopes);
            session.Grooming.Of(slopes[0].Id).LastGroomedDay = Day(12, 3);
            session.SetSlopeGrooming(slopes[0].Id, false);

            Assert.That(Morning(session, 12, 8), Is.Empty);
        }

        [Test]
        public void ThreeSlopes_GiveOneWarning_NamingTwoOtherSlopes()
        {
            var session = NightRunStepTests.Resort(3, out var slopes);
            foreach (var s in slopes)
            {
                session.Grooming.Of(s.Id).LastGroomedDay = Day(12, 3);
            }

            var raised = Morning(session, 12, 8);

            Assert.That(raised.Count, Is.EqualTo(1));
            Assert.That(raised[0].Title, Is.EqualTo("Slope " + slopes[0].Id + " and 2 other slopes have turned into moguls"));
        }

        [Test]
        public void ASlope_DoesNotWarnTwice_BeforeBeingGroomed()
        {
            var session = NightRunStepTests.Resort(1, out var slopes);
            session.Grooming.Of(slopes[0].Id).LastGroomedDay = Day(12, 3);
            Assert.That(Morning(session, 12, 8).Count, Is.EqualTo(1));
            Assert.That(Morning(session, 12, 9), Is.Empty);
            Assert.That(Morning(session, 12, 11), Is.Empty);
        }

        [Test]
        public void NoGarage_SaysThereIsNoMaintenanceGarage()
        {
            var session = NightRunStepTests.Resort(1, out var slopes, garage: false);
            session.Grooming.Of(slopes[0].Id).LastGroomedDay = Day(12, 3);

            var raised = Morning(session, 12, 8);

            Assert.That(raised.Count, Is.EqualTo(1));
            StringAssert.Contains("no maintenance garage", raised[0].Message);
        }

        [Test]
        public void BlackSlopeWithoutWinchGroomer_SaysAWinchGroomerIsNeeded()
        {
            var w = new MogulWarning(4, 0, MogulReason.WinchNeeded, default, false);
            StringAssert.Contains("winch groomer", w.Message);
            Assert.That(new MogulWarning(4, 1, MogulReason.Missed, default, false).Title, Is.EqualTo("Slope 4 and 1 other slope have turned into moguls"));
        }
    }
}
