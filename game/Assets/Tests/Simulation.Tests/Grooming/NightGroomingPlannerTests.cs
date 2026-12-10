using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Grooming;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Night grooming run" and "Groomer kinds" (task 2.2).</summary>
    public sealed class NightGroomingPlannerTests
    {
        private const long Start = 0;
        private const long End = 13 * 3600;

        private static GroomingCandidate Slope(int id, long lastGroomed, double hectares, PisteColour colour = PisteColour.Blue, int level = 0,
            float2 at = default) =>
            new GroomingCandidate(id, colour, level, lastGroomed, hectares, at, at);

        private static GroomerSlot Groomer(int garage, int index, GroomerKind kind = GroomerKind.Standard, double readyAt = Start) =>
            new GroomerSlot(garage, index, kind, float2.zero, readyAt, End);

        private static NightGroomingRun Plan(IEnumerable<GroomingCandidate> slopes, params GroomerSlot[] groomers) =>
            NightGroomingPlanner.Plan(30, Start, End, slopes, groomers);

        [Test]
        public void OldestFirst_OneGroomerWithTimeForOneSlope()
        {
            var run = Plan(new[] { Slope(1, 32, 24.0), Slope(2, 30, 24.0) }, Groomer(1, 0));

            Assert.That(run.Grooms(2), Is.True, "A, last groomed on 1 December");
            Assert.That(run.Grooms(1), Is.False, "B, last groomed on 3 December");
            CollectionAssert.AreEqual(new[] { 1 }, run.SkippedSlopeIds);
        }

        [Test]
        public void SmallSlopeFillsTheGap()
        {
            // A winch groomer (1.5 ha/h) with 1 hour left: 2 ha needs 80 minutes, 1 ha needs 40.
            var run = Plan(new[] { Slope(1, 28, 2.0), Slope(2, 29, 1.0) }, Groomer(1, 0, GroomerKind.Winch, End - 3600));

            Assert.That(run.Grooms(1), Is.False);
            Assert.That(run.Grooms(2), Is.True);
        }

        [Test]
        public void TooBigForOneGarage_OldestGoFirstEachNight_AndMissedSlopesKeepAgeing()
        {
            // Each of the 2 groomers has time for one 30 ha slope per night; 3 slopes want grooming.
            var last = new Dictionary<int, long> { [1] = 30, [2] = 30, [3] = 30 };
            var groomed = new List<int[]>();
            for (var night = 31L; night <= 33; night++)
            {
                var run = NightGroomingPlanner.Plan(night, Start, End, last.Select(kv => Slope(kv.Key, kv.Value, 30.0)), new[] { Groomer(1, 0), Groomer(1, 1) });
                var done = last.Keys.Where(run.Grooms).OrderBy(i => i).ToArray();
                groomed.Add(done);
                foreach (var id in done)
                {
                    last[id] = night;
                }
            }

            CollectionAssert.AreEqual(new[] { 1, 2 }, groomed[0], "same age: lower id first");
            CollectionAssert.Contains(groomed[1], 3, "slope 3 missed a night and goes first");
            Assert.That(groomed[1].Length, Is.EqualTo(2));
            Assert.That(groomed.All(g => g.Length == 2), Is.True);
        }

        [Test]
        public void NoGarage_NothingIsGroomed()
        {
            var run = Plan(new[] { Slope(1, 30, 1.0) });
            Assert.That(run.Routes, Is.Empty);
            CollectionAssert.AreEqual(new[] { 1 }, run.SkippedSlopeIds);
        }

        [Test]
        public void StandardGroomers_DoNotGetABlackSlope()
        {
            var run = Plan(new[] { Slope(1, 30, 1.0, PisteColour.Black), Slope(2, 31, 1.0, PisteColour.Red, 1) }, Groomer(1, 0), Groomer(1, 1));
            Assert.That(run.Grooms(1), Is.False);
            Assert.That(run.Grooms(2), Is.True, "a red slope with moguls is groomed by its groomed colour");
            Assert.That(Plan(new[] { Slope(1, 30, 1.0, PisteColour.Black) }, Groomer(1, 0, GroomerKind.Winch)).Grooms(1), Is.True);
        }

        [Test]
        public void GroomingTime_1000By30Metres_TakesOneHour() =>
            Assert.That(NightGroomingPlanner.GroomingSeconds(1000 * 30 / 10_000.0, GroomerKind.Standard, 1.0), Is.EqualTo(3600.0).Within(1e-6));

        [Test]
        public void EarliestFinish_TravelAndHomeByEight()
        {
            var far = new float2(0f, 15_000f); // 1 hour's drive each way
            var near = new GroomingCandidate(1, PisteColour.Blue, 0, 30, 3.0, far, far);
            var run = NightGroomingPlanner.Plan(30, Start, End, new[] { near },
                new[] { new GroomerSlot(1, 0, GroomerKind.Standard, float2.zero, Start, End), new GroomerSlot(2, 0, GroomerKind.Standard, new float2(0f, 14_000f), Start, End) });

            var leg = run.RouteOf(2, 0).Legs.Single();
            Assert.That(leg.ArriveSeconds, Is.EqualTo(240.0).Within(1e-3), "1 km at 15 km/h is 4 minutes");
            Assert.That(leg.GroomEndSeconds, Is.EqualTo(3840.0).Within(1e-3));
            Assert.That(run.RouteOf(1, 0).Legs, Is.Empty);
            Assert.That(run.Routes.All(r => r.HomeAtSeconds <= End), Is.True);
        }

        [Test]
        public void SameState_SamePlan()
        {
            var slopes = Enumerable.Range(1, 12).Select(i => Slope(i, 30 - i % 3, 2.0 + i % 5, PisteColour.Blue, 0, new float2(i * 300f, 0f))).ToArray();
            string Describe(NightGroomingRun r) => string.Join(";", r.Routes.Select(x => x.GarageId + "." + x.Index + ":" +
                string.Join(",", x.Legs.Select(l => l.SlopeId + "@" + l.GroomEndSeconds.ToString("R")))));

            Assert.That(Describe(Plan(slopes, Groomer(2, 1), Groomer(1, 0), Groomer(2, 0))),
                Is.EqualTo(Describe(Plan(slopes.Reverse(), Groomer(1, 0), Groomer(2, 0), Groomer(2, 1)))));
        }

        [Test]
        public void Session_SwitchedOffSlopeAndNoGarage_AreNotPlanned()
        {
            var session = GroomingTestWorld.Session(GroomingTestWorld.At(12, 3, 11));
            var slope = GroomingTestWorld.BuildSlope(session);
            var run = session.Grooming.PlanRun(GroomingTestWorld.Day(12, 3));
            Assert.That(run.Grooms(slope.Id), Is.False);
            CollectionAssert.AreEqual(new[] { slope.Id }, run.SkippedSlopeIds);
            Assert.That(run.StartSeconds, Is.EqualTo(GroomingTestWorld.At(12, 3, 19)));
            Assert.That(run.EndSeconds, Is.EqualTo(GroomingTestWorld.At(12, 4, 8)));
        }
    }
}
