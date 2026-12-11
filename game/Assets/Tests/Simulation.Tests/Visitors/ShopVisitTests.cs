using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Shop visits after skiing (game-play-ski-rental-and-shop task 5.1).</summary>
    public sealed class ShopVisitTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        private static VisitorRetail Shop(int id, int capacity, float2? at = null) =>
            new VisitorRetail(id, RetailKind.Shop, at ?? VisitorSim.HotelAt + new float2(40f, 0f), new float2(0f, 1f), 0, capacity, "Shop " + id);

        private static (VisitorSystem, FixedVisitorWorld, HashSet<int>) World(VisitorKind kind, int groups)
        {
            var (system, world) = VisitorSim.HotelWorld(groups * 4 + 8);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            system.Tuning.WalkSpeed *= 50f; // reach the shop before closing in game time (real-time motion makes walks take game hours)
            for (var i = 0; i < groups; i++)
            {
                var home = kind == VisitorKind.StayGuest ? world.AccommodationList[0] : world.ParkingLotList[0];
                system.Spawn(world, kind, home, 4, kind == VisitorKind.StayGuest ? 7 : 1, kind == VisitorKind.StayGuest ? At(19.0, Day - 1) : At(8.6));
            }

            var ours = new HashSet<int>(system.Registry.All.Select(v => v.Id));
            foreach (var v in system.Registry.All)
            {
                v.Skill = VisitorSkill.Intermediate;
                v.Rental = false;
            }

            return (system, world, ours);
        }

        private static List<(int Shop, int Visitor, int Sale)> Day1(VisitorSystem system, FixedVisitorWorld world, HashSet<int> ours, System.Action<long> each = null)
        {
            var sales = new List<(int, int, int)>();
            system.ShopLeft += (shop, who, sale) =>
            {
                if (ours.Contains(who))
                {
                    sales.Add((shop, who, sale));
                }
            };
            var stay = system.Registry.All.Any(v => ours.Contains(v.Id) && v.Kind == VisitorKind.StayGuest);
            VisitorSim.Run(system, world, stay ? At(19.0, Day - 1) : At(8.5), At(20.5), 10, each); // day visitors would leave at the 21:00 night
            return sales;
        }

        [Test]
        public void AboutFifteenOfAHundredDayVisitors_Shop()
        {
            var (system, world, ours) = World(VisitorKind.DayVisitor, 25);
            world.RetailList.Add(Shop(1, 500, VisitorSim.LotAt + new float2(20f, 0f)));
            var entered = new HashSet<int>();
            system.ShopEntered += (_, who) =>
            {
                if (ours.Contains(who))
                {
                    Assert.IsTrue(entered.Add(who), "at most one shop visit per day");
                }
            };
            Day1(system, world, ours);
            Assert.That(entered.Count, Is.InRange(5, 28), "about 15 % of 100");
        }

        [Test]
        public void AFullSlopeSideShop_TurnsTheNinthAway()
        {
            var (system, world, ours) = World(VisitorKind.StayGuest, 10);
            system.Tuning.ShopChanceStay = 1f;
            system.Tuning.ShopMinMinutes = system.Tuning.ShopMaxMinutes = 120f;
            world.RetailList.Add(Shop(1, 8));
            var full = 0;
            var most = 0;
            system.ShopFull += (_, who) => full += ours.Contains(who) ? 1 : 0;
            Day1(system, world, ours, _ => most = math.max(most, system.ShoppersIn(1)));
            Assert.AreEqual(8, most, "never more than 8 inside");
            Assert.Greater(full, 0, "later shoppers find it full");
        }

        [Test]
        public void ATl40Sale_BooksTl10()
        {
            var (system, world, ours) = World(VisitorKind.StayGuest, 2);
            system.Tuning.ShopChanceStay = 1f;
            var money = system.Money;
            system.Money = new Mogul.Simulation.Economy.VisitorMoney(money.ToleranceMin, money.ToleranceMax, money.RentalExpectedTaler, 1f, 40, 40, money.ShopMargin,
                money.LockerExpectedTaler, money.KidsGroupLessonValueTaler, money.AdultGroupLessonValueTaler, money.PrivateLessonValueTaler, money.PriceReputationWeight);
            world.RetailList.Add(Shop(1, 20));
            var sales = Day1(system, world, ours);
            Assert.Greater(sales.Count, 0);
            Assert.IsTrue(sales.All(s => s.Sale == 40));
            Assert.AreEqual(10L * sales.Count, system.Income.ShopToday);
            Assert.IsTrue(system.ShopSalesToday.TryGetValue(1, out var counted));
            Assert.AreEqual(sales.Count, counted, "the shop's sales today (details panel, task 7.2)");
        }

        [Test]
        public void EveryoneLeavesAt19()
        {
            var (system, world, ours) = World(VisitorKind.StayGuest, 3);
            system.Tuning.ShopChanceStay = 1f;
            system.Tuning.ShopMinMinutes = system.Tuning.ShopMaxMinutes = 600f;
            world.RetailList.Add(Shop(1, 20));
            var inside = 0;
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(18.9), 10, _ => inside = math.max(inside, system.ShoppersIn(1)));
            Assert.Greater(inside, 0, "shoppers inside before closing");
            VisitorSim.Run(system, world, At(18.9), At(19.05), 10);
            Assert.AreEqual(0, system.ShoppersIn(1));
        }

        [Test]
        public void NoShop_NoVisits_AndTheSameSeedGivesTheSameSales()
        {
            var (system, world, ours) = World(VisitorKind.StayGuest, 4);
            system.Tuning.ShopChanceStay = 1f;
            Assert.IsEmpty(Day1(system, world, ours));

            var (a, worldA, oursA) = World(VisitorKind.StayGuest, 6);
            var (b, worldB, oursB) = World(VisitorKind.StayGuest, 6);
            worldA.RetailList.Add(Shop(1, 20));
            worldB.RetailList.Add(Shop(1, 20));
            var salesA = Day1(a, worldA, oursA);
            var salesB = Day1(b, worldB, oursB);
            Assert.Greater(salesA.Count, 0);
            CollectionAssert.AreEqual(salesA, salesB);
            Assert.AreEqual(a.Income.ShopToday, b.Income.ShopToday);
        }
    }
}
