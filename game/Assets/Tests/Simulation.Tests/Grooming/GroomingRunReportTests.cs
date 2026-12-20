using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Lifts;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>grooming-run-report "Last run report" (game-ui-grooming-run-report tasks 1.1, 1.2).</summary>
    public sealed class GroomingRunReportTests
    {
        /// <summary>Where the hill turns from 12° (standard groomers can groom it) to 32° (black) along x (m).</summary>
        private const float SteepFrom = 960f;

        /// <summary>The valley, then a hill at 12° west of <see cref="SteepFrom"/> and 32° east of it.</summary>
        public static Mogul.Simulation.Terrain.HeightField Field() => ChairLiftTestLines.Field((x, z) =>
            1400f + math.max(0f, z - MaintenanceTestWorld.SlopeFrom) * math.tan(math.radians(x >= SteepFrom ? 32f : 12f)));

        /// <summary>
        /// A valley with a garage and <paramref name="mechanics"/> mechanics, <paramref name="gentle"/> 900 m × 60 m slopes on
        /// the 12° part of the hill and <paramref name="black"/> black slopes on the 32° part; clock at 3 December 18:00.
        /// </summary>
        public static GameSession Resort(int gentle, int black, out List<Slope> built, bool garage = true, int mechanics = 2)
        {
            var session = GameSession.FromMap(Field(), new MapCover());
            session.InPlayArea = _ => true;
            session.Calendar.Set(At(11, 28, 10));
            built = new List<Slope>();
            for (var i = 0; i < gentle; i++)
            {
                built.Add(BuildSlope(session, 300f + i * 120f, 1500f, 600f, 60f));
            }

            for (var i = 0; i < black; i++)
            {
                built.Add(BuildSlope(session, SteepFrom + 120f + i * 120f, 1100f, 600f, 40f));
            }

            if (garage)
            {
                var g = MaintenanceTestWorld.Garage(session, new float2(1200f, 150f));
                for (var i = 0; i < mechanics; i++)
                {
                    new Mogul.Simulation.Maintenance.HireMechanicCommand(g.Id).Execute(session);
                }
            }

            session.Calendar.Set(At(12, 3, 18));
            return session;
        }

        private static List<(int SlopeId, GroomingNightResult Result)> Entries(GameSession session) =>
            session.Grooming.LastRunReport.Entries.Select(e => (e.SlopeId, e.Result)).ToList();

        [Test]
        public void ReportAfterANight_ListsTheSlopesWithGroomingOn()
        {
            var session = NightRunStepTests.Resort(3, out var slopes);
            session.SetSlopeGrooming(slopes[2].Id, false);
            GroomerDriverTests.Step(session, At(12, 4, 8, 1));

            var report = session.Grooming.LastRunReport;
            Assert.That(report, Is.Not.Null);
            Assert.That(report.Entries.Select(e => e.SlopeId), Is.EquivalentTo(new[] { slopes[0].Id, slopes[1].Id }), "slope 3 has grooming off");
            Assert.That(report.Entries.All(e => e.Completed), Is.True);
        }

        [Test]
        public void ReportFollowsTheCandidateOrder()
        {
            var session = NightRunStepTests.Resort(14, out _);
            GroomerDriverTests.Step(session, At(12, 3, 18, 59));
            var order = session.Grooming.Candidates().Select(c => c.SlopeId).ToList();
            GroomerDriverTests.Step(session, At(12, 4, 8, 1));

            Assert.That(session.Grooming.LastRunReport.Entries.Select(e => e.SlopeId), Is.EqualTo(order));
            Assert.That(session.Grooming.LastRunReport.Entries.Any(e => !e.Completed && e.Result == GroomingNightResult.NoTimeLeft), Is.True);
        }

        [Test]
        public void BlackSlopeWithoutAWinchGroomer_FailsWithNeedsAWinchGroomer()
        {
            var session = Resort(1, 1, out var slopes);
            Assert.That(slopes[1].SteepnessColour, Is.EqualTo(PisteColour.Black));
            GroomerDriverTests.Step(session, At(12, 4, 8, 1));

            Assert.That(Entries(session), Does.Contain((slopes[1].Id, GroomingNightResult.NeedsWinch)));
            Assert.That(Entries(session), Does.Contain((slopes[0].Id, GroomingNightResult.Groomed)));
            Assert.That(session.Grooming.LastRunReport.Entries.Single(e => e.SlopeId == slopes[1].Id).Completed, Is.False);
        }

        [Test]
        public void DuringTheNextRun_TheReportStaysLastNights()
        {
            var session = NightRunStepTests.Resort(2, out var slopes);
            GroomerDriverTests.Step(session, At(12, 4, 8, 1));
            var lastNight = session.Grooming.LastRunReport;
            Assert.That(session.Grooming.RunInProgress, Is.False);

            session.SetSlopeGrooming(slopes[1].Id, false);
            GroomerDriverTests.Step(session, At(12, 4, 22));
            Assert.That(session.Grooming.RunInProgress, Is.True);
            Assert.That(session.Grooming.LastRunReport, Is.SameAs(lastNight));
            Assert.That(lastNight.Entries.Count, Is.EqualTo(2));

            GroomerDriverTests.Step(session, At(12, 5, 8, 1));
            Assert.That(session.Grooming.RunInProgress, Is.False);
            Assert.That(session.Grooming.LastRunReport, Is.Not.SameAs(lastNight));
            Assert.That(session.Grooming.LastRunReport.Entries.Select(e => e.SlopeId), Is.EqualTo(new[] { slopes[0].Id }));
        }

        [Test]
        public void DemolishedSlope_LeavesTheReport()
        {
            var session = Resort(1, 1, out var slopes);
            GroomerDriverTests.Step(session, At(12, 4, 8, 1));
            Assert.That(Entries(session), Does.Contain((slopes[1].Id, GroomingNightResult.NeedsWinch)));

            var demolished = session.Demolish(new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Slope, slopes[1].Id));
            Assert.That(demolished, Is.EqualTo(Mogul.Simulation.Demolition.DemolitionOutcome.Removed));
            Assert.That(session.Grooming.LastRunReport.Entries.Select(e => e.SlopeId), Is.EqualTo(new[] { slopes[0].Id }));
        }

        [Test]
        public void DemolishedDuringTheRun_LeftOutOfTheMorningReport()
        {
            var session = NightRunStepTests.Resort(3, out var slopes);
            GroomerDriverTests.Step(session, At(12, 3, 19, 1));
            session.Demolish(new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Slope, slopes[2].Id));
            GroomerDriverTests.Step(session, At(12, 4, 8, 1));

            Assert.That(session.Grooming.LastRunReport.Entries.Select(e => e.SlopeId), Has.No.Member(slopes[2].Id));
            Assert.That(session.Grooming.LastRunReport.Entries.Count, Is.EqualTo(2));
        }

        [Test]
        public void NewGame_NoReport()
        {
            var session = NightRunStepTests.Resort(2, out _);
            Assert.That(session.Grooming.LastRunReport, Is.Null);
            Assert.That(session.Grooming.RunInProgress, Is.False);

            GroomerDriverTests.Step(session, At(12, 3, 23));
            Assert.That(session.Grooming.LastRunReport, Is.Null, "no run has ended yet");
        }
    }
}
