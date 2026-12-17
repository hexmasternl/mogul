using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Grooming;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Night grooming run" with shared slopes (game-play-grooming-order task 4.1).</summary>
    public sealed class SharedSlopeTests
    {
        private const long Start = 0;
        private const long End = 13 * 3600;

        private static GroomingCandidate Slope(int id, long lastGroomedDay, double hectares, PisteColour colour = PisteColour.Blue) =>
            new GroomingCandidate(id, colour, 0, lastGroomedDay, hectares, float2.zero, float2.zero);

        private static GroomerSlot Groomer(int index, GroomerKind kind = GroomerKind.Standard) =>
            new GroomerSlot(1, index, kind, float2.zero, Start, End);

        [Test]
        public void TooBigForOneGroomer_TwoWinchGroomersShareIt()
        {
            var run = NightGroomingPlanner.Plan(30, Start, End, new[] { Slope(1, 25, 24.0, PisteColour.Black) },
                new[] { Groomer(0, GroomerKind.Winch), Groomer(1, GroomerKind.Winch) });

            var legs = run.Routes.SelectMany(r => r.Legs).ToList();
            Assert.That(legs.Count, Is.EqualTo(2));
            Assert.That(legs.All(l => l.SlopeId == 1 && l.LaneCount == 2 && l.Shared), Is.True);
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, legs.Select(l => l.Lane));
            Assert.That(legs.All(l => System.Math.Abs(l.GroomEndSeconds - l.ArriveSeconds - 8 * 3600.0) < 1e-6), Is.True, "12 ha each at 1.5 ha/h");
            Assert.That(run.Routes.All(r => r.HomeAtSeconds <= End), Is.True);
            Assert.That(run.SkippedSlopeIds, Is.Empty);
        }

        [Test]
        public void TooBigForTheWholeFleet_IsSkipped_AndTheNextIsStillPlanned()
        {
            // 48 ha: 16 hours for each of the two winch groomers.
            var run = NightGroomingPlanner.Plan(30, Start, End, new[] { Slope(1, 25, 48.0, PisteColour.Black), Slope(2, 26, 2.0) },
                new[] { Groomer(0, GroomerKind.Winch), Groomer(1, GroomerKind.Winch) });

            Assert.That(run.Grooms(1), Is.False);
            CollectionAssert.AreEqual(new[] { 1 }, run.SkippedSlopeIds);
            Assert.That(run.Grooms(2), Is.True);
        }

        [Test]
        public void SmallestTeamThatFits_GroomsIt()
        {
            // 45 ha: 15 hours alone, 7.5 hours each for two standard groomers.
            var run = NightGroomingPlanner.Plan(30, Start, End, new[] { Slope(1, 25, 45.0) }, new[] { Groomer(0), Groomer(1), Groomer(2) });

            Assert.That(run.RouteOf(1, 0).Legs.Single().LaneCount, Is.EqualTo(2));
            Assert.That(run.RouteOf(1, 1).Legs.Single().LaneCount, Is.EqualTo(2));
            Assert.That(run.RouteOf(1, 2).Legs, Is.Empty, "the third groomer is not needed");
        }

        [Test]
        public void TeamMembers_AreTakenByEarliestArrival()
        {
            // Groomer 0 starts 2 hours late; groomers 1 and 2 arrive first and share the slope.
            var run = NightGroomingPlanner.Plan(30, Start, End, new[] { Slope(1, 25, 45.0) },
                new[] { new GroomerSlot(1, 0, GroomerKind.Standard, float2.zero, Start + 7200, End), Groomer(1), Groomer(2) });

            Assert.That(run.RouteOf(1, 0).Legs, Is.Empty);
            Assert.That(run.RouteOf(1, 1).Legs.Single().Lane, Is.EqualTo(0));
            Assert.That(run.RouteOf(1, 2).Legs.Single().Lane, Is.EqualTo(1));
        }

        [Test]
        public void SmallSlopeFillsTheGap_StillHoldsWithOneGroomer()
        {
            var run = NightGroomingPlanner.Plan(30, Start, End, new[] { Slope(1, 28, 2.0), Slope(2, 29, 1.0) },
                new[] { new GroomerSlot(1, 0, GroomerKind.Winch, float2.zero, End - 3600, End) });

            Assert.That(run.Grooms(1), Is.False);
            Assert.That(run.Grooms(2), Is.True);
        }

        [Test]
        public void EverythingGroomed_WithEnoughCapacity()
        {
            var session = NightRunStepTests.Resort(7, out var slopes);
            session.SetSlopeGrooming(slopes[6].Id, false);

            GroomerDriverTests.Step(session, At(12, 4, 8));

            Assert.That(slopes.Take(6).All(s => session.Grooming.Of(s.Id).LastGroomedDay == Day(12, 3)), Is.True, "all 6 groomed");
            Assert.That(session.Grooming.Of(slopes[6].Id).EverGroomed, Is.False, "grooming off");
        }
    }
}
