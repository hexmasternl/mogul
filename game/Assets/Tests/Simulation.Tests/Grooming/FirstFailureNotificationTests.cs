using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Research;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>grooming-run-report "First-failure notification", the feed side (game-ui-grooming-run-report task 3.1).</summary>
    public sealed class FirstFailureNotificationTests
    {
        private static List<Notification> Evening(GameSession session)
        {
            var raised = new List<Notification>();
            using var feed = new MaintenanceNotificationFeed(session.Maintenance, null, session);
            feed.Raised += raised.Add;
            GroomerDriverTests.Step(session, At(12, 3, 19, 1));
            return raised;
        }

        [Test]
        public void FirstTimeShortOfADriver_WarningWithOpenStaffAndShowMe()
        {
            var session = NightRunStepTests.Resort(14, out _, mechanics: 1);
            var raised = Evening(session);

            Assert.That(raised.Count, Is.EqualTo(1));
            var n = raised[0];
            var skipped = session.Grooming.CurrentRun.SkippedSlopeIds.Count;
            var first = session.Grooming.Candidates().Select(c => c.SlopeId).First(session.Grooming.CurrentRun.SkippedSlopeIds.Contains);
            Assert.That(n.Severity, Is.EqualTo(NotificationSeverity.Warning));
            Assert.That(n.Title, Does.StartWith("Slope " + first));
            Assert.That(n.Title, Does.EndWith("groomed: no mechanic to drive"));
            if (skipped == 1)
            {
                Assert.That(n.Title, Is.EqualTo("Slope " + first + " wasn't groomed: no mechanic to drive"));
            }

            Assert.That(n.Message, Is.EqualTo("No mechanic to drive. Hire more mechanics in the Staff panel."));
            Assert.That(n.ActionId, Is.EqualTo(NotificationActions.OpenStaff));
            Assert.That(n.ActionLabel, Is.EqualTo(MogulWarning.OpenStaffLabel));
            Assert.That(n.WorldFocus.HasValue, Is.True, "Show me");
        }

        [Test]
        public void SeveralSlopesOneReason_OneNotificationNamingTheFirstAndTheOthers()
        {
            var session = GroomingRunReportTests.Resort(0, 3, out _);
            var raised = Evening(session);

            Assert.That(raised.Count, Is.EqualTo(1));
            var first = session.Grooming.Candidates()[0].SlopeId;
            Assert.That(raised[0].Title, Is.EqualTo("Slope " + first + " and 2 other slopes weren't groomed: needs a winch groomer"));
            var slope = session.SlopeNetwork.FindSlope(first);
            Assert.That(raised[0].WorldFocus, Is.EqualTo((float2?)slope.Profile.PointAt(slope.Length * 0.5f)));
        }

        [Test]
        public void WinchGroomerNotYetInvented_OffersOpenResearch()
        {
            var session = GroomingRunReportTests.Resort(0, 1, out _);
            var n = Evening(session).Single();

            Assert.That(n.ActionId, Is.EqualTo(NotificationActions.OpenResearch));
            Assert.That(n.ActionLabel, Is.EqualTo(ResearchSystem.OpenResearchLabel));
            Assert.That(n.Message, Is.EqualTo("Needs a winch groomer. " + GroomingRunTexts.NeedsWinchFix));
        }

        [Test]
        public void WinchGroomerInvented_NoAction()
        {
            var f = new FirstGroomingFailure(4, 1, GroomingNightResult.NeedsWinch, default, true);
            Assert.That(f.OffersOpenResearch, Is.False);
            Assert.That(f.OffersOpenStaff, Is.False);
            Assert.That(f.Title, Is.EqualTo("Slope 4 and 1 other slope weren't groomed: needs a winch groomer"));
            Assert.That(f.Message, Is.EqualTo("Needs a winch groomer. Make a groomer a winch groomer at a maintenance garage."));
        }

        [Test]
        public void NoTimeLeft_NoAction()
        {
            var f = new FirstGroomingFailure(7, 0, GroomingNightResult.NoTimeLeft, default, false);
            Assert.That(f.OffersOpenResearch || f.OffersOpenStaff, Is.False);
            Assert.That(f.Title, Is.EqualTo("Slope 7 wasn't groomed: no groomer had time left"));
            Assert.That(f.Message, Is.EqualTo("No groomer had time left. Build another maintenance garage for more groomers."));
        }
    }
}
