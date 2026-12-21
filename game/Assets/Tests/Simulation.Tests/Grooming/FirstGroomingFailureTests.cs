using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>grooming-run-report "First-failure notification", the simulation side (game-ui-grooming-run-report task 2.1).</summary>
    public sealed class FirstGroomingFailureTests
    {
        private static List<FirstGroomingFailure> Listen(GameSession session)
        {
            var raised = new List<FirstGroomingFailure>();
            session.Grooming.FirstGroomingFailureRaised += raised.Add;
            return raised;
        }

        [TestCase(60)]
        [TestCase(3600)]
        public void FirstTimeShortOfADriver_OneWarningForTheSkippedSlopes(int step)
        {
            var session = NightRunStepTests.Resort(14, out _, mechanics: 1);
            var raised = Listen(session);
            GroomerDriverTests.Step(session, At(12, 3, 19, 1), step);

            var skipped = session.Grooming.CurrentRun.SkippedSlopeIds;
            Assert.That(raised.Count, Is.EqualTo(1));
            var f = raised[0];
            Assert.That(f.Reason, Is.EqualTo(GroomingNightResult.NoDriver));
            var order = session.Grooming.Candidates().Select(c => c.SlopeId).Where(skipped.Contains).ToList();
            Assert.That(f.FirstSlopeId, Is.EqualTo(order[0]), "the first skipped slope in candidate order");
            Assert.That(f.OtherCount, Is.EqualTo(skipped.Count - 1));
            var slope = session.SlopeNetwork.FindSlope(f.FirstSlopeId);
            Assert.That(f.Location, Is.EqualTo(slope.Profile.PointAt(slope.Length * 0.5f)));
            Assert.That(skipped.All(id => session.Grooming.IsNotified(id, GroomingNightResult.NoDriver)), Is.True);
        }

        [Test]
        public void SameAtEveryStepSize()
        {
            string Run(int step)
            {
                var session = GroomingRunReportTests.Resort(14, 2, out _, mechanics: 1);
                var raised = Listen(session);
                GroomerDriverTests.Step(session, At(12, 5, 20), step);
                return string.Join(";", raised.Select(f => $"{f.FirstSlopeId}+{f.OtherCount}:{f.Reason}"))
                    + "|" + string.Join(";", session.Grooming.NotifiedFailures());
            }

            Assert.That(Run(60), Is.EqualTo(Run(1800)));
        }

        [Test]
        public void NotTwice_ForTheSameReason()
        {
            var session = GroomingRunReportTests.Resort(0, 1, out var slopes);
            var raised = Listen(session);
            GroomerDriverTests.Step(session, At(12, 3, 19, 1));
            Assert.That(raised.Count, Is.EqualTo(1));
            Assert.That(raised[0].Reason, Is.EqualTo(GroomingNightResult.NeedsWinch));
            Assert.That(raised[0].WinchInvented, Is.False);

            GroomerDriverTests.Step(session, At(12, 4, 19, 1));
            Assert.That(session.Grooming.Of(slopes[0].Id).LastNightResult, Is.EqualTo(GroomingNightResult.NeedsWinch), "skipped again");
            Assert.That(raised.Count, Is.EqualTo(1), "no second notification");
        }

        [Test]
        public void NewReasonForTheSameSlope_IsNotified()
        {
            var session = NightRunStepTests.Resort(14, out _, mechanics: 0);
            var raised = Listen(session);
            GroomerDriverTests.Step(session, At(12, 3, 19, 1));
            var noDriver = session.Grooming.CurrentRun.SkippedSlopeIds.ToList();
            Assert.That(raised.Single().Reason, Is.EqualTo(GroomingNightResult.NoDriver));

            new HireMechanicCommand().Execute(session);
            new HireMechanicCommand().Execute(session);
            GroomerDriverTests.Step(session, At(12, 4, 19, 1));
            var noTime = session.Grooming.CurrentRun.SkippedSlopeIds.Where(id => session.Grooming.Of(id).LastNightResult == GroomingNightResult.NoTimeLeft).ToList();
            Assert.That(noTime.Intersect(noDriver), Is.Not.Empty, "a slope notified for no driver is now skipped for no time left");
            Assert.That(raised.Count, Is.EqualTo(2));
            Assert.That(raised[1].Reason, Is.EqualTo(GroomingNightResult.NoTimeLeft));
        }

        [Test]
        public void SeveralSlopesOneReason_OneEventNamingTheFirst()
        {
            var session = GroomingRunReportTests.Resort(0, 3, out var slopes);
            var raised = Listen(session);
            GroomerDriverTests.Step(session, At(12, 3, 19, 1));

            Assert.That(raised.Count, Is.EqualTo(1));
            var first = session.Grooming.Candidates()[0].SlopeId;
            Assert.That(raised[0].FirstSlopeId, Is.EqualTo(first));
            Assert.That(raised[0].OtherCount, Is.EqualTo(2));
            Assert.That(slopes.All(s => session.Grooming.IsNotified(s.Id, GroomingNightResult.NeedsWinch)), Is.True);
        }

        [Test]
        public void DifferentReasons_OneEventEach()
        {
            var session = GroomingRunReportTests.Resort(1, 1, out _, mechanics: 0);
            var raised = Listen(session);
            GroomerDriverTests.Step(session, At(12, 3, 19, 1));

            Assert.That(raised.Select(f => f.Reason), Is.EquivalentTo(new[] { GroomingNightResult.NoDriver, GroomingNightResult.NeedsWinch }));
        }

        [Test]
        public void NoGarage_NoNotification()
        {
            var session = NightRunStepTests.Resort(2, out _, garage: false);
            var raised = Listen(session);
            GroomerDriverTests.Step(session, At(12, 3, 19, 1));

            Assert.That(raised, Is.Empty);
            Assert.That(session.Grooming.NotifiedFailures(), Is.Empty);
        }

        [Test]
        public void DemolishedSlope_DropsItsPairs()
        {
            var session = GroomingRunReportTests.Resort(0, 2, out var slopes);
            GroomerDriverTests.Step(session, At(12, 3, 19, 1));
            Assert.That(session.Grooming.NotifiedFailures().Count, Is.EqualTo(2));

            session.Demolish(new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Slope, slopes[0].Id));
            Assert.That(session.Grooming.NotifiedFailures().Select(p => p.SlopeId), Is.EqualTo(new[] { slopes[1].Id }));
        }
    }
}
