using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Riders on a cable car: whole cabin loads, groups kept together, up only (cable car task 3.2, specs/cable-car-operation).</summary>
    public sealed class CableCarVisitorTests
    {
        private const int LiftId = 1;
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour) => VisitorSystem.At(Day, hour);

        private sealed class Rig
        {
            public CableCar Car;
            public VisitorSystem System;
            public FixedVisitorWorld World;
            public ResortNetwork Network;
            public long Now;

            /// <summary>Steps the cable car and the visitors together, one second at a time.</summary>
            public void Run(double seconds, System.Action each = null)
            {
                for (var i = 0; i < (int)seconds; i++)
                {
                    CableCarSystem.Step(Car, 1.0);
                    System.Step(World, Now, Now + 1, 1.0);
                    Now++;
                    each?.Invoke();
                }
            }
        }

        private static Rig Make(PisteColour colour = PisteColour.Blue)
        {
            var car = CableCarOperationTests.Car();
            var exit = car.Line.Exit;
            var entrance = car.Line.Entrance;
            var figures = car.Figures;
            var lift = new NetworkLift(LiftId, "Cable car 100 1", entrance, exit, figures.Capacity, figures.Length / figures.TravelTime, NetworkLiftKind.CableCar);
            var slopes = new FakeSlopes().Zone(1, exit.x, exit.y).Zone(2, entrance.x, entrance.y - 20f).Slope(1, colour, 1, 2);
            var network = ResortNetworkBuilder.Build(new List<NetworkLift> { lift }, slopes,
                new[] { VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y) }, VisitorTestWorld.InValley);
            var (system, world) = VisitorSim.HotelWorld(400, network);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            world.LiftCarriers[LiftId] = SessionLiftCarriers.Of(car);
            return new Rig { Car = car, System = system, World = world, Network = network, Now = At(10.0) };
        }

        /// <summary>Queues <paramref name="count"/> visitors in groups of <paramref name="size"/> at the cable car, in order.</summary>
        private static List<int> Queue(Rig rig, int count, int size = 1)
        {
            var ids = new List<int>();
            if (!rig.System.Queues.TryGetValue(LiftId, out var queue))
            {
                rig.System.Queues[LiftId] = queue = new List<int>();
            }

            for (var made = 0; made < count; made += size)
            {
                var group = rig.System.Spawn(rig.World, VisitorKind.StayGuest, rig.World.AccommodationList[0], size, 7, VisitorSystem.At(Day - 1, 19.0));
                foreach (var id in group.Members)
                {
                    var v = rig.System.Registry.Find(id);
                    v.Skill = VisitorSkill.Intermediate;
                    v.State = VisitorState.Queueing;
                    queue.Add(id);
                    ids.Add(id);
                }
            }

            return ids;
        }

        [Test]
        public void FullQueue_TheCabinTakes100_InQueueOrder()
        {
            var rig = Make();
            var ids = Queue(rig, 230);
            rig.Run(2);
            Assert.AreEqual(100, rig.Car.RidersOn(0));
            for (var i = 0; i < ids.Count; i++)
            {
                var v = rig.System.Registry.Find(ids[i]);
                Assert.AreEqual(i < 100 ? VisitorState.Riding : VisitorState.Queueing, v.State, $"visitor {i}");
            }

            CollectionAssert.AreEqual(ids.Skip(100).ToList(), rig.System.Queues[LiftId].Take(130).ToList(), "the rest wait in order");
        }

        [Test]
        public void AGroupThatDoesNotFit_WaitsForTheNextCabin()
        {
            var rig = Make();
            Queue(rig, 97);
            var four = Queue(rig, 4, 4);
            var behind = Queue(rig, 10);
            rig.Run(2);
            Assert.AreEqual(97, rig.Car.RidersOn(0));
            Assert.AreEqual(four[0], rig.System.Queues[LiftId][0], "the group stands at the front");
            Assert.IsTrue(four.All(id => rig.System.Registry.Find(id).State == VisitorState.Queueing));
            Assert.IsTrue(behind.All(id => rig.System.Registry.Find(id).State == VisitorState.Queueing), "nobody overtakes the group");
        }

        [Test]
        public void Riders_RideTheTravelTime_LeaveByTheExit_TheDownCabinIsEmpty()
        {
            var rig = Make();
            var ids = Queue(rig, 80);
            var travel = new CableCarProfile(rig.Car.Length, 12.0).TravelTime;
            var leftAt = -1L;
            var downRiders = 0;
            rig.Run(120.0 + travel + 60.0, () =>
            {
                downRiders = math.max(downRiders, rig.Car.RidersOn(1));
                if (leftAt < 0 && ids.All(id => rig.System.Registry.Find(id).State != VisitorState.Riding))
                {
                    leftAt = rig.Now;
                }
            });

            Assert.AreEqual(0, downRiders, "the cabin coming down carries no one");
            Assert.AreEqual(At(10.0) + 120 + travel, leftAt, 3.0, "off the cabin when it arrives at the top");
            Assert.AreEqual(0, rig.Car.RidersOn(0));
            Assert.IsFalse(ids.Any(id => rig.System.Registry.Find(id).State == VisitorState.Queueing || rig.System.Registry.Find(id).State == VisitorState.Riding));
        }

        [Test]
        public void ASlopeFromTheTopExit_IsReached_ByRidingTheCableCar()
        {
            var rig = Make();
            Assert.IsTrue(rig.Network.LiftAllowed(LiftId, VisitorSkill.Intermediate));
            var group = rig.System.Spawn(rig.World, VisitorKind.StayGuest, rig.World.AccommodationList[0], 1, 7, VisitorSystem.At(Day - 1, 19.0));
            var v = rig.System.Registry.Find(group.Members[0]);
            v.Skill = VisitorSkill.Intermediate;
            rig.System.DropAt(rig.World, v.Id, rig.Network.Zone(2), rig.Now);
            var rode = false;
            var skied = false;
            rig.Run(3600.0, () =>
            {
                rode |= v.State == VisitorState.Riding && v.LiftId == LiftId;
                skied |= rode && v.State == VisitorState.Skiing;
            });

            Assert.IsTrue(rode, "queued for and rode the cable car");
            Assert.IsTrue(skied, "and skied the slope from its top exit");
        }
    }
}
