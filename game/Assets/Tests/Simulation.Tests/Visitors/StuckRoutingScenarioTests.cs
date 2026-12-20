using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// A game day on the layout of issue #179 (game-play-visitor-stuck-routing 7.2, in place of the manual check in the
    /// Game scene): nobody gets stuck, visitors ski on from a zone on another slope's run and queue at a T-bar reached
    /// through an overlapping zone; with the green slope closed, beginners ski the red one slowly and complain.
    /// </summary>
    public sealed class StuckRoutingScenarioTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour) => VisitorSystem.At(Day, hour);

        private static NetworkPlace[] Places() => new[]
        {
            VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y), VisitorTestWorld.Lot(1, VisitorSim.LotAt.x, VisitorSim.LotAt.y),
        };

        /// <summary>
        /// Lift 1 with blue slope 1 straight down to its base; blue slope 5 from its top ending in ordinary zone 4 on slope
        /// 1's run; blue slope 2 from its top ending in zone 6, whose only way on is T-bar 2, its entrance in overlapping
        /// zone 7; the T-bar's top (zone 8) has blue slope 3 down to the valley.
        /// </summary>
        private static ResortNetwork IssueLayout() =>
            ResortNetworkBuilder.Build(new[] { VisitorTestWorld.Lift(1, 1000f, 300f, 900f), VisitorTestWorld.Lift(2, 1260f, 610f, 900f) },
                new FakeSlopes().Zone(1, 1000f, 908f).Zone(2, 1000f, 290f).Zone(4, 1000f, 628f).Zone(6, 1200f, 600f).Zone(7, 1250f, 600f)
                    .Zone(8, 1260f, 908f)
                    .Slope(1, PisteColour.Blue, 1, 2).SlopeVia(5, PisteColour.Blue, 1, 4, new float2(1160f, 780f))
                    .Slope(2, PisteColour.Blue, 1, 6).Slope(3, PisteColour.Blue, 8, 2),
                Places(), VisitorTestWorld.InValley);

        private static (VisitorSystem, FixedVisitorWorld) Guests(ResortNetwork network, int groups, VisitorSkill skill)
        {
            var (system, world) = VisitorSim.HotelWorld(200, network);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            for (var i = 0; i < groups; i++)
            {
                system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, 7, At(7.0));
            }

            foreach (var v in system.Registry.All)
            {
                v.Skill = skill;
            }

            return (system, world);
        }

        [Test]
        public void AGameDayOnTheIssuesLayout_LeavesNobodyStuck_AndUsesBothWaysOn()
        {
            var (system, world) = Guests(IssueLayout(), 10, VisitorSkill.Intermediate);
            var net = world.Network;
            var raised = new List<Notification>();
            system.Raised += raised.Add;
            var queuedAt = new HashSet<int>();
            var onFromZone4 = new HashSet<int>();
            var fromZone6 = new HashSet<int>();
            VisitorSim.Run(system, world, At(8.0), At(16.5), 2, _ =>
            {
                foreach (var pair in system.Queues)
                {
                    if (pair.Value.Count > 0)
                    {
                        queuedAt.Add(pair.Key);
                    }
                }

                foreach (var v in system.Registry.All)
                {
                    Assert.AreNotEqual(VisitorState.Stuck, v.State, "nobody gets stuck");
                    if (v.State == VisitorState.Riding && net.Edge(v.Edge) is { Kind: NetworkEdgeKind.Ride } ride)
                    {
                        queuedAt.Add(ride.RefId); // boarded from the queue
                    }

                    var e = net.Edge(v.Edge);
                    if (e == null)
                    {
                        continue;
                    }

                    if (v.State == VisitorState.Skiing && e.From == net.Zone(4) && e.RefId == 1)
                    {
                        onFromZone4.Add(v.Id);
                    }

                    if (e.From == net.Zone(6))
                    {
                        fromZone6.Add(v.Id);
                    }
                }
            });

            Assert.IsFalse(raised.Any(n => n.Severity == NotificationSeverity.Urgent), "no stuck notification");
            Assert.IsTrue(queuedAt.Contains(1) && queuedAt.Contains(2),
                $"visitors queued at lift 1 and at the T-bar (lifts {string.Join(",", queuedAt)}, zone 4 {onFromZone4.Count}, zone 6 {fromZone6.Count})");
            Assert.Greater(onFromZone4.Count, 0, "visitors skied on along slope 1 from zone 4");
            Assert.Greater(fromZone6.Count, 0, "visitors went on from zone 6 through the overlapping zone");
        }

        [Test]
        public void ClosingTheGreenSlope_SendsBeginnersDownTheRedSlowly_WithAComplaint()
        {
            var network = ResortNetworkBuilder.Build(new[] { VisitorTestWorld.Lift(1, 1000f, 300f, 900f) },
                VisitorTestWorld.LoopZones().Slope(1, PisteColour.Green, 1, 2).Slope(2, PisteColour.Red, 1, 2), Places(), VisitorTestWorld.InValley);
            var (system, world) = Guests(network, 4, VisitorSkill.Beginner);
            var closed = false;
            system.SlopeClosed = id => closed && id == 1;
            var slowOnRed = 0;
            var lastAlong = new Dictionary<int, float>();
            VisitorSim.Run(system, world, At(8.0), At(10.0), 1, t =>
            {
                closed = t >= At(9.0);
                foreach (var v in system.Registry.All)
                {
                    Assert.AreNotEqual(VisitorState.Stuck, v.State, "nobody gets stuck");
                    var onRed = v.State == VisitorState.Skiing && network.Edge(v.Edge)?.RefId == 2;
                    if (onRed && lastAlong.TryGetValue(v.Id, out var before) && v.Along > before)
                    {
                        Assert.LessOrEqual(v.Along - before, system.Tuning.SkiSpeed(VisitorSkill.Beginner) * system.Tuning.TooDifficultPace * 1.01f,
                            "the red slope is skied at half pace");
                        slowOnRed++;
                    }

                    lastAlong[v.Id] = onRed ? v.Along : float.MaxValue;
                }
            });

            Assert.Greater(slowOnRed, 0, "beginners skied the red slope after the green one closed");
            var feed = system.Feed.Top(At(10.0), false);
            Assert.IsTrue(feed.Any(x => x.Kind == ThoughtKind.TooDifficult), "'is too difficult' appears in the visitor feed");
            Assert.AreEqual("Slope 2 is too difficult", ThoughtKinds.Summary(ThoughtKind.TooDifficult, "Slope 2"));
        }
    }
}
