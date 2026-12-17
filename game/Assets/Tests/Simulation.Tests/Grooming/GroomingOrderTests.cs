using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Grooming;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Night grooming run" order and "Slopes take turns" (game-play-grooming-order task 2.1).</summary>
    public sealed class GroomingOrderTests
    {
        private const long Start = 0;
        private const long End = 13 * 3600;

        private static GroomingCandidate Slope(int id, long lastGroomedSeconds, double hectares) =>
            new GroomingCandidate(id, PisteColour.Blue, 0, GroomingRules.GroomingDayAt(lastGroomedSeconds), hectares, float2.zero, float2.zero,
                lastGroomedSeconds);

        private static GroomerSlot Groomer(int index) => new GroomerSlot(1, index, GroomerKind.Standard, float2.zero, Start, End);

        [Test]
        public void OldestFirst()
        {
            // 24 ha takes 8 hours: time for one slope.
            var run = NightGroomingPlanner.Plan(Day(12, 3), At(12, 3, 19), At(12, 4, 8),
                new[] { Slope(1, At(12, 3, 23), 24.0), Slope(2, At(12, 1, 23), 24.0) },
                new[] { new GroomerSlot(1, 0, GroomerKind.Standard, float2.zero, At(12, 3, 19), At(12, 4, 8)) });

            Assert.That(run.Grooms(2), Is.True, "A, last groomed on 1 December");
            Assert.That(run.Grooms(1), Is.False, "B, last groomed on 3 December");
        }

        [Test]
        public void SameNight_EarlierFinishGoesFirst()
        {
            var run = NightGroomingPlanner.Plan(Day(12, 4), At(12, 4, 19), At(12, 5, 8),
                new[] { Slope(1, At(12, 4, 3, 40), 24.0), Slope(2, At(12, 3, 20, 10), 24.0) },
                new[] { new GroomerSlot(1, 0, GroomerKind.Standard, float2.zero, At(12, 4, 19), At(12, 5, 8)) });

            Assert.That(run.Grooms(2), Is.True, "groomed at 20:10");
            Assert.That(run.Grooms(1), Is.False, "groomed at 03:40 the same night");
        }

        [Test]
        public void Compare_IgnoresMogulLevel_AndBreaksTiesByLowerId()
        {
            var a = new GroomingCandidate(2, PisteColour.Blue, 0, 30, 1.0, float2.zero, float2.zero, 1000);
            var b = new GroomingCandidate(1, PisteColour.Blue, 3, 30, 1.0, float2.zero, float2.zero, 1000);
            Assert.That(GroomingCandidate.Compare(b, a), Is.LessThan(0));
            Assert.That(new GroomingCandidate(1, PisteColour.Blue, 0, 30, 1.0, float2.zero, float2.zero).LastGroomedSeconds,
                Is.EqualTo(GroomingRules.AtLocal(30, 0)), "unknown moment: 00:00 on the last groomed date");
        }

        [Test]
        public void NeverGroomed_CountsFromItsBuild()
        {
            var session = Session(At(11, 28, 10));
            var b = BuildSlope(session, 400f);
            session.Calendar.Set(At(12, 2, 11));
            var a = BuildSlope(session, 800f);
            var groomedB = session.Grooming.Of(b.Id);
            groomedB.LastGroomedDay = Day(12, 2);
            groomedB.EverGroomed = true;
            groomedB.GroomedAtSeconds = At(12, 2, 22);
            session.Calendar.Set(At(12, 3, 12));

            var order = session.Grooming.Candidates().Select(c => c.SlopeId).ToArray();

            CollectionAssert.AreEqual(new[] { a.Id, b.Id }, order, "A, never groomed and built at 11:00, goes before B groomed at 22:00");
            Assert.That(session.Grooming.Candidates()[0].LastGroomedSeconds, Is.EqualTo(At(12, 2, 11)));
        }

        [Test]
        public void RotationWithShortCapacity_EverySlopeGroomedOnceInThreeNights()
        {
            // 6 equal slopes of 30 ha (10 hours each); 2 groomers with time for one slope each a night, and not enough left to share a third.
            var last = Enumerable.Range(1, 6).ToDictionary(i => i, i => At(11, 30, 10));
            var count = last.Keys.ToDictionary(i => i, _ => 0);
            for (var night = 0; night < 3; night++)
            {
                var day = Day(12, 1) + night;
                var start = GroomingRules.AtLocal(day, 19);
                var end = GroomingRules.AtLocal(day + 1, 8);
                var run = NightGroomingPlanner.Plan(day, start, end, last.Select(kv => Slope(kv.Key, kv.Value, 30.0)),
                    new[] { new GroomerSlot(1, 0, GroomerKind.Standard, float2.zero, start, end), new GroomerSlot(1, 1, GroomerKind.Standard, float2.zero, start, end) });
                foreach (var leg in run.Routes.SelectMany(r => r.Legs))
                {
                    count[leg.SlopeId]++;
                    last[leg.SlopeId] = (long)System.Math.Ceiling(leg.GroomEndSeconds);
                }
            }

            Assert.That(count.Values, Is.All.EqualTo(1), string.Join(",", count.Select(kv => kv.Key + ":" + kv.Value)));
        }
    }
}
