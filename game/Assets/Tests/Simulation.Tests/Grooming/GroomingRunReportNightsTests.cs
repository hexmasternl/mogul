using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>
    /// Three nights in a row (game-ui-grooming-run-report task 6.1, in place of the sandbox check): the report is new each
    /// morning and lists that night's candidates, and every failing slope and reason pair is notified exactly once.
    /// </summary>
    public sealed class GroomingRunReportNightsTests
    {
        [Test]
        public void OverThreeNights_TheReportUpdatesEachMorning_AndEachPairIsNotifiedOnce()
        {
            var session = GroomingRunReportTests.Resort(14, 2, out var slopes, mechanics: 1);
            var events = new List<FirstGroomingFailure>();
            session.Grooming.FirstGroomingFailureRaised += events.Add;
            var notes = new List<Notification>();
            using var feed = new MaintenanceNotificationFeed(session.Maintenance, null, session);
            feed.Raised += notes.Add;

            var seen = new HashSet<(int, GroomingNightResult)>();
            GroomingRunReport previous = null;
            for (var night = 0; night < 3; night++)
            {
                if (night == 1)
                {
                    new HireMechanicCommand().Execute(session); // the no-driver slopes now run out of time instead
                }

                var eventsBefore = events.Count;
                var notifiedBefore = session.Grooming.NotifiedFailures().Count;
                GroomerDriverTests.Step(session, At(12, 3 + night, 19, 1), 300);
                var run = session.Grooming.CurrentRun;
                var order = session.Grooming.Candidates().Select(c => c.SlopeId).ToList();

                var tonight = events.Skip(eventsBefore).ToList();
                Assert.That(tonight.Select(e => e.Reason).Distinct().Count(), Is.EqualTo(tonight.Count), $"night {night}: one event per reason");
                var newPairs = session.Grooming.NotifiedFailures().Count - notifiedBefore;
                Assert.That(newPairs, Is.EqualTo(tonight.Sum(e => 1 + e.OtherCount)), $"night {night}: each event covers its new pairs");
                foreach (var id in run.SkippedSlopeIds)
                {
                    var reason = session.Grooming.Of(id).LastNightResult;
                    if (GroomingSystem.IsNotifiable(reason))
                    {
                        Assert.That(session.Grooming.IsNotified(id, reason), Is.True);
                        seen.Add((id, reason));
                    }
                }

                Assert.That(session.Grooming.LastRunReport, Is.SameAs(previous), $"night {night}: last night's report during the run");
                GroomerDriverTests.Step(session, At(12, 4 + night, 8, 1), 300);
                var report = session.Grooming.LastRunReport;
                Assert.That(report, Is.Not.Null.And.Not.SameAs(previous), $"morning {night + 1}: a new report");
                Assert.That(report.Entries.Select(e => e.SlopeId), Is.EqualTo(order), $"morning {night + 1}: tonight's candidates in order");
                Assert.That(report.Entries.Where(e => !e.Completed).Select(e => e.SlopeId), Is.EquivalentTo(run.SkippedSlopeIds));
                previous = report;
            }

            Assert.That(session.Grooming.NotifiedFailures().Count, Is.EqualTo(seen.Count), "every failing pair notified, none twice");
            Assert.That(events.Select(e => e.Reason), Does.Contain(GroomingNightResult.NeedsWinch));
            Assert.That(events.Count(e => e.Reason == GroomingNightResult.NeedsWinch), Is.EqualTo(1), "the black slopes once, together");
            Assert.That(notes.Count(n => n.Title.Contains("groomed:")), Is.EqualTo(events.Count), "a notification per event");
        }
    }
}
