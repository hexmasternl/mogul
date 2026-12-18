using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// lodging-guests "Each type attracts its own budgets" and visitor-arrivals "Stay groups have a budget"
    /// (game-play-chalets-guesthouses-hostels 6.2).
    /// </summary>
    public sealed class StayBudgetTests
    {
        private static int[] Count(BudgetMix mix, int groups = 1000, int firstId = 1)
        {
            var counts = new int[4];
            for (var id = firstId; id < firstId + groups; id++)
            {
                counts[(int)VisitorSystem.BudgetFor(mix, id)]++;
            }

            return counts;
        }

        [Test]
        public void OnlyEconomyInHostels()
        {
            var counts = Count(LodgingCatalogue.HostelBudgets);
            Assert.AreEqual(1000, counts[(int)VisitorBudget.Economy]);
        }

        [Test]
        public void ChaletGuests_ArePremiumOrLuxury_InRoughlyEqualShares()
        {
            var counts = Count(LodgingCatalogue.ChaletBudgets);
            Assert.AreEqual(0, counts[(int)VisitorBudget.Economy] + counts[(int)VisitorBudget.Standard]);
            Assert.That(counts[(int)VisitorBudget.Premium], Is.InRange(400, 600));
            Assert.That(counts[(int)VisitorBudget.Luxury], Is.InRange(400, 600));
        }

        [Test]
        public void GuesthouseGuests_ApproachTheirMix()
        {
            var counts = Count(LodgingCatalogue.GuesthouseBudgets, 2000, 5000);
            Assert.AreEqual(0, counts[(int)VisitorBudget.Premium] + counts[(int)VisitorBudget.Luxury]);
            Assert.That(counts[(int)VisitorBudget.Economy], Is.InRange(700, 900), "40 % of 2,000");
        }

        [TestCase(0.0f, VisitorBudget.Economy)]
        [TestCase(0.399f, VisitorBudget.Economy)]
        [TestCase(0.4f, VisitorBudget.Standard)]
        [TestCase(0.9999f, VisitorBudget.Standard)]
        public void Pick_WalksTheShares(float roll, VisitorBudget budget) =>
            Assert.AreEqual(budget, LodgingCatalogue.GuesthouseBudgets.Pick(roll));

        [Test]
        public void AnUnsetMix_IsRegular()
        {
            Assert.IsFalse(default(BudgetMix).IsSet);
            for (var id = 1; id <= 200; id++)
            {
                var b = VisitorSystem.BudgetFor(default, id);
                Assert.IsTrue(b == VisitorBudget.Economy || b == VisitorBudget.Standard);
            }
        }

        [Test]
        public void RegularApartmentGuests_AreEconomyOrStandard_AndDayVisitorsAreStandard()
        {
            var (system, world) = VisitorSim.HotelWorld(capacity: 200);
            world.AccommodationList[0] = new VisitorHome(VisitorHomeKind.Apartment, 1, VisitorSim.HotelAt, 200, 75.0, "Apartment 1", BudgetMix.Regular);
            var day = VisitorSim.DayOf(2027, 1, 12);
            system.Step(world, VisitorSystem.At(day, 5.9), VisitorSystem.At(day, 6.1));
            var stay = 0;
            foreach (var g in system.Registry.Groups)
            {
                if (g.Kind == VisitorKind.StayGuest)
                {
                    stay++;
                    Assert.IsTrue(g.Budget == VisitorBudget.Economy || g.Budget == VisitorBudget.Standard, g.Budget.ToString());
                }
                else
                {
                    Assert.AreEqual(VisitorBudget.Standard, g.Budget, "day visitors are standard");
                }
            }

            Assert.Greater(stay, 0);
        }

        [Test]
        public void ChaletBookings_GetPremiumOrLuxury()
        {
            var (system, world) = VisitorSim.HotelWorld(capacity: 200);
            world.AccommodationList[0] = new VisitorHome(VisitorHomeKind.Lodging, 1, VisitorSim.HotelAt, 200, 75.0, "Large chalet 1",
                LodgingCatalogue.ChaletBudgets);
            world.ParkingLotList.Clear();
            var day = VisitorSim.DayOf(2027, 1, 12);
            system.Step(world, VisitorSystem.At(day, 5.9), VisitorSystem.At(day, 6.1));
            var stays = system.Registry.Groups.Where(g => g.Kind == VisitorKind.StayGuest).ToList(); // day visitors still come by car
            Assert.Greater(stays.Count, 0);
            foreach (var g in stays)
            {
                Assert.IsTrue(g.Budget == VisitorBudget.Premium || g.Budget == VisitorBudget.Luxury, g.Budget.ToString());
            }
        }

        [Test]
        public void TheBudget_DoesNotChangeTheGroupsASeedGenerates()
        {
            // Same seed, same world, different budget mixes: the budget must not consume the generator stream.
            var regular = Generate(BudgetMix.Regular);
            var luxurious = Generate(BudgetMix.Luxurious);
            Assert.Greater(regular.Count, 0);
            CollectionAssert.AreEqual(regular, luxurious);
        }

        private static List<string> Generate(BudgetMix mix)
        {
            var (system, world) = VisitorSim.HotelWorld(capacity: 200);
            world.AccommodationList[0] = new VisitorHome(VisitorHomeKind.Apartment, 1, VisitorSim.HotelAt, 200, 75.0, "Apartment 1", mix);
            var day = VisitorSim.DayOf(2027, 1, 12);
            for (var d = 0; d < 3; d++)
            {
                system.Step(world, VisitorSystem.At(day + d, 5.9), VisitorSystem.At(day + d, 6.1));
            }

            var list = new List<string>();
            foreach (var g in system.Registry.Groups)
            {
                var members = new List<string>();
                foreach (var id in g.Members)
                {
                    var v = system.Registry.Find(id);
                    members.Add($"{v.Sex}/{v.Sport}/{v.Skill}/{v.AppearanceSeed}");
                }

                list.Add($"{g.Id} {g.Kind} {g.HomeKind} {g.StayStartDay}+{g.StayDays} {g.ArriveAt} {g.NightlyPriceTaler} {g.Tolerance} " + string.Join(",", members));
            }

            return list;
        }
    }
}
