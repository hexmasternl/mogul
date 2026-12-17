using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// Queue-aware lift choice (game-play-lift-queues 3.1, visitor-movement "Visitors prefer shorter waits"). A valley
    /// end zone (zone 2) with lift A (id 1) 20 m from its centre and lift B (id 2) 150 m away, both 600 p/h up to a wide
    /// top zone with a blue run down; a hotel 70 m below lift A. Queue lengths are set directly (only the count matters).
    /// </summary>
    public sealed class LiftChoiceTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static (VisitorSystem, FixedVisitorWorld) TwoLifts()
        {
            var lifts = new[]
            {
                VisitorTestWorld.Lift(1, 1000f, 280f, 900f, 600f), // entrance (1000, 270): 20 m from zone 2
                VisitorTestWorld.Lift(2, 1150f, 300f, 900f, 600f), // entrance (1150, 290): 150 m from zone 2
            };
            var slopes = new FakeSlopes().Zone(1, 1000f, 908f, 400f).Zone(2, 1000f, 290f).Slope(1, PisteColour.Blue, 1, 2);
            var network = ResortNetworkBuilder.Build(lifts, slopes, new[] { VisitorTestWorld.Hotel(1, 1000f, 200f) }, VisitorTestWorld.InValley);
            var (system, world) = VisitorSim.HotelWorld(200, network);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            return (system, world);
        }

        private static void Queue(VisitorSystem system, int liftId, int people) =>
            system.Queues[liftId] = Enumerable.Range(100_000 + liftId * 1000, people).ToList();

        /// <summary>A visitor dropped at <paramref name="node"/> at 10:00; returns the lift whose base they head for, or −1.</summary>
        private static int ChoiceFrom(VisitorSystem system, FixedVisitorWorld world, int node)
        {
            var now = VisitorSystem.At(Day, 10.0);
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 3, now);
            var v = system.Registry.Find(g.Members[0]);
            v.Skill = VisitorSkill.Intermediate;
            system.DropAt(world, v.Id, node, now);
            var to = world.Network.Node(v.Node);
            return to != null && to.Kind == NetworkNodeKind.LiftBase ? to.RefId : -1;
        }

        private static int Zone2(FixedVisitorWorld world) => world.Network.Zone(2);

        [Test]
        public void AShorterWait_WinsOverAShortWalk()
        {
            var (system, world) = TwoLifts();
            Queue(system, 1, 150); // 15 min
            Queue(system, 2, 20); // 2 min
            Assert.AreEqual(2, ChoiceFrom(system, world, Zone2(world)), "lift B: 125 s walk + 2 min beats 17 s + 15 min");
        }

        [Test]
        public void EqualWaits_TakeTheNearerLift()
        {
            var (system, world) = TwoLifts();
            Assert.AreEqual(1, ChoiceFrom(system, world, Zone2(world)), "both empty");
            Queue(system, 1, 30);
            Queue(system, 2, 30);
            Assert.AreEqual(1, ChoiceFrom(system, world, Zone2(world)), "both 3 min");
        }

        [Test]
        public void ALongQueue_IsAvoided_EvenWhenTheOtherWaitIsLongerInTotal()
        {
            var (system, world) = TwoLifts();
            Queue(system, 1, 200); // 20 min: very long
            Queue(system, 2, 190); // 19 min
            Assert.AreEqual(2, ChoiceFrom(system, world, Zone2(world)));
        }

        [Test]
        public void WhenEveryLiftIsLong_TheLowestCostStillWins()
        {
            var (system, world) = TwoLifts();
            Queue(system, 1, 250); // 25 min
            Queue(system, 2, 300); // 30 min
            Assert.AreEqual(1, ChoiceFrom(system, world, Zone2(world)));
        }

        [Test]
        public void ASingleLiftAtTwentyFiveMinutes_IsStillChosen()
        {
            var r = LiftQueueStatsTests.Build();
            r.Queue(250);
            var g = r.System.Spawn(r.World, VisitorKind.StayGuest, r.World.AccommodationList[0], 1, 3, r.Now);
            var v = r.System.Registry.Find(g.Members[0]);
            v.Skill = VisitorSkill.Intermediate;
            r.System.DropAt(r.World, v.Id, r.World.Network.Zone(2), r.Now);
            Assert.AreEqual(r.World.Network.LiftBase(1), v.Node, "heads for the only lift");
        }

        [Test]
        public void FromABuilding_TheLiftWithTheShorterWaitIsChosen()
        {
            var (system, world) = TwoLifts();
            var hotel = world.Network.Place(NetworkPlaceKind.Hotel, 1);
            Assert.AreEqual(1, ChoiceFrom(system, world, hotel), "the nearer lift while both are empty");
            Queue(system, 1, 250);
            Assert.AreEqual(2, ChoiceFrom(system, world, hotel), "lift B while lift A has 25 min");
        }

        // --- neighbouring lift bases (game-play-visitor-lift-choice-queues) ------------------------------------------

        /// <summary>Where a visitor coming out of a building next to lift A stands: 5 m in front of its entrance.</summary>
        internal static readonly Unity.Mathematics.float2 BesideLiftA = new Unity.Mathematics.float2(997f, 286f);

        /// <summary>
        /// Twin lifts: lift A (id 1) and lift B (id 2) with entrances 20 m apart at z 290, both 600 p/h up to one wide top
        /// zone with a blue run down; lift C (id 3) with its entrance 400 m east of lift A's.
        /// </summary>
        internal static (VisitorSystem, FixedVisitorWorld) TwinLifts(float gap = 20f)
        {
            var lifts = new[]
            {
                VisitorTestWorld.Lift(1, 1000f, 300f, 900f, 600f),
                VisitorTestWorld.Lift(2, 1000f + gap, 300f, 900f, 600f),
                VisitorTestWorld.Lift(3, 1400f, 300f, 900f, 600f),
            };
            var slopes = new FakeSlopes().Zone(1, 1200f, 908f, 1000f).Zone(2, 1010f, 240f).Slope(1, PisteColour.Blue, 1, 2);
            var network = ResortNetworkBuilder.Build(lifts, slopes, new[] { VisitorTestWorld.Hotel(1, 1000f, 200f) }, VisitorTestWorld.InValley);
            var (system, world) = VisitorSim.HotelWorld(200, network);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            return (system, world);
        }

        /// <summary>A visitor comes out at <paramref name="at"/> at 10:00; returns the lift whose queue they join or walk to, or −1.</summary>
        internal static int ComeOut(VisitorSystem system, FixedVisitorWorld world, Unity.Mathematics.float2 at)
        {
            var now = VisitorSystem.At(Day, 10.0);
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 3, now);
            var v = system.Registry.Find(g.Members[0]);
            v.Skill = VisitorSkill.Intermediate;
            system.ComeOutAt(world, v.Id, at, now);
            return LiftOf(system, world, v);
        }

        internal static int LiftOf(VisitorSystem system, FixedVisitorWorld world, Visitor v)
        {
            if (v.State == VisitorState.Queueing)
            {
                foreach (var pair in system.Queues)
                {
                    if (pair.Value.Contains(v.Id))
                    {
                        return pair.Key;
                    }
                }
            }

            var to = world.Network.Node(v.Node);
            return to != null && to.Kind == NetworkNodeKind.LiftBase ? to.RefId : -1;
        }

        [Test]
        public void ANeighbourWithAnEqualWait_LeavesTheVisitorAtTheNearerLift()
        {
            var (system, world) = TwinLifts();
            Assert.AreEqual(1, ComeOut(system, world, BesideLiftA), "both empty");
            Queue(system, 1, 30);
            Queue(system, 2, 30);
            Assert.AreEqual(1, ComeOut(system, world, BesideLiftA), "both 3 min");
        }

        [Test]
        public void ANeighbourWithAShorterWait_IsChosen()
        {
            var (system, world) = TwinLifts();
            Queue(system, 1, 150); // 15 min
            Queue(system, 2, 10); // 1 min
            Assert.AreEqual(2, ComeOut(system, world, BesideLiftA));
        }

        [Test]
        public void ALiftBeyondTheWalkRadius_IsNeverACandidate()
        {
            var (system, world) = TwinLifts(500f); // lift B far away too
            Queue(system, 1, 150); // 15 min; lift C, 400 m away, is empty
            Assert.AreEqual(1, ComeOut(system, world, BesideLiftA));
        }
    }
}
