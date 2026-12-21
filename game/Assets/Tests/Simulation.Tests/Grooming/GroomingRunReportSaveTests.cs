using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>grooming-run-report "Report and notified pairs are saved" (game-ui-grooming-run-report task 5.1).</summary>
    public sealed class GroomingRunReportSaveTests
    {
        private static GameSession Load(SaveSnapshot snapshot) =>
            GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(snapshot)), GroomingRunReportTests.Field(), new MapCover());

        private static List<FirstGroomingFailure> Listen(GameSession session)
        {
            var raised = new List<FirstGroomingFailure>();
            session.Grooming.FirstGroomingFailureRaised += raised.Add;
            return raised;
        }

        [Test]
        public void RoundTrip_KeepsTheReport_AndTheNotifiedPairs()
        {
            var session = GroomingRunReportTests.Resort(1, 1, out var slopes);
            GroomerDriverTests.Step(session, At(12, 4, 8, 1));
            var before = session.Grooming.LastRunReport.Entries.Select(e => (e.SlopeId, e.Result)).ToList();
            Assert.That(before, Does.Contain((slopes[0].Id, GroomingNightResult.Groomed)));
            Assert.That(before, Does.Contain((slopes[1].Id, GroomingNightResult.NeedsWinch)));
            Assert.That(session.Grooming.IsNotified(slopes[1].Id, GroomingNightResult.NeedsWinch), Is.True);

            var loaded = Load(session.Capture());

            Assert.That(loaded.Grooming.LastRunReport.Entries.Select(e => (e.SlopeId, e.Result)), Is.EqualTo(before));
            Assert.That(loaded.Grooming.NotifiedFailures(), Is.EqualTo(session.Grooming.NotifiedFailures()));
            var raised = Listen(loaded);
            GroomerDriverTests.Step(loaded, At(12, 4, 19, 1));
            Assert.That(loaded.Grooming.Of(slopes[1].Id).LastNightResult, Is.EqualTo(GroomingNightResult.NeedsWinch));
            Assert.That(raised, Is.Empty, "Slope 2 is not notified again for the same reason");
        }

        [Test]
        public void SavedMidRun_TheMorningReportStillFollowsTonightsCandidates()
        {
            var session = GroomingRunReportTests.Resort(3, 1, out _);
            GroomerDriverTests.Step(session, At(12, 3, 23));
            var order = session.Grooming.Candidates().Select(c => c.SlopeId).ToList();

            var loaded = Load(session.Capture());
            Assert.That(loaded.Grooming.RunInProgress, Is.True);
            Assert.That(loaded.Grooming.LastRunReport, Is.Null);
            GroomerDriverTests.Step(loaded, At(12, 4, 8, 1));
            GroomerDriverTests.Step(session, At(12, 4, 8, 1));

            Assert.That(loaded.Grooming.LastRunReport.Entries.Select(e => (e.SlopeId, e.Result)),
                Is.EqualTo(session.Grooming.LastRunReport.Entries.Select(e => (e.SlopeId, e.Result))));
            Assert.That(loaded.Grooming.LastRunReport.Entries.Select(e => e.SlopeId), Is.EquivalentTo(order));
        }

        [Test]
        public void OlderSave_NoReport_NothingNotified()
        {
            var session = GroomingRunReportTests.Resort(0, 1, out var slopes);
            GroomerDriverTests.Step(session, At(12, 4, 8, 1));
            var snapshot = session.Capture();
            snapshot.Grooming.LastRunReport = null; // as written before format 45
            snapshot.Grooming.NotifiedFailures = null;

            var loaded = Load(snapshot);
            Assert.That(loaded.Grooming.LastRunReport, Is.Null, "the section reads No grooming run yet");
            Assert.That(loaded.Grooming.NotifiedFailures(), Is.Empty);

            var raised = Listen(loaded);
            GroomerDriverTests.Step(loaded, At(12, 4, 19, 1));
            Assert.That(raised.Single().FirstSlopeId, Is.EqualTo(slopes[0].Id), "notified afresh");
            GroomerDriverTests.Step(loaded, At(12, 5, 8, 1));
            Assert.That(loaded.Grooming.LastRunReport, Is.Not.Null, "the next run makes a report");
        }

        [Test]
        public void PreviousFormatSavedMidRun_ClosesWithoutAReport_AndTheNextNightMakesOne()
        {
            var session = GroomingRunReportTests.Resort(2, 0, out var slopes);
            GroomerDriverTests.Step(session, At(12, 3, 23));
            var snapshot = session.Capture();
            Assert.That(snapshot.Grooming.Run, Is.Not.Null);
            snapshot.Grooming.Run.Candidates = null; // format 44 had no candidate list
            snapshot.Grooming.LastRunReport = null;
            snapshot.Grooming.NotifiedFailures = null;

            var loaded = Load(snapshot);
            GroomerDriverTests.Step(loaded, At(12, 4, 8, 1));
            Assert.That(loaded.Grooming.RunInProgress, Is.False, "the run closed");
            Assert.That(loaded.Grooming.LastRunReport, Is.Null);

            GroomerDriverTests.Step(loaded, At(12, 5, 8, 1));
            Assert.That(loaded.Grooming.LastRunReport.Entries.Select(e => e.SlopeId), Is.EquivalentTo(slopes.Select(s => s.Id)));
        }

        [Test]
        public void PreviousFormatFixture_LoadsWithNoReport()
        {
            var file = System.IO.File.ReadAllBytes(System.IO.Path.Combine(Mogul.Tests.Saving.SaveMigrationTests.FixturesFolder, "v44.mgl"));
            var (header, snapshot) = SaveFormat.Decode(file);
            Assert.That(header.FormatVersion, Is.EqualTo(44));
            var session = GameSession.Restore(snapshot, Mogul.Tests.Saving.SaveTestWorld.BaseField(), Mogul.Tests.Saving.SaveTestWorld.Cover());
            Assert.That(session.Grooming.LastRunReport, Is.Null);
            Assert.That(session.Grooming.NotifiedFailures(), Is.Empty);
        }
    }
}
