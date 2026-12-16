using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>The daily routine, movement and stuck visitors (game-play-visitor-spawning 6.1–6.3).</summary>
    public sealed class VisitorAgentTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        /// <summary>Four groups of four stay guests who arrived the day before (no generator: phase checks aside).</summary>
        private static List<VisitorGroup> Guests(VisitorSystem system, FixedVisitorWorld world, int groups = 4, int nights = 7)
        {
            var list = new List<VisitorGroup>();
            for (var i = 0; i < groups; i++)
            {
                list.Add(system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, nights, At(19.0, Day - 1)));
            }

            return list;
        }

        /// <summary>A world without the daily generator: November demand is zero, so only spawned groups exist.</summary>
        private static (VisitorSystem, FixedVisitorWorld) World(ResortNetwork network = null, int capacity = 40)
        {
            var (system, world) = VisitorSim.HotelWorld(capacity, network);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            return (system, world);
        }

        private static void SetSkill(VisitorSystem system, VisitorSkill skill)
        {
            foreach (var v in system.Registry.All)
            {
                v.Skill = skill;
            }
        }

        // --- 6.1 the routine -------------------------------------------------------------------------------------

        [Test]
        public void Guests_GoOutBetweenLiftOpeningAnd11_SkiAndAreHomeAt21()
        {
            var (system, world) = World();
            Guests(system, world);
            SetSkill(system, VisitorSkill.Intermediate);
            var outAt8 = 0;
            var outAt1130 = 0;
            var skiedOrRode = false;
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(21.5), 10, t =>
            {
                foreach (var v in system.Registry.All)
                {
                    if (t == At(8.0))
                    {
                        outAt8 += v.IsOutside ? 1 : 0;
                    }

                    if (t == At(11.5))
                    {
                        outAt1130 += v.IsOutside ? 1 : 0;
                    }

                    skiedOrRode |= v.State == VisitorState.Skiing || v.State == VisitorState.Riding;
                }
            });

            Assert.AreEqual(0, outAt8, "nobody before the start times");
            Assert.AreEqual(16, outAt1130, "everyone is out by 11:30");
            Assert.IsTrue(skiedOrRode);
            foreach (var v in system.Registry.All)
            {
                Assert.AreEqual(VisitorState.InAccommodation, v.State, "home at night");
            }
        }

        [Test]
        public void MorningStart_GuestsGoOutAtDifferentTimesBetween0800And1100()
        {
            var (system, world) = World();
            Guests(system, world, 8);
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(7.0), 30);
            var starts = system.Registry.Groups.Where(g => g.Kind == VisitorKind.StayGuest && !double.IsNaN(g.GoOutAt))
                .Select(g => VisitorSystem.HourOf((long)g.GoOutAt)).ToList();

            Assert.AreEqual(8, starts.Count, "every guest group plans its start");
            foreach (var hour in starts)
            {
                Assert.That(hour, Is.InRange(8.0, 11.0), "visitor-day-routine \"Morning start\"");
            }

            Assert.Greater(starts.Distinct().Count(), 1, "not all at once");
        }

        [Test]
        public void ThePlanToday_SaysSkiingUntilClosingTime()
        {
            var (system, world) = World();
            var group = Guests(system, world, 1)[0];
            var v = system.Registry.Find(group.Members[0]);
            CollectionAssert.Contains(system.PlanToday(v, At(10.0)), "Skiing until 17:30");
        }

        [Test]
        public void EarlyGuest_JoinsTheQueueBeforeOpening_AndBoardsFrom0830()
        {
            var (system, world) = World();
            var group = Guests(system, world, 1)[0];
            SetSkill(system, VisitorSkill.Intermediate);
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(8.0), 30);
            group.GoOutAt = double.NaN;
            var early = group.Members[0];
            system.DropAt(world, early, world.Network.LiftBase(world.Network.Lifts.Keys.First()), At(8.2)); // reached the lift at 08:12
            var queuedBeforeOpening = false;
            VisitorSim.Run(system, world, At(8.2), At(8.5) - 10, 5, _ =>
            {
                foreach (var id in group.Members)
                {
                    var v = system.Registry.Find(id);
                    Assert.AreNotEqual(VisitorState.Riding, v.State, "nobody boards before 08:30");
                    queuedBeforeOpening |= v.State == VisitorState.Queueing;
                }
            });

            Assert.IsTrue(queuedBeforeOpening, "the early guest joins the lift's queue before it opens");
            var rode = false;
            VisitorSim.Run(system, world, At(8.5) - 10, At(10.0), 5, _ =>
                rode |= group.Members.Any(id => system.Registry.Find(id).State == VisitorState.Riding));
            Assert.IsTrue(rode, "and boards once it opens");
        }

        [Test]
        public void WithoutALoop_GuestsStayIn()
        {
            var net = ResortNetworkBuilder.Build(new[] { VisitorTestWorld.Lift(1, 1000f, 300f, 900f) }, new FakeSlopes(),
                new[] { VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y) }, VisitorTestWorld.InValley);
            var (system, world) = World(net);
            Guests(system, world, 1);
            VisitorSim.Run(system, world, At(8.0), At(13.0), 30, _ =>
            {
                foreach (var v in system.Registry.All)
                {
                    Assert.AreEqual(VisitorState.InAccommodation, v.State);
                }
            });
        }

        [Test]
        public void AnArrivalAt1630_DoesNotGoOut()
        {
            var (system, world) = World();
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 2, 5, At(16.5));
            Assert.IsTrue(double.IsNaN(group.GoOutAt));
            VisitorSim.Run(system, world, At(16.5), At(18.0), 30);
            foreach (var id in group.Members)
            {
                Assert.AreNotEqual(VisitorState.Skiing, system.Registry.Find(id).State);
                Assert.AreNotEqual(VisitorState.Queueing, system.Registry.Find(id).State);
            }
        }

        [Test]
        public void AtClosing_NobodyJoinsAQueue_AndEveryoneWalksHome()
        {
            var (system, world) = World();
            Guests(system, world);
            SetSkill(system, VisitorSkill.Intermediate);
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(16.0), 10);
            var queuedAt16 = new HashSet<int>();
            foreach (var q in system.Queues.Values)
            {
                queuedAt16.UnionWith(q);
            }

            // visitor-day-routine "Still skiing at four": between 16:00 and closing visitors keep joining queues.
            var joinedAfter16 = new HashSet<int>();
            VisitorSim.Run(system, world, At(16.0), At(17.5), 10, _ =>
            {
                foreach (var q in system.Queues.Values)
                {
                    joinedAfter16.UnionWith(q.Where(id => !queuedAt16.Contains(id)));
                }
            });
            Assert.Greater(joinedAfter16.Count, 0, "visitors still join queues after 16:00, until the lifts close at 17:30");

            var queuedAtClosing = new HashSet<int>();
            foreach (var q in system.Queues.Values)
            {
                queuedAtClosing.UnionWith(q);
            }

            VisitorSim.Run(system, world, At(17.5), At(19.0), 10, _ =>
            {
                foreach (var q in system.Queues.Values)
                {
                    foreach (var id in q)
                    {
                        Assert.IsTrue(queuedAtClosing.Contains(id), "only those already queued at 17:30 stay in the queue");
                    }
                }
            });

            // Rides and walks take game hours in real-time motion: visitors still out are sent home by the 21:00 night.
            VisitorSim.Run(system, world, At(19.0), At(21.1), 10);
            foreach (var v in system.Registry.All)
            {
                Assert.IsFalse(v.IsOutside, $"visitor {v.Id} is home after 21:00 ({v.State})");
            }
        }

        [Test]
        public void InTheEvening_SomeGuestsVisitAVenue()
        {
            var (system, world) = World();
            world.VenueList.Add(new VisitorVenue(1, new float2(950f, 150f), "Bar 1"));
            Guests(system, world);
            var visited = false;
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(21.5), 20, _ =>
            {
                foreach (var v in system.Registry.All)
                {
                    visited |= v.State == VisitorState.InVenue;
                }
            });

            Assert.IsTrue(visited);
        }

        [Test]
        public void AGroup_LeavesOnDayStartPlusN()
        {
            var (system, world) = World();
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 2, 3, At(12.0));
            VisitorSim.Run(system, world, At(12.0), At(6.5, Day + 3), 600);
            Assert.IsNotNull(system.Registry.FindGroup(group.Id), "still here before 07:00 on day 3");
            VisitorSim.Run(system, world, At(6.5, Day + 3), At(7.5, Day + 3), 600);
            Assert.IsNull(system.Registry.FindGroup(group.Id), "gone after 07:00 on day 3");
        }

        [Test]
        public void DayVisitors_LeaveTheLotBy18()
        {
            var (system, world) = World();
            var group = system.Spawn(world, VisitorKind.DayVisitor, world.ParkingLotList[0], 3, 1, At(9.0));
            var outside = false;
            VisitorSim.Run(system, world, At(9.0), At(21.1), 10, _ =>
            {
                if (system.Registry.FindGroup(group.Id) != null)
                {
                    foreach (var id in group.Members)
                    {
                        outside |= system.Registry.Find(id).IsOutside;
                    }
                }
            });

            Assert.IsTrue(outside, "they went skiing");
            Assert.IsNull(system.Registry.FindGroup(group.Id), "gone by the night (rides take game hours in real-time motion)");
        }

        // --- 6.2 movement ----------------------------------------------------------------------------------------

        [Test]
        public void TheNearestOfTwoLifts_IsChosen()
        {
            var lifts = new[] { VisitorTestWorld.Lift(1, 1000f, 300f, 900f), VisitorTestWorld.Lift(2, 1300f, 300f, 900f) };
            var slopes = new FakeSlopes().Zone(1, 1000f, 908f).Zone(2, 1000f, 290f).Zone(3, 1300f, 908f).Zone(4, 1300f, 290f)
                .Slope(1, PisteColour.Blue, 1, 2).Slope(2, PisteColour.Blue, 3, 4);
            var net = ResortNetworkBuilder.Build(lifts, slopes, new[] { VisitorTestWorld.Hotel(1, 1250f, 200f) }, VisitorTestWorld.InValley);
            var (system, world) = World(net);
            world.AccommodationList[0] = new VisitorHome(VisitorHomeKind.Hotel, 1, new float2(1250f, 200f), 40, 75.0, "Hotel 1");
            Guests(system, world, 1);
            SetSkill(system, VisitorSkill.Intermediate);
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(11.5), 10);
            foreach (var v in system.Registry.All)
            {
                var e = system.Network.Edge(v.Edge);
                Assert.IsTrue(e == null || e.Kind != NetworkEdgeKind.Ride || e.RefId == 2, "rides the nearer lift");
            }

            Assert.IsFalse(system.Queues.TryGetValue(1, out var far) && far.Count > 0, "nobody queues for the far lift");
        }

        [Test]
        public void ABeginner_NeverQueuesForARedOnlyLift()
        {
            var net = VisitorTestWorld.Loop(PisteColour.Red, VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y));
            var (system, world) = World(net);
            Guests(system, world);
            SetSkill(system, VisitorSkill.Beginner);
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(15.0), 10, _ =>
            {
                Assert.IsFalse(system.Queues.TryGetValue(1, out var q) && q.Count > 0);
                foreach (var v in system.Registry.All)
                {
                    Assert.AreNotEqual(VisitorState.Riding, v.State);
                }
            });
        }

        [Test]
        public void BothSlopesFromOneExit_GetUsed()
        {
            var slopes = VisitorTestWorld.LoopZones().Slope(1, PisteColour.Blue, 1, 2).Slope(2, PisteColour.Blue, 1, 2);
            var net = ResortNetworkBuilder.Build(new[] { VisitorTestWorld.Lift(1, 1000f, 300f, 900f) }, slopes,
                new[] { VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y) }, VisitorTestWorld.InValley);
            var (system, world) = World(net);
            Guests(system, world);
            SetSkill(system, VisitorSkill.Novice);
            var used = new HashSet<int>();
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(15.0), 10, _ =>
            {
                foreach (var v in system.Registry.All)
                {
                    if (v.State == VisitorState.Skiing)
                    {
                        used.Add(system.Network.Edge(v.Edge).RefId);
                    }
                }
            });

            CollectionAssert.AreEquivalent(new[] { 1, 2 }, used);
        }

        [Test]
        public void ALoop_RunsRideSkiQueue()
        {
            var (system, world) = World();
            var group = Guests(system, world, 1)[0];
            SetSkill(system, VisitorSkill.Advanced);
            var id = group.Members[0];
            var seen = new List<VisitorState>();
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(9.0), 5);
            system.DropAt(world, id, world.Network.LiftBase(1), At(9.0)); // a 618 m ride takes 206 real s, about 3.4 game hours
            VisitorSim.Run(system, world, At(9.0), At(15.9), 5, _ =>
            {
                var s = system.Registry.Find(id).State;
                if (seen.Count == 0 || seen[seen.Count - 1] != s)
                {
                    seen.Add(s);
                }
            });

            var text = string.Join(",", seen);
            StringAssert.IsMatch("Riding,(Walking,)?Skiing", text, "off the lift into the zone, then down");
            StringAssert.IsMatch("Skiing,(Walking,)?Queueing,Riding", text, "and back into the queue and up");
        }

        // --- 6.3 stuck -------------------------------------------------------------------------------------------

        /// <summary>A lift to a top zone whose only slope ends at a dead-end zone 3 on the mountain.</summary>
        private static ResortNetwork DeadEnd(bool withRescueLift)
        {
            var lifts = new List<NetworkLift> { VisitorTestWorld.Lift(1, 1000f, 300f, 900f) };
            if (withRescueLift)
            {
                lifts.Add(VisitorTestWorld.Lift(2, 1000f, 710f, 900f));
            }

            var slopes = new FakeSlopes().Zone(1, 1000f, 908f).Zone(3, 1000f, 700f).Slope(1, PisteColour.Green, 1, 3);
            return ResortNetworkBuilder.Build(lifts, slopes, new[] { VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y) },
                VisitorTestWorld.InValley);
        }

        [Test]
        public void TwelveVisitorsAtADeadEnd_GiveOneNotificationSaying12_AndANewLiftFreesThem()
        {
            var (system, world) = World(DeadEnd(false));
            var raised = new List<Notification>();
            system.Raised += raised.Add;
            Guests(system, world, 3);
            var zone = world.Network.Zone(3);
            foreach (var v in VisitorSim.All(system))
            {
                system.DropAt(world, v.Id, zone, At(12.0));
            }

            VisitorSim.Run(system, world, At(12.0), At(12.2), 5);
            Assert.AreEqual(1, raised.Count, "one notification for the place");
            Assert.AreEqual(NotificationSeverity.Urgent, raised[0].Severity);
            StringAssert.Contains("12 visitors", raised[0].Message);
            Assert.IsTrue(raised[0].WorldFocus.HasValue);
            Assert.AreEqual(1, system.Stuck.Places.Count);

            world.Network = DeadEnd(true);
            VisitorSim.Run(system, world, At(12.2), At(12.3), 5);
            Assert.AreEqual(0, system.Stuck.Places.Count, "the lift from the end zone frees them");
            foreach (var v in system.Registry.All)
            {
                Assert.AreNotEqual(VisitorState.Stuck, v.State);
            }
        }

        [Test]
        public void AVisitorStillStuckAt19_IsHomeAndCounted()
        {
            var (system, world) = World(DeadEnd(false));
            var group = Guests(system, world, 1)[0];
            system.DropAt(world, group.Members[0], world.Network.Zone(3), At(17.0));
            VisitorSim.Run(system, world, At(17.0), At(19.1), 10);
            Assert.AreEqual(VisitorState.InAccommodation, system.Registry.Find(group.Members[0]).State);
            Assert.AreEqual(1, system.StuckToday);
        }
    }
}
