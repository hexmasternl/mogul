using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Who rents a locker, the price, refusals, freeing and locker income (game-play-guest-amenities tasks 6.1, 6.2).</summary>
    public sealed class LockerTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        /// <summary>A locker room 70 m from the loop's lift base (1000, 290).</summary>
        public static VisitorAmenity Room(int id, int lockers = 80) =>
            new VisitorAmenity(id, AmenityKind.Lockers, new float2(1050f, 240f), new float2(0f, 1f), lockers, "Lockers " + id);

        /// <param name="setup">Runs before the visitors arrive (they go out, and rent, on arrival).</param>
        private static (VisitorSystem, FixedVisitorWorld, List<Visitor>) DayVisitors(int count, int lockers = 80, System.Action<VisitorSystem> setup = null)
        {
            var (system, world) = VisitorSim.HotelWorld(1);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            world.AmenityList.Add(Room(1, lockers));
            setup?.Invoke(system);
            var ours = new List<Visitor>();
            while (ours.Count < count)
            {
                var g = system.Spawn(world, VisitorKind.DayVisitor, world.ParkingLotList[0], System.Math.Min(4, count - ours.Count), 1, At(9.0));
                ours.AddRange(g.Members.Select(system.Registry.Find));
            }

            return (system, world, ours);
        }

        [Test]
        public void AStayGuestLivingNearALift_NeverRents()
        {
            var (system, world) = VisitorSim.HotelWorld(4);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            world.AmenityList.Add(Room(1));
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 2, 5, At(19.0, Day - 1));
            var rented = false;
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(13.0), 10, _ => rented |= g.Members.Any(id => system.Registry.Find(id).LockerRoom >= 0));
            Assert.IsFalse(rented, "the hotel is 90 m from the lift base");
            Assert.AreEqual(0, system.Income.LockersToday);
        }

        [Test]
        public void DayVisitors_Rent_AndAFullRoomTurnsTheRestAway()
        {
            var full = 0;
            var (system, world, ours) = DayVisitors(4, 2, s => s.LockerRefused += (room, _, price) => full += room < 0 && !price ? 1 : 0);
            VisitorSim.Run(system, world, At(9.0), At(11.0));
            Assert.AreEqual(2, system.LockersInUse(1));
            Assert.AreEqual(2, full);
            Assert.AreEqual(10, system.Income.LockersToday);
        }

        [Test]
        public void AtTl20_EveryoneRefuses()
        {
            var refused = 0;
            var (system, world, ours) = DayVisitors(8, 80, s =>
            {
                s.LockerPricing.Price = 20;
                s.LockerRefused += (_, __, price) => refused += price ? 1 : 0;
            });
            VisitorSim.Run(system, world, At(9.0), At(11.0));
            Assert.AreEqual(8, refused);
            Assert.AreEqual(0, system.LockersInUse(1));
            Assert.AreEqual(0, system.Income.LockersToday);
        }

        [Test]
        public void ThePrice_Is0To99_Default5()
        {
            var pricing = new LockerPricing();
            Assert.AreEqual(5, pricing.Price);
            pricing.Price = 150;
            Assert.AreEqual(99, pricing.Price);
            pricing.Price = -3;
            Assert.AreEqual(0, pricing.Price);
        }

        [Test]
        public void Lockers_AreFreeAfter1600()
        {
            var (system, world, ours) = DayVisitors(4);
            VisitorSim.Run(system, world, At(9.0), At(11.0));
            Assert.AreEqual(4, system.LockersInUse(1));
            Assert.IsTrue(ours.All(v => v.Thoughts.Items.Any(x => x.Kind == ThoughtKind.LockerHandy)), "Handy to leave my bag in a locker.");
            VisitorSim.Run(system, world, At(11.0), At(20.9));
            Assert.AreEqual(0, system.LockersInUse(1));
        }

        // 6.2

        [Test]
        public void FortyRentalsAtTl5_BookTl200_ResetByDay()
        {
            var (system, world, ours) = DayVisitors(40);
            VisitorSim.Run(system, world, At(9.0), At(11.0));
            Assert.AreEqual(200, system.Income.LockersToday);
            Assert.AreEqual(200, system.Income.LockersSeason);
            Assert.AreEqual(200, system.Income.ByLockerRoomToday[new StructureRef(StructureKind.Amenity, 1)]);
            Assert.AreEqual(200, new IncomeCategories(system.Income).Get(IncomeCategories.Lockers).Today);
            system.Income.StartDay(Day + 1);
            Assert.AreEqual(0, system.Income.LockersToday);
            Assert.AreEqual(200, system.Income.LockersSeason);
        }
    }
}
