using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Economy.ResortValue;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// The lift-queues integration day at simulation level (game-play-lift-queues 6.1): a valley end zone with a short,
    /// near 300 p/h lift A and a longer 600 p/h lift B further away, both up to one wide top zone with a blue run back
    /// down, and 500 guests sent out at 08:00. Steps like the session at Play: 6 game seconds and 0.1 motion seconds.
    /// </summary>
    public sealed class LiftQueueScenarioTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        [Test]
        public void ABusyDay_QueuesInLanes_SpreadsToTheSecondLift_WarnsOnce_AndFeedsTheNightsLiftService()
        {
            var lifts = new[]
            {
                new NetworkLift(1, "Lift A", new float2(1000f, 270f), new float2(1000f, 700f), 300f, 3f), // 20 m from zone 2, 430 m long
                new NetworkLift(2, "Lift B", new float2(1150f, 290f), new float2(1150f, 908f), 600f, 3f), // 150 m away, 618 m long
            };
            var slopes = new FakeSlopes().Zone(1, 1050f, 800f, 500f).Zone(2, 1000f, 290f).Slope(1, PisteColour.Blue, 1, 2);
            var network = ResortNetworkBuilder.Build(lifts, slopes, new[] { VisitorTestWorld.Hotel(1, 1000f, 200f) }, VisitorTestWorld.InValley);
            Assert.IsTrue(network.LiftAllowed(1, VisitorSkill.Intermediate) && network.LiftAllowed(2, VisitorSkill.Intermediate), "both lifts lead to the run");
            var (system, world) = VisitorSim.HotelWorld(1000, network);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            var raised = new List<Notification>();
            system.Raised += raised.Add;

            var now = VisitorSystem.At(Day, 8.0);
            var guests = new List<Visitor>();
            while (guests.Count < 500)
            {
                var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, 3, now);
                foreach (var id in g.Members)
                {
                    var v = system.Registry.Find(id);
                    v.Skill = VisitorSkill.Intermediate;
                    system.DropAt(world, id, network.Zone(2), now);
                    guests.Add(v);
                }
            }

            Assert.Greater(guests.Count(v => network.Nodes[v.Node].Kind == NetworkNodeKind.LiftBase && network.Nodes[v.Node].RefId == 2), 0,
                "a crowd arriving at once spreads: some head for lift B");
            var ridersPerLift =new SortedDictionary<int, HashSet<int>> { [1] = new HashSet<int>(), [2] = new HashSet<int>() };
            var maxWait = new SortedDictionary<int, int> { [1] = 0, [2] = 0 };
            var badgeSeen = false;
            var lanesChecked = 0;
            var end = VisitorSystem.At(Day + 1, 0.5); // past the 21:00 close and the midnight night
            for (var steps = 0; now < end; steps++)
            {
                system.Step(world, now, now + 6, 0.1);
                now += 6;
                foreach (var v in guests)
                {
                    if (v.State == VisitorState.Riding && v.LiftId > 0)
                    {
                        ridersPerLift[v.LiftId].Add(v.Id);
                    }
                }

                foreach (var id in new[] { 1, 2 })
                {
                    maxWait[id] = math.max(maxWait[id], system.QueueStats.WaitOf(id));
                    badgeSeen |= Mogul.UI.Game.LiftWaitBadges.BandOf(system.QueueStats.WaitOf(id)) > 0;
                }

                // Every game hour during lift hours: queued visitors stand on (or walk up to) their own lane place.
                if (steps % 600 == 0 && VisitorSystem.HourOf(now) is > 10.5 and < 16.0 && system.Queues.TryGetValue(1, out var queue) && queue.Count > 1)
                {
                    // Newcomers still walk in from the base station; everyone else stands on their own place.
                    var settled = queue.Select((id, i) => (system.Registry.Find(id).Position, Place: QueuePlaces.Position(lifts[0], i, system.Tuning)))
                        .Where(x => math.distance(x.Position, x.Place) < 1.51f).ToList();
                    Assert.GreaterOrEqual(settled.Count, queue.Count * 0.8f, $"most of the {queue.Count} queued at A stand on or by their place at {VisitorSystem.HourOf(now):0.00}");
                    Assert.AreEqual(settled.Count, settled.Select(x => x.Place).Distinct().Count(), "every place is its own");
                    lanesChecked++;
                }
            }

            var stats = system.QueueStats;
            var warnings = raised.Where(n => n.Severity == NotificationSeverity.Warning && n.Title.StartsWith("Queue at ")).ToList();
            TestContext.WriteLine($"riders: A {ridersPerLift[1].Count}, B {ridersPerLift[2].Count}; max wait A {maxWait[1]} min, B {maxWait[2]} min; "
                                  + $"warnings [{string.Join(", ", warnings.Select(w => w.Title + " @" + VisitorSystem.HourOf((long)w.RaisedAtGameTime).ToString("0.00")))}]; "
                                  + $"average wait yesterday {stats.AverageWaitYesterday:0.00} min over {stats.YesterdayBoardings} boardings");

            Assert.Greater(lanesChecked, 0, "the queue was checked in lanes");
            Assert.IsTrue(badgeSeen, "a lift reached a badge wait (5 min or more)");
            Assert.Greater(ridersPerLift[1].Count, 0, "the near lift carried visitors");
            Assert.Greater(ridersPerLift[2].Count, 0, "visitors spread to the second lift");
            foreach (var w in warnings)
            {
                var lift = lifts.First(l => w.Title.StartsWith("Queue at " + l.Name + ": "));
                Assert.AreEqual(lift.Entrance, w.WorldFocus, "Show me goes to the base station");
            }

            Assert.LessOrEqual(warnings.Count(w => w.Title.StartsWith("Queue at Lift A")), 3, "at most one warning per busy spell");
            if (maxWait[1] >= 20 || maxWait[2] >= 20)
            {
                Assert.Greater(warnings.Count, 0, "a 20+ min queue held for an hour warns");
            }

            // The night's Lift service uses yesterday's average wait.
            Assert.IsTrue(stats.AverageWaitYesterday.HasValue, "the day closed at 21:00");
            var provider = new LiftServiceProvider(new FixedLifts(960f, 1f), () => stats.AverageWaitYesterday);
            var score = Factors.Score(provider, 400f, Factors.Segment(SkillProfile.Intermediate));
            var expected = 80f * LiftServiceProvider.QueueMultiplierFor(stats.AverageWaitYesterday, Factors.Tuning);
            Assert.AreEqual(expected, score, 1e-3f);
        }
    }
}
