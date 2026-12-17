using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Slopes;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Visitors ski on through a junction onto the host (game-play-slope-merging task 3.1).</summary>
    public sealed class MergedSlopeVisitorTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour) => VisitorSystem.At(Day, hour);

        /// <summary>
        /// The one-lift loop with a second slope: host slope 3 runs from the top zone down to the lift's queue, slope 5
        /// leaves the same top zone eastwards and ends at junction zone 4, 250 m along slope 3's run (z 628).
        /// </summary>
        private static ResortNetwork MergedLoop(PisteColour hostColour, PisteColour mergedColour, PisteColour wayOn, params NetworkPlace[] places) =>
            ResortNetworkBuilder.Build(new[] { VisitorTestWorld.Lift(1, 1000f, 300f, 900f) },
                VisitorTestWorld.LoopZones().Junction(4, 1000f, 628f, 3, 250f, wayOn)
                    .Slope(3, hostColour, 1, 2).SlopeVia(5, mergedColour, 1, 4, new float2(1160f, 780f)), places, VisitorTestWorld.InValley);

        [Test]
        public void QueryFromAJunction_TheHostIsEnteredAtItsDistance()
        {
            var net = MergedLoop(PisteColour.Blue, PisteColour.Blue, PisteColour.Blue);
            var junction = net.Zone(4);
            var handOver = net.Nodes[junction].Out.Select(i => net.Edges[i]).Single(e => e.Kind == NetworkEdgeKind.Slope);

            Assert.AreEqual(3, handOver.RefId, "the way on is slope 3");
            Assert.AreEqual(net.Zone(2), handOver.To, "down to slope 3's end zone");
            Assert.AreEqual(net.Slopes[3].OfficialStart + 250f, handOver.StartAlong, 0.01f, "entered 250 m along its run");
            Assert.AreEqual(net.Slopes[3].OfficialEnd - handOver.StartAlong, handOver.Length, 0.01f);
            var main = net.Edges.Single(e => e.Kind == NetworkEdgeKind.Slope && e.RefId == 3 && e.StartAlong < 0f);
            Assert.AreEqual(net.Zone(1), main.From, "the host keeps its own edge from its start zone");
        }

        [Test]
        public void MergedRun_ContinuesOnTheHostFromTheJunction_AndHostSkiersPassItWithoutStopping()
        {
            var (system, world) = VisitorSim.HotelWorld(40,
                MergedLoop(PisteColour.Blue, PisteColour.Blue, PisteColour.Blue, VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y),
                    VisitorTestWorld.Lot(1, VisitorSim.LotAt.x, VisitorSim.LotAt.y)));
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            for (var i = 0; i < 4; i++)
            {
                system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, 7, At(7.0));
            }

            foreach (var v in system.Registry.All)
            {
                v.Skill = VisitorSkill.Intermediate;
            }

            var net = world.Network;
            var host = net.Slopes[3];
            var junctionAlong = host.OfficialStart + 250f;
            var lastEdge = new Dictionary<int, NetworkEdge>();
            var lastAlong = new Dictionary<int, float>();
            var handOvers = 0;
            var hostEndsAfterAMerge = 0;
            var passedTheJunction = 0;
            var onHandOver = new HashSet<int>();

            VisitorSim.Run(system, world, At(8.0), At(12.0), 1, _ =>
            {
                foreach (var v in system.Registry.All)
                {
                    Assert.AreNotEqual(VisitorState.Stuck, v.State, "nobody gets stuck");
                    lastEdge.TryGetValue(v.Id, out var before);
                    var now = v.State == VisitorState.Skiing ? net.Edge(v.Edge) : null;
                    if (now != null && now.RefId == 3 && now.StartAlong >= 0f && (before == null || before != now))
                    {
                        Assert.IsNotNull(before, "the hand-over follows a run");
                        Assert.AreEqual(5, before.RefId, "straight from slope 5, without gliding to a lift");
                        Assert.AreEqual(junctionAlong, v.Along, StepTolerance, "joining slope 3 at the junction");
                        handOvers++;
                        onHandOver.Add(v.Id);
                    }

                    if (before != null && before.RefId == 3 && before.StartAlong >= 0f && now == null && onHandOver.Remove(v.Id))
                    {
                        Assert.GreaterOrEqual(lastAlong[v.Id] + StepTolerance, host.OfficialEnd, "reaching slope 3's official end point");
                        hostEndsAfterAMerge++;
                    }

                    if (now != null && now.RefId == 3 && now.StartAlong < 0f && before == now && lastAlong[v.Id] < junctionAlong && v.Along >= junctionAlong)
                    {
                        passedTheJunction++;
                    }

                    lastEdge[v.Id] = now;
                    lastAlong[v.Id] = v.Along;
                }
            });

            Assert.Greater(handOvers, 0, "visitors skied slope 5 on into slope 3");
            Assert.Greater(hostEndsAfterAMerge, 0, "and reached slope 3's end");
            Assert.Greater(passedTheJunction, 0, "visitors on slope 3 skied past the junction without stopping");
        }

        /// <summary>Twice the most a skier moves in one 1 s step (m): the tolerance of the per-step checks.</summary>
        private const float StepTolerance = 60f;

        [Test]
        public void BeginnerKeptOff_AGreenSlopeMergedIntoBlueIsBlue()
        {
            // Through the game's slope network: green on its own (5° hill), merged into a host that is blue below the junction.
            var field = SlopeJunctionColourTests.TwoPitches(700f, 5f, 15f);
            var network = SlopeJunctionTests.Host(field, out var host);
            var merged = SlopeJunctionTests.Merge(network, field, host, new float2(500f, 1000f), 200f);
            Assert.AreEqual(PisteColour.Green, merged.SteepnessColour);
            Assert.AreEqual(PisteColour.Blue, merged.Colour);

            var net = ResortNetworkBuilder.Build(System.Array.Empty<NetworkLift>(), new Mogul.Simulation.Visitors.SlopeNetworkSource(network), null);
            var edge = net.Edges.Single(e => e.Kind == NetworkEdgeKind.Slope && e.RefId == merged.Id);
            Assert.AreEqual(PisteColour.Blue, edge.Colour);
            Assert.IsFalse(VisitorSkills.CanSki(VisitorSkill.Beginner, edge.Colour), "a beginner does not choose the merged slope");
            Assert.IsTrue(VisitorSkills.CanSki(VisitorSkill.Novice, edge.Colour));
        }

        [Test]
        public void MogulledHostBelowTheJunction_RaisesTheHandOver()
        {
            var field = SlopeJunctionColourTests.TwoPitches(700f, 5f, 15f);
            var network = SlopeJunctionTests.Host(field, out var host);
            var merged = SlopeJunctionTests.Merge(network, field, host, new float2(500f, 1000f), 200f);

            var source = new Mogul.Simulation.Visitors.SlopeNetworkSource(network, null,
                (id, colour) => Mogul.Simulation.Grooming.GroomingRules.CurrentColour(colour, id == host.Id ? 1 : 0));
            var net = ResortNetworkBuilder.Build(System.Array.Empty<NetworkLift>(), source, null);
            var handOver = net.Edges.Single(e => e.Kind == NetworkEdgeKind.Slope && e.StartAlong >= 0f);

            Assert.AreEqual(net.Zone(merged.EndZoneId), handOver.From);
            Assert.AreEqual(PisteColour.Red, handOver.Colour, "the host below the junction skis as red with moguls");
        }
    }
}
