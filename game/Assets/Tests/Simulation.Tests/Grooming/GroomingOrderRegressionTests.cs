using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>
    /// Reproduces issue #138 (game-play-grooming-order task 1.1): night grooming skips slopes and doesn't groom the
    /// slope groomed longest ago first. What these tests found on <c>development</c> before the fix:
    /// <list type="bullet">
    /// <item><see cref="SameNight_TheSlopeFinishedEarlier_GoesFirst"/> FAILS: candidates were sorted by last groomed
    /// <em>day</em>, so slopes groomed in the same night tied and the lowest slope id always went first.</item>
    /// <item><see cref="TooBigBlackSlope_IsGroomed_WithinThreeNights"/> FAILS: a black slope too big for one winch
    /// groomer's night fit no single groomer and was skipped every night, for good. (Planned night by night through
    /// <see cref="NightGroomingPlanner"/>, because the test terrains are too small and too gentle for a 2.4 km black
    /// slope.)</item>
    /// <item><see cref="DemolishOneBuildOne_RecordsFollowTheSlopes"/> passes: <c>GameSession.BuildSlope</c> tracks the new
    /// slope itself, so the count-only <c>Sync()</c> never got to miss it through the public API; the count check would
    /// only miss a slope added to the network without <c>Track</c>. Kept as a guard for the id-based sync.</item>
    /// <item><see cref="SeveralNights_EverySlopeWithGroomingOn_IsGroomed"/> passes: with enough groomers nothing is
    /// skipped; no further root cause was found.</item>
    /// </list>
    /// </summary>
    public sealed class GroomingOrderRegressionTests
    {
        /// <summary>
        /// A valley with a garage and <paramref name="mechanics"/> mechanics at (1200, 150), clock at 28 November 10:00
        /// while the slopes are built and 3 December 18:00 when returned. Each slope is (x, top z, width).
        /// </summary>
        private static GameSession Resort(int mechanics, out List<Slope> built, params (float X, float Top, float Width)[] slopes)
        {
            var session = GameSession.FromMap(MaintenanceTestWorld.ValleyAndSlope(), new MapCover());
            session.InPlayArea = _ => true;
            session.Calendar.Set(At(11, 28, 10));
            built = new List<Slope>();
            foreach (var s in slopes)
            {
                built.Add(BuildSlope(session, s.X, s.Top, 600f, s.Width));
            }

            var g = MaintenanceTestWorld.Garage(session, GroomerDriverTests.GarageA);
            for (var i = 0; i < mechanics; i++)
            {
                new Mogul.Simulation.Maintenance.HireMechanicCommand(g.Id).Execute(session);
            }

            session.Calendar.Set(At(12, 3, 18));
            return session;
        }

        [Test]
        public void SameNight_TheSlopeFinishedEarlier_GoesFirst()
        {
            // Slope 1: 900 m × 80 m (7.2 ha, 2.4 h); slope 2: 400 m × 30 m (1.2 ha, 0.4 h). Both groomers start at 19:00,
            // one per slope, so slope 2 is finished well before slope 1.
            var session = Resort(2, out var slopes, (300f, 1500f, 80f), (420f, 1000f, 30f));
            GroomerDriverTests.Step(session, At(12, 4, 9));

            var big = session.Grooming.Of(slopes[0].Id);
            var small = session.Grooming.Of(slopes[1].Id);
            Assert.That(big.EverGroomed && small.EverGroomed, Is.True, "both groomed in the night of 3 December");
            Assert.That(small.GroomedAtSeconds, Is.LessThan(big.GroomedAtSeconds), "the small slope was finished first");

            CollectionAssert.AreEqual(new[] { slopes[1].Id, slopes[0].Id }, session.Grooming.Candidates().Select(c => c.SlopeId).ToArray(),
                "the slope groomed longest ago (the earlier finish) goes first, not the lower id");
        }

        [Test]
        public void TooBigBlackSlope_IsGroomed_WithinThreeNights()
        {
            // 3,000 m × 80 m = 24 ha: 16 h for one winch groomer (1.5 ha/h), longer than the 13 h night.
            const long start = 0, end = 13 * 3600;
            var last = new Dictionary<int, long> { [1] = 29, [2] = 30, [3] = 30 };
            var area = new Dictionary<int, double> { [1] = 24.0, [2] = 2.0, [3] = 2.0 };
            var colour = new Dictionary<int, PisteColour> { [1] = PisteColour.Black, [2] = PisteColour.Blue, [3] = PisteColour.Red };
            var groomers = new[]
            {
                new GroomerSlot(1, 0, GroomerKind.Winch, float2.zero, start, end), new GroomerSlot(1, 1, GroomerKind.Winch, float2.zero, start, end),
            };
            var groomedBig = false;
            for (var night = 31L; night <= 33; night++)
            {
                var candidates = last.Select(kv => new GroomingCandidate(kv.Key, colour[kv.Key], 0, kv.Value, area[kv.Key], float2.zero, float2.zero));
                var run = NightGroomingPlanner.Plan(night, start, end, candidates, groomers);
                groomedBig |= run.Grooms(1);
                foreach (var id in last.Keys.Where(run.Grooms).ToList())
                {
                    last[id] = night;
                }
            }

            Assert.That(groomedBig, Is.True, "the big black slope is groomed by the two winch groomers together");
        }

        [Test]
        public void DemolishOneBuildOne_RecordsFollowTheSlopes()
        {
            var session = Resort(2, out var slopes, (300f, 1500f, 30f), (420f, 1500f, 30f), (540f, 1500f, 30f));
            Assert.That(session.Grooming.Slopes.Count(), Is.EqualTo(3));

            Assert.That(session.Demolish(new StructureRef(StructureKind.Slope, slopes[1].Id)), Is.EqualTo(Mogul.Simulation.Demolition.DemolitionOutcome.Removed));
            var fresh = BuildSlope(session, 660f, 1500f, 600f, 30f);

            Assert.That(session.Grooming.Of(slopes[1].Id), Is.Null, "the demolished slope's record is dropped");
            Assert.That(session.Grooming.Of(fresh.Id), Is.Not.Null, "the new slope has a record");
            Assert.That(session.Grooming.Of(fresh.Id).GroomingOn, Is.True);
            CollectionAssert.AreEquivalent(session.SlopeNetwork.Slopes.Select(s => s.Id), session.Grooming.Slopes.Select(g => g.SlopeId));
            Assert.That(session.Grooming.Candidates().Select(c => c.SlopeId), Does.Contain(fresh.Id));
        }

        [Test]
        public void SeveralNights_EverySlopeWithGroomingOn_IsGroomed()
        {
            // Mixed sizes; slopes 2 and 5 have grooming off. Two driven groomers have time for all of them every night.
            var session = Resort(2, out var slopes, (300f, 1500f, 30f), (420f, 1200f, 60f), (540f, 1500f, 80f), (660f, 900f, 30f),
                (780f, 1300f, 40f), (900f, 1100f, 50f));
            session.SetSlopeGrooming(slopes[1].Id, false);
            session.SetSlopeGrooming(slopes[4].Id, false);
            var order = new List<int>();
            session.Grooming.SlopeGroomed += order.Add;

            GroomerDriverTests.Step(session, At(12, 6, 9));

            foreach (var s in slopes)
            {
                var g = session.Grooming.Of(s.Id);
                var on = s != slopes[1] && s != slopes[4];
                Assert.That(g.EverGroomed, Is.EqualTo(on), "slope " + s.Id + " groomed in order " + string.Join(",", order));
                if (on)
                {
                    Assert.That(g.LastGroomedDay, Is.EqualTo(Day(12, 5)), "slope " + s.Id + " groomed every night");
                }
            }

            Assert.That(order.Count, Is.EqualTo(4 * 3), "4 slopes in each of 3 nights");
        }
    }
}
