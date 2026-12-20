using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// Visitors stuck mid-slope and inside a lift's zone (game-play-visitor-stuck-routing, issue #179): one test per cause
    /// in the proposal, and the real dead end that still gets stuck (visitor-movement "Stuck visitors").
    /// </summary>
    public sealed class StuckRoutingTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour) => VisitorSystem.At(Day, hour);

        private static NetworkPlace[] Places() => new[]
        {
            VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y), VisitorTestWorld.Lot(1, VisitorSim.LotAt.x, VisitorSim.LotAt.y),
        };

        private static ResortNetwork Build(FakeSlopes slopes, params NetworkLift[] lifts) =>
            ResortNetworkBuilder.Build(lifts, slopes, Places(), VisitorTestWorld.InValley);

        private static (VisitorSystem, FixedVisitorWorld) World(ResortNetwork network)
        {
            var (system, world) = VisitorSim.HotelWorld(200, network);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            return (system, world);
        }

        /// <summary>A visitor of <paramref name="skill"/> put down at <paramref name="node"/> at <paramref name="now"/>, who decides there.</summary>
        internal static Visitor Drop(VisitorSystem system, FixedVisitorWorld world, VisitorSkill skill, int node, long now)
        {
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 3, now);
            var v = system.Registry.Find(g.Members[0]);
            v.Skill = skill;
            system.DropAt(world, v.Id, node, now);
            return v;
        }

        private static NetworkEdge SlopeEdge(ResortNetwork net, int slopeId) =>
            net.Edges.First(e => e.Kind == NetworkEdgeKind.Slope && e.RefId == slopeId && e.StartAlong < 0f);

        // --- cause 1: a lift counts as a way on only for visitors who may ride it -----------------------------------

        /// <summary>
        /// Lift A (id 1) with top zone 1: green slope 1 back to its base (zone 2) and green slope 2 to mountain zone 3,
        /// whose only way on is lift B (id 2), whose top (zone 4) has only red slope 3 down to zone 3.
        /// </summary>
        internal static ResortNetwork GreenIntoRedLift() =>
            Build(new FakeSlopes().Zone(1, 1000f, 908f).Zone(2, 1000f, 290f).Zone(3, 1400f, 600f).Zone(4, 1400f, 1008f)
                    .Slope(1, PisteColour.Green, 1, 2).Slope(2, PisteColour.Green, 1, 3).Slope(3, PisteColour.Red, 4, 3),
                VisitorTestWorld.Lift(1, 1000f, 300f, 900f), VisitorTestWorld.Lift(2, 1400f, 610f, 1000f));

        [Test]
        public void GreenSlopeIntoAZoneWithOnlyARedLift_IsNotTakenByBeginners()
        {
            var (system, world) = World(GreenIntoRedLift());
            for (var i = 0; i < 20; i++)
            {
                var v = Drop(system, world, VisitorSkill.Beginner, world.Network.Zone(1), At(10.0));
                Assert.AreEqual(VisitorState.Skiing, v.State, "the beginner skis on");
                Assert.AreEqual(1, world.Network.Edges[v.Edge].RefId, "slope 1 back to lift A, never slope 2 into lift B's red-only zone");
            }
        }

        // --- cause 2: a zone on another slope's run ---------------------------------------------------------------

        /// <summary>
        /// Blue slope 3 from the lift top (zone 1) straight down to its base (zone 2); green slope 5 from the same top
        /// through a bend to ordinary zone 4, which lies on slope 3's run at z 628 (not a junction).
        /// </summary>
        internal static ResortNetwork SlopeEndingOnARun(PisteColour host = PisteColour.Blue) =>
            Build(new FakeSlopes().Zone(1, 1000f, 908f).Zone(2, 1000f, 290f).Zone(4, 1000f, 628f)
                    .Slope(3, host, 1, 2).SlopeVia(5, PisteColour.Green, 1, 4, new float2(1160f, 780f)),
                VisitorTestWorld.Lift(1, 1000f, 300f, 900f));

        [Test]
        public void AZoneOnAnotherSlopesRun_SkisOnAlongThatSlope()
        {
            var (system, world) = World(SlopeEndingOnARun());
            var v = Drop(system, world, VisitorSkill.Intermediate, world.Network.Zone(4), At(10.0));
            Assert.AreEqual(VisitorState.Skiing, v.State, "the skier goes on from zone 4");
            Assert.AreEqual(3, world.Network.Edges[v.Edge].RefId, "along slope 3");
            Assert.AreEqual(908f - 598f, v.Along, 1f, "from where slope 3's centre line leaves zone 4");
            Assert.AreEqual(world.Network.Zone(2), v.Node, "down to slope 3's end zone");
        }

        [Test]
        public void TooHardBelow_BeginnersDoNotTakeTheSlopeIntoTheZone()
        {
            var (system, world) = World(SlopeEndingOnARun(PisteColour.Red));
            Assert.IsFalse(world.Network.CanGetDown(world.Network.Zone(4), VisitorSkill.Beginner), "slope 3 is red below zone 4");
            for (var i = 0; i < 10; i++)
            {
                var v = Drop(system, world, VisitorSkill.Beginner, world.Network.Zone(1), At(10.0));
                Assert.IsFalse(v.State == VisitorState.Skiing && world.Network.Edges[v.Edge].RefId == 5, "green slope 5 leads only to red");
            }
        }

        // --- cause 3: overlapping zones -----------------------------------------------------------------------------

        /// <summary>
        /// The one-lift loop (blue slope 1) and blue slope 2 from its top zone to mountain zone 6 (1200, 600); zone 7
        /// (1250, 600) overlaps zone 6 and holds T-bar 2's entrance (1260, 600); the T-bar's top zone 8 has blue slope 3
        /// back down to zone 7.
        /// </summary>
        internal static ResortNetwork OverlappingLiftZone() =>
            Build(new FakeSlopes().Zone(1, 1000f, 908f).Zone(2, 1000f, 290f).Zone(6, 1200f, 600f).Zone(7, 1250f, 600f).Zone(8, 1260f, 908f)
                    .Slope(1, PisteColour.Blue, 1, 2).Slope(2, PisteColour.Blue, 1, 6).Slope(3, PisteColour.Blue, 8, 7),
                VisitorTestWorld.Lift(1, 1000f, 300f, 900f), VisitorTestWorld.Lift(2, 1260f, 610f, 900f));

        [Test]
        public void ASlopeEndOverlappingALiftsZone_GlidesToTheLift()
        {
            var (system, world) = World(OverlappingLiftZone());
            var v = Drop(system, world, VisitorSkill.Intermediate, world.Network.Zone(6), At(10.0));
            Assert.AreEqual(world.Network.LiftBase(2), v.Node, "heads for the T-bar in the overlapping zone");
            Assert.IsTrue(VisitorSystem.IsGliding(v), "gliding there");
            Assert.AreEqual(world.Network.Lifts[2].Entrance, v.WalkTarget, "to its queue entrance");
        }

        [Test]
        public void ASlopeFromAnOverlappingZone_IsGlidedOntoThenSkied()
        {
            var (system, world) = World(ResortNetworkTests.ZoneChain());
            var net = world.Network;
            var v = Drop(system, world, VisitorSkill.Intermediate, net.Zone(10), At(10.0));
            Assert.IsTrue(VisitorSystem.IsGliding(v), "glides over to slope 5 in zone B");
            Assert.AreEqual(net.Slopes[5].OfficialStartPoint, v.WalkTarget, "to its official start point");

            for (var t = At(10.0); t < At(10.0) + 600 && VisitorSystem.IsGliding(v); t++)
            {
                system.Step(world, t, t + 1);
            }

            Assert.AreEqual(VisitorState.Skiing, v.State, "the glide ends on the slope");
            Assert.AreEqual(5, net.Edges[v.Edge].RefId, "then skis slope 5");
        }

        // --- cause 4: a slope removed under a skier -----------------------------------------------------------------

        /// <summary>Blue slope 2 straight down the loop; blue slope 4 from the same top through (1010, 600) on slope 2's strip.</summary>
        internal static FakeSlopes TwoSlopes(bool withSlope4, PisteColour slope2 = PisteColour.Blue)
        {
            var slopes = new FakeSlopes().Zone(1, 1000f, 908f).Zone(2, 1000f, 290f).Slope(2, slope2, 1, 2);
            return withSlope4 ? slopes.SlopeVia(4, PisteColour.Blue, 1, 2, new float2(1010f, 600f)) : slopes;
        }

        internal static readonly float2 OnBothStrips = new float2(1010f, 600f);

        /// <summary>A visitor of <paramref name="skill"/> skiing slope 4 at <see cref="OnBothStrips"/> when the player demolishes it.</summary>
        internal static Visitor DemolishUnder(VisitorSystem system, FixedVisitorWorld world, VisitorSkill skill, PisteColour slope2)
        {
            var now = At(10.0);
            var v = Drop(system, world, skill, world.Network.Zone(1), now);
            var e = SlopeEdge(world.Network, 4);
            v.State = VisitorState.Skiing;
            v.Edge = e.Index;
            v.Node = e.To;
            v.Along = math.distance(new float2(1000f, 908f), OnBothStrips);
            v.Position = v.PreviousPosition = OnBothStrips;
            v.Route.Clear();

            world.Network = Build(TwoSlopes(false, slope2), VisitorTestWorld.Lift(1, 1000f, 300f, 900f));
            system.Step(world, now, now + 1);
            return v;
        }

        [Test]
        public void ASlopeRemovedUnderASkier_SkisOnAlongTheSlopeUnderThem()
        {
            var (system, world) = World(Build(TwoSlopes(true), VisitorTestWorld.Lift(1, 1000f, 300f, 900f)));
            var v = DemolishUnder(system, world, VisitorSkill.Novice, PisteColour.Blue);
            Assert.AreEqual(VisitorState.Skiing, v.State, "skis on, does not walk");
            Assert.AreEqual(2, world.Network.Edges[v.Edge].RefId, "along slope 2");
            Assert.AreEqual(908f - 600f, v.Along, 10f, "from where they stand");
            Assert.AreEqual(world.Network.Zone(2), v.Node);
        }

        // --- skiing on when a slope is too difficult -----------------------------------------------------------------

        /// <summary>The one-lift loop with green slope 1 and red slope 2 from the top zone to the base zone.</summary>
        private static ResortNetwork GreenAndRed() =>
            Build(new FakeSlopes().Zone(1, 1000f, 908f).Zone(2, 1000f, 290f).Slope(1, PisteColour.Green, 1, 2).Slope(2, PisteColour.Red, 1, 2),
                VisitorTestWorld.Lift(1, 1000f, 300f, 900f));

        /// <summary>One step of one motion second; returns how far along the visitor moved.</summary>
        private static float StepOnce(VisitorSystem system, FixedVisitorWorld world, Visitor v, ref long t)
        {
            var before = v.Along;
            system.Step(world, t, t + 1, 1.0);
            t++;
            return v.Along - before;
        }

        private static void AssertComplainedAbout(Visitor v, int slopeId)
        {
            var latest = v.Thoughts.NewestFirst().First();
            Assert.AreEqual(ThoughtKind.TooDifficult, latest.Kind, "they complain it is too difficult");
            Assert.AreEqual(ThoughtSubjectKind.Slope, latest.SubjectKind);
            Assert.AreEqual(slopeId, latest.SubjectId);
            Assert.IsFalse(latest.Positive);
        }

        [Test]
        public void OnlyATooDifficultWayOn_IsSkiedSlowly_WithAComplaint()
        {
            var (system, world) = World(GreenAndRed());
            system.SlopeClosed = id => id == 1; // the green slope closed
            var t = At(10.0);
            var v = Drop(system, world, VisitorSkill.Beginner, world.Network.Zone(1), t);
            Assert.AreEqual(VisitorState.Skiing, v.State, "skis on at once, without waiting");
            Assert.AreEqual(2, world.Network.Edges[v.Edge].RefId, "down the red slope");

            var mood = v.Mood;
            var moved = StepOnce(system, world, v, ref t);
            Assert.AreEqual(system.Tuning.SkiSpeed(VisitorSkill.Beginner) * system.Tuning.TooDifficultPace, moved, 1e-3f, "at half their pace");
            Assert.AreEqual(mood - system.Tuning.TooDifficultMood, v.Mood, 1e-3f, "their mood falls by the too-difficult amount");
            AssertComplainedAbout(v, 2);

            StepOnce(system, world, v, ref t);
            Assert.AreEqual(mood - system.Tuning.TooDifficultMood, v.Mood, 1e-3f, "once");

            for (var i = 0; i < 2000 && v.State == VisitorState.Skiing; i++)
            {
                StepOnce(system, world, v, ref t);
            }

            Assert.AreNotEqual(VisitorState.Stuck, v.State);
            Assert.IsFalse(v.Thoughts.Items.Any(x => x.Kind == ThoughtKind.HardRun), "finishing the run writes no 'a bit hard' thought");
        }

        [Test]
        public void ATooDifficultSlope_IsNeverChosen_WhenThereIsAnotherWay()
        {
            var (system, world) = World(GreenAndRed());
            for (var i = 0; i < 20; i++)
            {
                var v = Drop(system, world, VisitorSkill.Beginner, world.Network.Zone(1), At(10.0));
                Assert.AreEqual(1, world.Network.Edges[v.Edge].RefId, "the green slope");
            }
        }

        [Test]
        public void MogulsUnderASkier_SlowThemDown_AndTheyComplain()
        {
            var places = Places();
            var (system, world) = World(VisitorTestWorld.Loop(PisteColour.Blue, places));
            var t = At(10.0);
            var v = Drop(system, world, VisitorSkill.Novice, world.Network.Zone(1), t);
            Assert.AreEqual(VisitorState.Skiing, v.State);
            StepOnce(system, world, v, ref t);
            var mood = v.Mood;

            world.Network = VisitorTestWorld.Loop(PisteColour.Red, places); // mogul level 1: the blue slope skis as red
            var moved = StepOnce(system, world, v, ref t);
            Assert.AreEqual(VisitorState.Skiing, v.State, "skis on");
            Assert.AreEqual(1, world.Network.Edges[v.Edge].RefId);
            Assert.AreEqual(system.Tuning.SkiSpeed(VisitorSkill.Novice) * system.Tuning.TooDifficultPace, moved, 1e-3f, "at half their pace");
            Assert.AreEqual(mood - system.Tuning.TooDifficultMood, v.Mood, 1e-3f);
            AssertComplainedAbout(v, 1);
        }

        [Test]
        public void OnlyATooDifficultSlopeUnderTheSkier_IsSkiedOnSlowly()
        {
            var (system, world) = World(Build(TwoSlopes(true), VisitorTestWorld.Lift(1, 1000f, 300f, 900f)));
            var v = DemolishUnder(system, world, VisitorSkill.Novice, PisteColour.Red);
            Assert.AreEqual(VisitorState.Skiing, v.State, "skis on along the red slope");
            Assert.AreEqual(2, world.Network.Edges[v.Edge].RefId);
            var t = At(10.0) + 1;
            var moved = StepOnce(system, world, v, ref t);
            Assert.AreEqual(system.Tuning.SkiSpeed(VisitorSkill.Novice) * system.Tuning.TooDifficultPace, moved, 1e-3f, "at half their pace");
            AssertComplainedAbout(v, 2);
        }

        // --- the real dead end ----------------------------------------------------------------------------------------

        [Test]
        public void DeadEndSlope_StillGetsStuck()
        {
            var net = Build(new FakeSlopes().Zone(1, 1000f, 908f).Zone(3, 1000f, 700f).Slope(1, PisteColour.Green, 1, 3),
                VisitorTestWorld.Lift(1, 1000f, 300f, 900f));
            var (system, world) = World(net);
            var raised = new System.Collections.Generic.List<Mogul.Simulation.Views.Notification>();
            system.Raised += raised.Add;
            var v = Drop(system, world, VisitorSkill.Intermediate, net.Zone(3), At(10.0));
            VisitorSim.Run(system, world, At(10.0), At(10.0) + 6 * 60, 5);
            Assert.AreEqual(VisitorState.Stuck, v.State, "no lift, slope or building from the end zone");
            Assert.AreEqual(1, system.Stuck.Places.Count);
            var stuck = raised.Where(n => n.Severity == Mogul.Simulation.Views.NotificationSeverity.Urgent).ToList();
            Assert.AreEqual(1, stuck.Count, "one Urgent stuck notification");
            StringAssert.Contains("Zone 3", stuck[0].Message, "naming the place");
        }

        [Test]
        public void NotStuckInALiftsZone()
        {
            // The slope's end zone 3 holds T-bar 2's entrance; the T-bar's top has a green slope back down.
            var net = Build(new FakeSlopes().Zone(1, 1000f, 908f).Zone(2, 1000f, 290f).Zone(3, 1400f, 600f).Zone(4, 1400f, 1008f)
                    .Slope(1, PisteColour.Green, 1, 2).Slope(2, PisteColour.Green, 1, 3).Slope(3, PisteColour.Green, 4, 3),
                VisitorTestWorld.Lift(1, 1000f, 300f, 900f), VisitorTestWorld.Lift(2, 1400f, 610f, 1000f));
            var (system, world) = World(net);
            var v = Drop(system, world, VisitorSkill.Beginner, net.Zone(3), At(10.0));
            var joined = false;
            VisitorSim.Run(system, world, At(10.0), At(10.0) + 6 * 60, 5, _ =>
            {
                joined |= system.Queues.TryGetValue(2, out var queue) && queue.Contains(v.Id) || v.State == VisitorState.Riding;
                Assert.AreNotEqual(VisitorState.Stuck, v.State);
            });

            Assert.IsTrue(joined, "the visitor joined the T-bar's queue");
            Assert.AreEqual(0, system.Stuck.Places.Count);
        }
    }
}
