using System.Collections.Generic;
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
        public void TooDifficultFurtherDown_TheLiftIsNotChosenByABeginner()
        {
            // Lift A's top (zone 1) has one green slope to mountain zone 3, whose only way on is red slope 2; lift B's top
            // (zone 4) has a green slope back to the valley zone (game-play-visitor-stuck-routing 6.3).
            var lifts = new[] { VisitorTestWorld.Lift(1, 1000f, 280f, 900f, 600f), VisitorTestWorld.Lift(2, 1150f, 300f, 900f, 600f) };
            var slopes = new FakeSlopes().Zone(1, 1000f, 908f).Zone(2, 1000f, 290f).Zone(3, 1000f, 600f).Zone(4, 1150f, 908f)
                .Slope(1, PisteColour.Green, 1, 3).Slope(2, PisteColour.Red, 3, 2).Slope(3, PisteColour.Green, 4, 2);
            var network = ResortNetworkBuilder.Build(lifts, slopes, new[] { VisitorTestWorld.Hotel(1, 1000f, 200f) }, VisitorTestWorld.InValley);
            Assert.IsFalse(network.LiftAllowed(1, VisitorSkill.Beginner), "green at the top, red further down");
            Assert.IsTrue(network.LiftAllowed(2, VisitorSkill.Beginner));

            var (system, world) = VisitorSim.HotelWorld(200, network);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            var now = VisitorSystem.At(Day, 10.0);
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 3, now);
            var v = system.Registry.Find(g.Members[0]);
            v.Skill = VisitorSkill.Beginner;
            system.DropAt(world, v.Id, Zone2(world), now);
            Assert.AreEqual(world.Network.LiftBase(2), v.Node, "the beginner heads for lift B, although lift A is nearer");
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
        /// zone with a blue run down to a valley zone around both bases; lift C (id 3) with its entrance 400 m east of lift A's.
        /// </summary>
        internal static (VisitorSystem, FixedVisitorWorld) TwinLifts(float gap = 20f, bool liftD = false)
        {
            var (system, world) = VisitorSim.HotelWorld(200, TwinNetwork(gap, liftD));
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            return (system, world);
        }

        /// <summary>The twin-lift network; with <paramref name="liftD"/> also lift D (id 4), its entrance 8 m west of lift A's.</summary>
        internal static ResortNetwork TwinNetwork(float gap = 20f, bool liftD = false)
        {
            var lifts = new List<NetworkLift>
            {
                VisitorTestWorld.Lift(1, 1000f, 300f, 900f, 600f),
                VisitorTestWorld.Lift(2, 1000f + gap, 300f, 900f, 600f),
                VisitorTestWorld.Lift(3, 1400f, 300f, 900f, 600f),
            };
            if (liftD)
            {
                lifts.Add(VisitorTestWorld.Lift(4, 992f, 300f, 900f, 600f));
            }

            var slopes = new FakeSlopes().Zone(1, 1200f, 908f, 1000f).Zone(2, 1010f, 330f, 140f).Slope(1, PisteColour.Blue, 1, 2);
            return ResortNetworkBuilder.Build(lifts.ToArray(), slopes, new[] { VisitorTestWorld.Hotel(1, 1000f, 200f) }, VisitorTestWorld.InValley);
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

        /// <summary>
        /// Runs the night and morning for one stay guest; while <paramref name="inside"/> holds, the queues are kept at
        /// <paramref name="queueA"/> and <paramref name="queueB"/> people. Returns the lift the guest goes for the moment
        /// they come out, or −1 when they never went in.
        /// </summary>
        private static int LiftAfterStop(VisitorSystem system, FixedVisitorWorld world, System.Func<Visitor, bool> inside, int queueA, int queueB,
            System.Action<Visitor> setUp = null)
        {
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 3, VisitorSystem.At(Day - 1, 19.0));
            var v = system.Registry.Find(g.Members[0]);
            v.Skill = VisitorSkill.Intermediate;
            setUp?.Invoke(v);
            var wasInside = false;
            var lift = -1;
            VisitorSim.Run(system, world, VisitorSystem.At(Day - 1, 19.0), VisitorSystem.At(Day, 12.0), 10, _ =>
            {
                if (lift >= 0)
                {
                    return;
                }

                if (inside(v))
                {
                    wasInside = true;
                    Queue(system, 1, queueA);
                    Queue(system, 2, queueB);
                }
                else if (wasInside)
                {
                    lift = LiftOf(system, world, v);
                }
            });
            return lift;
        }

        [Test]
        public void AfterBuyingAPassAtALiftsTicketWindow_TheNeighbourWithTheShorterWaitIsChosen()
        {
            var (system, world) = TwinLifts();
            world.SellsPassesAtSalesPoints = true;
            var boughtAt = default(Mogul.Simulation.Structures.StructureRef);
            var lift = LiftAfterStop(system, world, v =>
            {
                if (v.SalesPhase == 0)
                {
                    return false;
                }

                boughtAt = v.SalesPoint;
                return true;
            }, 150, 10); // 15 min at A, 1 min at B
            Assert.AreEqual(new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Lift, 1), boughtAt,
                "the pass is bought at lift A's ticket window");
            Assert.AreEqual(2, lift, "out of lift A's window the visitor goes for lift B");
        }

        [Test]
        public void AfterARentalBesideABusyLift_TheNeighbourWithTheShorterWaitIsChosen()
        {
            var (system, world) = TwinLifts(60f);
            world.RetailList.Add(new VisitorRetail(1, Mogul.Simulation.Services.Retail.RetailKind.Rental, new Unity.Mathematics.float2(990f, 285f),
                new Unity.Mathematics.float2(0f, 1f), 90, 0, "Rental 1"));
            var lift = LiftAfterStop(system, world, v => v.RetailPhase != 0, 120, 20, v => v.Rental = true); // 12 min at A, 2 min at B
            Assert.AreEqual(2, lift, "out of the rental the visitor goes for lift B, 60 m away");
        }

        [Test]
        public void ALiftBeyondTheWalkRadius_IsNeverACandidate()
        {
            var (system, world) = TwinLifts(500f); // lift B far away too
            Queue(system, 1, 150); // 15 min; lift C, 400 m away, is empty
            Assert.AreEqual(1, ComeOut(system, world, BesideLiftA));
        }

        /// <summary>
        /// Steps six game seconds at a time from <paramref name="from"/> for up to half a game hour, keeping lift A's and
        /// lift B's queues at the given sizes until <paramref name="v"/> joins a queue; returns that lift, or −1.
        /// </summary>
        private static int QueueJoined(VisitorSystem system, FixedVisitorWorld world, Visitor v, long from, int queueA, int queueB,
            System.Action<long> each = null)
        {
            var lift = -1;
            VisitorSim.Run(system, world, from, from + 1800, 6, t =>
            {
                if (lift >= 0)
                {
                    return;
                }

                if (v.State == VisitorState.Queueing)
                {
                    lift = LiftOf(system, world, v);
                    return;
                }

                each?.Invoke(t);
                Queue(system, 1, queueA);
                Queue(system, 2, queueB);
            });
            return lift;
        }

        [Test]
        public void PutDownAtABusyBase_AfterItsLiftWasRemoved_TheVisitorWalksToTheShorterNeighbour()
        {
            var (system, world) = TwinLifts(40f, liftD: true);
            var now = VisitorSystem.At(Day, 10.0);
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 3, now);
            var v = system.Registry.Find(g.Members[0]);
            v.Skill = VisitorSkill.Intermediate;
            system.DropAt(world, v.Id, world.Network.LiftBase(4), now);
            Assert.AreEqual(4, LiftOf(system, world, v), "queues for lift D");
            Assert.AreEqual(VisitorState.Queueing, v.State);

            world.Network = TwinNetwork(40f); // lift D is removed: its queue is put down at the nearest node, lift A's base
            var walkedToB = false;
            var lift = QueueJoined(system, world, v, now, 200, 30, // 20 min at A, 3 min at B
                _ => walkedToB |= v.State == VisitorState.Walking && v.Node == world.Network.LiftBase(2));
            Assert.IsTrue(walkedToB, "the visitor walks to lift B");
            Assert.AreEqual(2, lift, "and queues there");
        }

        [Test]
        public void AVisitorWhoChoseALift_JoinsIt_EvenWhenTheOtherWaitDropsMeanwhile()
        {
            var (system, world) = TwinLifts(40f);
            Queue(system, 1, 150); // 15 min
            Queue(system, 2, 10); // 1 min
            var now = VisitorSystem.At(Day, 10.0);
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 3, now);
            var v = system.Registry.Find(g.Members[0]);
            v.Skill = VisitorSkill.Intermediate;
            system.ComeOutAt(world, v.Id, BesideLiftA, now);
            Assert.AreEqual(VisitorState.Walking, v.State);
            Assert.AreEqual(world.Network.LiftBase(2), v.Node, "walks to lift B");

            Assert.AreEqual(2, QueueJoined(system, world, v, now, 0, 50), "lift A is empty now and B has 5 min, yet B is joined");
        }
    }
}
