using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Rental visits before the first lift, the accept rule and payment (game-play-ski-rental-and-shop tasks 4.1, 4.2).</summary>
    public sealed class RentalVisitTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        private static VisitorRetail Rental(int id, float2 at, int rate = 90) =>
            new VisitorRetail(id, RetailKind.Rental, at, new float2(0f, 1f), rate, 0, "Rental " + id);

        /// <summary>The stay guests the test spawned (the daily generator may add day visitors).</summary>
        private static IEnumerable<Visitor> Ours(VisitorSystem system) =>
            system.Registry.All.Where(v => Spawned.Contains(v.Id)).ToList();

        private static readonly HashSet<int> Spawned = new HashSet<int>();

        private static (VisitorSystem, FixedVisitorWorld) World(int groups, bool rental = true)
        {
            var (system, world) = VisitorSim.HotelWorld(groups * 4 + 8);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            for (var i = 0; i < groups; i++)
            {
                system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, 7, At(19.0, Day - 1));
            }

            Spawned.Clear();
            Spawned.UnionWith(system.Registry.All.Select(x => x.Id));
            foreach (var v in Ours(system))
            {
                v.Skill = VisitorSkill.Intermediate;
                v.Rental = rental;
            }

            return (system, world);
        }

        /// <summary>Runs the morning; returns per visitor whether they were at a rental before their first lift.</summary>
        private static Dictionary<int, bool> Morning(VisitorSystem system, FixedVisitorWorld world, double until = 12.0)
        {
            var atRental = new HashSet<int>();
            var rentalBeforeLift = new Dictionary<int, bool>();
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(until), 10, _ =>
            {
                foreach (var v in Ours(system))
                {
                    if (v.RetailPhase >= 1)
                    {
                        atRental.Add(v.Id);
                    }

                    if ((v.State == VisitorState.Queueing || v.State == VisitorState.Riding) && !rentalBeforeLift.ContainsKey(v.Id))
                    {
                        rentalBeforeLift[v.Id] = atRental.Contains(v.Id);
                    }
                }
            });
            return rentalBeforeLift;
        }

        [Test]
        public void ARentalVisitor_VisitsTheRentalBeforeALift()
        {
            var (system, world) = World(1);
            world.RetailList.Add(Rental(1, VisitorSim.HotelAt + new float2(30f, 0f)));
            var firstLift = Morning(system, world);
            Assert.AreEqual(4, firstLift.Count, "all four reach a lift");
            Assert.IsTrue(firstLift.Values.All(b => b), "each was at the rental first");
            Assert.IsTrue(Ours(system).All(v => v.RentedUntilDay >= Day));
        }

        [Test]
        public void WithoutARental_VisitorsGoStraightToALift_AndNonRentalVisitorsNeverVisit()
        {
            var (system, world) = World(1);
            var firstLift = Morning(system, world);
            Assert.AreEqual(4, firstLift.Count);
            Assert.IsTrue(firstLift.Values.All(b => !b));

            var (system2, world2) = World(1, rental: false);
            world2.RetailList.Add(Rental(1, VisitorSim.HotelAt + new float2(30f, 0f)));
            var firstLift2 = Morning(system2, world2);
            Assert.AreEqual(4, firstLift2.Count);
            Assert.IsTrue(firstLift2.Values.All(b => !b), "visitors with their own gear never visit");
            Assert.AreEqual(0, system2.Income.RentalToday);
        }

        [Test]
        public void TheNearerRental_IsChosen()
        {
            var (system, world) = World(1);
            world.RetailList.Add(Rental(1, VisitorSim.HotelAt + new float2(300f, 0f)));
            world.RetailList.Add(Rental(2, VisitorSim.HotelAt + new float2(0f, 40f), 45));
            var served = new List<int>();
            system.RentalServed += (id, who, _) => { if (Spawned.Contains(who)) served.Add(id); };
            Morning(system, world);
            CollectionAssert.AreEqual(new[] { 2, 2, 2, 2 }, served);
        }

        [Test]
        public void ManyArrivals_AreServedAtTheRentalRate()
        {
            var (system, world) = World(8);
            world.RetailList.Add(Rental(1, VisitorSim.HotelAt + new float2(30f, 0f), 45));
            var clock = 0L;
            var times = new List<long>();
            var full = 0;
            system.RentalServed += (_, who, __) => { if (Spawned.Contains(who)) times.Add(clock); };
            system.RentalRefused += (_, who, reason) => full += Spawned.Contains(who) && reason == RentalRefusal.Full ? 1 : 0;
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(13.0), 10, t => clock = t);
            Assert.AreEqual(32, times.Count + full, "every rental visitor is served or leaves");
            Assert.Greater(times.Count, 20);
            foreach (var start in times)
            {
                Assert.LessOrEqual(times.Count(x => x >= start && x < start + 3600), 46, "at most 45 per game hour");
            }
        }

        [Test]
        public void AtTl25_AllRent_AndPayTheRemainingSkiDays()
        {
            var (system, world) = World(5);
            world.RetailList.Add(Rental(1, VisitorSim.HotelAt + new float2(30f, 0f)));
            var refused = 0;
            system.RentalServed += (_, who, accepted) => refused += Spawned.Contains(who) && !accepted ? 1 : 0;
            Morning(system, world);
            Assert.AreEqual(0, refused);
            var v = Ours(system).First();
            var daysLeft = v.StayStartDay + v.StayDays - Day;
            Assert.Greater(daysLeft, 0);
            Assert.AreEqual(Day + daysLeft - 1, v.RentedUntilDay);
            Assert.GreaterOrEqual(system.Income.RentalToday, 20 * 25 * daysLeft, "Tl 25 per remaining ski day each");
            Assert.AreEqual(system.Income.RentalToday, system.Income.ByRetailToday[new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Retail, 1)]);

            var visitedNextDay = false;
            VisitorSim.Run(system, world, At(12.0), At(12.0, Day + 1), 20, _ => visitedNextDay |= Ours(system).Any(x => x.RetailId >= 0));
            Assert.IsFalse(visitedNextDay, "rented gear lasts the stay");
        }

        [Test]
        public void AtTl60_AllRefuse_AndStillSki()
        {
            var (system, world) = World(5);
            world.RetailList.Add(Rental(1, VisitorSim.HotelAt + new float2(30f, 0f)));
            system.RentalPricing.Price = 60;
            var refused = 0;
            system.RentalRefused += (_, who, reason) => refused += Spawned.Contains(who) && reason == RentalRefusal.Price ? 1 : 0;
            var firstLift = Morning(system, world);
            Assert.AreEqual(20, refused);
            Assert.AreEqual(20, firstLift.Count, "all still reach a lift");
            Assert.AreEqual(0, system.Income.RentalToday);
            Assert.IsTrue(Ours(system).All(x => x.RentedUntilDay >= Day), "they go without for the stay");
        }

        [Test]
        public void AThirtyMinuteWait_LeavesWithoutGear_AndRecordsFull()
        {
            var (system, world) = World(1);
            world.RetailList.Add(Rental(1, VisitorSim.HotelAt + new float2(30f, 0f), 1));
            var full = 0;
            system.RentalRefused += (_, who, reason) => full += Spawned.Contains(who) && reason == RentalRefusal.Full ? 1 : 0;
            var firstLift = Morning(system, world);
            Assert.GreaterOrEqual(full, 3, "with one served per hour the others give up after 30 minutes");
            Assert.AreEqual(4, firstLift.Count, "they ski without gear");
            Assert.IsTrue(Ours(system).Count(v => v.WentWithoutDay == Day) >= 3);
        }
    }
}
