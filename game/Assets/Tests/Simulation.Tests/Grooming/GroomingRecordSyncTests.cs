using System.Linq;
using Mogul.Simulation.Demolition;
using Mogul.Simulation.Structures;
using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Grooming records follow the built slopes" (game-play-grooming-order task 3.1).</summary>
    public sealed class GroomingRecordSyncTests
    {
        [Test]
        public void DemolishOneBuildOne_TheNewSlopeHasARecord_AndIsPlanned()
        {
            var session = NightRunStepTests.Resort(3, out var slopes);
            Assert.That(session.Grooming.Slopes.Count(), Is.EqualTo(3));

            Assert.That(session.Demolish(new StructureRef(StructureKind.Slope, slopes[1].Id)), Is.EqualTo(DemolitionOutcome.Removed));
            Assert.That(session.Grooming.Of(slopes[1].Id), Is.Null, "dropped right after the demolition");
            var fresh = BuildSlope(session, 300f + 3 * 120f, 1500f, 600f, 60f);

            Assert.That(session.Grooming.Of(fresh.Id), Is.Not.Null);
            Assert.That(session.Grooming.Of(fresh.Id).GroomingOn, Is.True);
            CollectionAssert.AreEqual(session.SlopeNetwork.Slopes.Select(s => s.Id).OrderBy(i => i), session.Grooming.Slopes.Select(g => g.SlopeId));
            var run = session.Grooming.PlanRun(Day(12, 3));
            Assert.That(run.Grooms(fresh.Id) || run.SkippedSlopeIds.Contains(fresh.Id), Is.True, "slope 4 is a candidate in the next run");
            Assert.That(run.Grooms(slopes[1].Id) || run.SkippedSlopeIds.Contains(slopes[1].Id), Is.False);
        }

        [Test]
        public void UnchangedNetwork_KeepsTheSameRecords()
        {
            var session = NightRunStepTests.Resort(2, out var slopes);
            var first = session.Grooming.Of(slopes[0].Id);
            first.GroomingOn = false;
            Assert.That(session.Grooming.Of(slopes[0].Id), Is.SameAs(first));
            Assert.That(session.Grooming.Of(slopes[0].Id).GroomingOn, Is.False);
        }
    }
}
