using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using static Mogul.Tests.Visitors.VisitorTestWorld;

namespace Mogul.Tests.Visitors
{
    /// <summary>The resort network adapter on a fake slope source (game-play-visitor-spawning 2.2).</summary>
    public sealed class ResortNetworkTests
    {
        [Test]
        public void ALiftWithoutASlope_GivesNoLoop()
        {
            var net = ResortNetworkBuilder.Build(new[] { Lift(1, 1000f, 300f, 900f) }, new FakeSlopes(), null, InValley);
            Assert.IsFalse(net.HasSkiLoop);
            Assert.IsFalse(net.LiftAllowed(1, VisitorSkill.Expert), "no way down from the top");
        }

        [Test]
        public void ALiftAndASlopeFromItsExitToItsBase_GiveALoop()
        {
            var net = Loop(PisteColour.Blue);
            Assert.IsTrue(net.HasSkiLoop);
            Assert.IsTrue(net.LiftAllowed(1, VisitorSkill.Novice));
            Assert.IsFalse(net.LiftAllowed(1, VisitorSkill.Beginner), "blue is above a beginner");
            Assert.AreEqual(1, net.Nodes[net.LiftExit(1)].Out.Count, "the exit connects to the top zone");
        }

        [Test]
        public void ARedOnlyLiftTop_NeedsRed()
        {
            var net = Loop(PisteColour.Red);
            Assert.AreEqual((int)PisteColour.Red, net.EasiestWayDown[net.LiftExit(1)]);
            Assert.IsFalse(net.LiftAllowed(1, VisitorSkill.Novice));
            Assert.IsTrue(net.LiftAllowed(1, VisitorSkill.Intermediate));
        }

        [Test]
        public void AGreenSlopeIntoAJunctionWithOnlyRed_NeedsRed()
        {
            var slopes = new FakeSlopes().Zone(1, 1000f, 908f).Zone(3, 1000f, 600f).Zone(2, 1000f, 290f)
                .Slope(1, PisteColour.Green, 1, 3).Slope(2, PisteColour.Red, 3, 2);
            var net = ResortNetworkBuilder.Build(new[] { Lift(1, 1000f, 300f, 900f) }, slopes, null, InValley);
            Assert.IsTrue(net.HasSkiLoop);
            Assert.AreEqual((int)PisteColour.Red, net.EasiestWayDown[net.LiftExit(1)], "the green slope leads only to red");
            Assert.IsFalse(net.LiftAllowed(1, VisitorSkill.Beginner));
        }

        [Test]
        public void TheEasierOfTwoWaysDown_Counts()
        {
            var slopes = LoopZones().Slope(1, PisteColour.Black, 1, 2).Slope(2, PisteColour.Green, 1, 2);
            var net = ResortNetworkBuilder.Build(new[] { Lift(1, 1000f, 300f, 900f) }, slopes, null, InValley);
            Assert.IsTrue(net.LiftAllowed(1, VisitorSkill.Beginner));
        }

        [Test]
        public void AZoneWhoseOnlyLiftHasARedOnlyTop_NeedsRed()
        {
            var net = StuckRoutingTests.GreenIntoRedLift();
            Assert.AreEqual((int)PisteColour.Red, net.EasiestWayDown[net.Zone(3)], "lift B is a way on only at red");
            Assert.IsFalse(net.CanGetDown(net.Zone(3), VisitorSkill.Beginner));
            Assert.IsTrue(net.CanGetDown(net.Zone(3), VisitorSkill.Intermediate));
            Assert.AreEqual((int)PisteColour.Green, net.EasiestWayDown[net.LiftExit(1)], "lift A's top still leads down slope 1");
        }

        [Test]
        public void ATowLiftLoop_StaysAllowedForBeginners()
        {
            var net = Loop(PisteColour.Green);
            Assert.IsTrue(net.LiftAllowed(1, VisitorSkill.Beginner), "the green slope back to its own base counts");
            Assert.AreEqual((int)PisteColour.Green, net.EasiestWayDown[net.Zone(2)], "its base zone leads on through the loop");
        }

        [Test]
        public void AZoneOnAnotherSlopesRun_GetsAWayOnAlongIt()
        {
            var net = StuckRoutingTests.SlopeEndingOnARun();
            var way = System.Linq.Enumerable.Single(System.Linq.Enumerable.Select(net.Nodes[net.Zone(4)].Out, i => net.Edges[i]),
                e => e.Kind == NetworkEdgeKind.Slope);
            Assert.AreEqual(3, way.RefId, "on along slope 3");
            Assert.AreEqual(net.Zone(2), way.To, "down to slope 3's end zone");
            Assert.AreEqual(908f - 598f, way.StartAlong, 0.01f, "entered where slope 3's centre line leaves zone 4");
            Assert.AreEqual(net.Slopes[3].OfficialEnd - way.StartAlong, way.Length, 0.01f);
            Assert.AreEqual(PisteColour.Blue, way.Colour, "judged by slope 3's colour below that point");
            Assert.AreEqual((int)PisteColour.Red, StuckRoutingTests.SlopeEndingOnARun(PisteColour.Red).EasiestWayDown[net.Zone(4)]);
        }

        [Test]
        public void AZoneAtTheBottomOfARun_OrAJunction_GetsNoExtraWayOn()
        {
            // Zone 9 lies on slope 1's centre line, but below 10 m above its official end point.
            var bottom = ResortNetworkBuilder.Build(new[] { Lift(1, 1000f, 300f, 900f) },
                LoopZones().Zone(9, 1000f, 300f, 20f).Slope(1, PisteColour.Blue, 1, 2), null, InValley);
            CollectionAssert.IsEmpty(System.Linq.Enumerable.Where(bottom.Nodes[bottom.Zone(9)].Out, i => bottom.Edges[i].Kind == NetworkEdgeKind.Slope));

            var junction = ResortNetworkBuilder.Build(new[] { Lift(1, 1000f, 300f, 900f) },
                LoopZones().Junction(4, 1000f, 628f, 1, 250f, PisteColour.Blue).Slope(1, PisteColour.Blue, 1, 2), null, InValley);
            Assert.AreEqual(1, System.Linq.Enumerable.Count(junction.Nodes[junction.Zone(4)].Out, i => junction.Edges[i].Kind == NetworkEdgeKind.Slope),
                "the junction keeps its own way on only");
        }

        /// <summary>
        /// The loop plus mountain zones A (10), B (11) and C (12) in a row, each overlapping the next but A not C; lift 2's
        /// entrance lies in C only; slope 4 runs from C and slope 5 from B down to valley zone 13.
        /// </summary>
        internal static ResortNetwork ZoneChain() =>
            ResortNetworkBuilder.Build(new[] { Lift(1, 1000f, 300f, 900f), Lift(2, 1310f, 610f, 900f) },
                LoopZones().Zone(10, 1200f, 600f).Zone(11, 1250f, 600f).Zone(12, 1300f, 600f).Zone(13, 1300f, 300f)
                    .Slope(1, PisteColour.Blue, 1, 2).Slope(4, PisteColour.Blue, 12, 13).Slope(5, PisteColour.Blue, 11, 13),
                new[] { Hotel(1, 1000f, 200f) }, InValley);

        private static System.Collections.Generic.List<NetworkEdge> OutOf(ResortNetwork net, int node) =>
            System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(net.Nodes[node].Out, i => net.Edges[i]));

        [Test]
        public void OverlappingZones_ShareTheirSlopesAndLifts_OneStepOnly()
        {
            var net = ZoneChain();
            var a = OutOf(net, net.Zone(10));
            var b = OutOf(net, net.Zone(11));
            Assert.IsTrue(a.Exists(e => e.Kind == NetworkEdgeKind.Slope && e.RefId == 5 && e.To == net.Zone(13) && e.StartAlong < 0f),
                "A takes slope 5, which starts in overlapping B");
            Assert.IsFalse(a.Exists(e => e.Kind == NetworkEdgeKind.Slope && e.RefId == 4), "not slope 4 of C through B");
            Assert.IsFalse(a.Exists(e => e.To == net.LiftBase(2)), "nor lift 2, whose entrance lies in C");
            Assert.IsTrue(b.Exists(e => e.Kind == NetworkEdgeKind.Connect && e.To == net.LiftBase(2)), "B reaches lift 2 in overlapping C");
            Assert.IsTrue(b.Exists(e => e.Kind == NetworkEdgeKind.Slope && e.RefId == 4), "and slope 4");

            var lift = StuckRoutingTests.OverlappingLiftZone();
            Assert.IsTrue(OutOf(lift, lift.Zone(6)).Exists(e => e.Kind == NetworkEdgeKind.Connect && e.To == lift.LiftBase(2)),
                "a slope end zone overlapping the T-bar's zone connects to the T-bar");
        }

        [Test]
        public void Walks_JoinValleyPlaces_ButNotTheMountain()
        {
            var net = Loop(PisteColour.Blue, Hotel(1, 1100f, 200f));
            var hotel = net.Place(NetworkPlaceKind.Hotel, 1);
            Assert.GreaterOrEqual(hotel, 0);
            var reaches = new System.Collections.Generic.HashSet<int>();
            foreach (var e in net.Nodes[hotel].Out)
            {
                reaches.Add(net.Edges[e].To);
            }

            Assert.IsTrue(reaches.Contains(net.LiftBase(1)), "the hotel walks to the lift base");
            Assert.IsTrue(reaches.Contains(net.Zone(2)), "and to the bottom zone");
            Assert.IsFalse(reaches.Contains(net.Zone(1)), "not up to the top zone");
        }

        [Test]
        public void SlopeSource_ReadsTheGamesSlopeNetwork()
        {
            var network = new Mogul.Simulation.Slopes.SlopeNetwork();
            var source = new SlopeNetworkSource(network);
            Assert.AreEqual(0, source.Zones.Count);
            Assert.AreEqual(0, source.Slopes.Count);
        }

        [Test]
        public void SlopeSource_ReadsTheColourOfAnyRunBelowAPoint()
        {
            // Blue (16°) above z = 750, red (24°) below: the lower part of the run is red.
            var blueOverRed = Mogul.Tests.Slopes.SlopeJunctionColourTests.TwoPitches(750f, 16f, 24f);
            var network = Mogul.Tests.Slopes.SlopeJunctionTests.Host(blueOverRed, out var host);
            Assert.AreEqual(PisteColour.Red, new SlopeNetworkSource(network).RunColourBelow(host.Id, 400f), "red below a point in the lower part");

            // Red (24°) above z = 700, blue (16°) below: blue below a point in the lower part, red from the start.
            var redOverBlue = Mogul.Tests.Slopes.SlopeJunctionColourTests.TwoPitches(700f, 24f, 16f);
            network = Mogul.Tests.Slopes.SlopeJunctionTests.Host(redOverBlue, out host);
            var source = new SlopeNetworkSource(network);
            Assert.AreEqual(PisteColour.Red, source.RunColourBelow(host.Id, 0f));
            Assert.AreEqual(PisteColour.Blue, source.RunColourBelow(host.Id, 400f));

            var moguls = new SlopeNetworkSource(network, null, (id, colour) => Mogul.Simulation.Grooming.GroomingRules.CurrentColour(colour, 1));
            Assert.AreEqual(PisteColour.Red, moguls.RunColourBelow(host.Id, 400f), "moguls make the blue part ski as red");
        }

        [Test]
        public void ConnectEdges_RunToAndFromTheOfficialPoints()
        {
            // Lift exit at (1000, 908), the 60 m top zone's centre; entrance at (1000, 290), the bottom zone's centre.
            var net = Loop(PisteColour.Blue);
            var slope = net.Slopes[1];
            Assert.AreEqual(30f, slope.OfficialStart, 0.01f, "the line leaves the 60 m top zone 30 m from its centre");
            Assert.AreEqual(slope.Length - 30f, slope.OfficialEnd, 0.01f);

            var exitEdge = net.Edges[net.Nodes[net.LiftExit(1)].Out[0]];
            Assert.AreEqual(NetworkEdgeKind.Connect, exitEdge.Kind);
            Assert.AreEqual(Unity.Mathematics.math.distance(net.Lifts[1].Exit, slope.OfficialStartPoint), exitEdge.Length, 0.01f,
                "the glide from the exit ends at the official start point");

            NetworkEdge slopeEdge = null;
            NetworkEdge toQueue = null;
            foreach (var e in net.Edges)
            {
                if (e.Kind == NetworkEdgeKind.Slope)
                {
                    slopeEdge = e;
                }

                if (e.Kind == NetworkEdgeKind.Connect && e.To == net.LiftBase(1))
                {
                    toQueue = e;
                }
            }

            Assert.AreEqual(slope.Run, slopeEdge.Length, 0.01f, "the slope edge is the run between the official points");
            Assert.AreEqual(Unity.Mathematics.math.distance(slope.OfficialEndPoint, net.Lifts[1].Entrance), toQueue.Length, 0.01f,
                "the glide to the queue starts at the official end point");
            Assert.AreEqual(30f, toQueue.Length, 0.01f);
        }

        [Test]
        public void GlideSpeed_IsFourMetresPerSecond()
        {
            Assert.AreEqual(4f, VisitorTuning.CreateDefault().GlideSpeed);
        }
    }
}
