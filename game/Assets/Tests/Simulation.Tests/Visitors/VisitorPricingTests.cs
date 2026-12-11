using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Prices, refusals, the stay payment and lift passes (game-play-visitor-spawning 4.1–4.3).</summary>
    public sealed class VisitorPricingTests
    {
        private static readonly StructureRef HotelRef = new StructureRef(StructureKind.Hotel, 1);
        private static readonly int[] DefaultPassPrices = { 45, 120, 190, 250 };

        // --- 4.1 ---------------------------------------------------------------------------------------------------

        [Test]
        public void ANewHotel_IsPricedAtItsRoundedNightlyValue()
        {
            var book = new PriceBook();
            Assert.AreEqual(75, book.PriceOf(HotelRef, 75.0));
            Assert.AreEqual(75, book.PriceOf(HotelRef, 74.6), "rounded");
            Assert.IsFalse(book.IsSet(HotelRef));
            Assert.AreEqual(9_999, book.SetPrice(HotelRef, 12_000), "clamped to 9,999");
            Assert.AreEqual(0, book.SetPrice(HotelRef, -4), "clamped to 0");
            Assert.AreEqual(0, book.PriceOf(HotelRef, 75.0));
        }

        [Test]
        public void Price300_Value75_Reputation50_AllTwentyGroupsRefuse()
        {
            var tuning = VisitorTuning.CreateDefault();
            var random = new Random(7);
            var factor = Factor(50f);
            for (var i = 0; i < 20; i++)
            {
                var tolerance = random.NextFloat(Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Visitors.ToleranceMin, Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Visitors.ToleranceMax);
                Assert.IsFalse(PriceRules.Accepts(300, 75.0, factor, factor, tolerance), $"group {i} accepts");
            }
        }

        [Test]
        public void PriceEqualToValue_MostGroupsAccept()
        {
            var tuning = VisitorTuning.CreateDefault();
            var random = new Random(11);
            var factor = Factor(50f);
            var accepted = 0;
            for (var i = 0; i < 20; i++)
            {
                if (PriceRules.Accepts(75, 75.0, factor, factor, random.NextFloat(Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Visitors.ToleranceMin, Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Visitors.ToleranceMax)))
                {
                    accepted++;
                }
            }

            Assert.Greater(accepted, 10, "most of 20 accept");
        }

        [Test]
        public void TheGenerator_BooksNobody_AtTriplePrice_AndCountsTheRefusals()
        {
            var (system, world) = VisitorSim.HotelWorld(capacity: 200);
            system.Prices.SetPrice(HotelRef, 300);
            world.ParkingLotList.Clear();
            var day = VisitorSim.DayOf(2027, 1, 12);
            system.Step(world, VisitorSystem.At(day, 5.9), VisitorSystem.At(day, 6.1));
            Assert.AreEqual(0, system.Registry.Groups.Count(g => g.Kind == VisitorKind.StayGuest), "no stay guest books; day visitors still come by car");
            Assert.Greater(system.Refusals.CountOn(HotelRef, day, 7), 0);
        }

        // --- 4.2 ---------------------------------------------------------------------------------------------------

        [Test]
        public void TwoGuests_SevenNights_At80_Pay1120_AsAccommodationIncome()
        {
            var (system, world) = VisitorSim.HotelWorld();
            system.Prices.SetPrice(HotelRef, 80);
            var now = VisitorSystem.At(VisitorSim.DayOf(2027, 1, 12), 12.0);
            system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 2, 7, now);
            Assert.AreEqual(1_120, system.Income.AccommodationToday);
            Assert.AreEqual(1_120, system.Income.ByAccommodationToday[HotelRef]);
            Assert.AreEqual(1_120 + 2 * 250, world.Received, "the stay plus a 7-day pass each go to the balance");
        }

        [Test]
        public void TheThirdRefusal_RaisesExactlyOneWarning_AndAPriceChangeRearmsIt()
        {
            var tuning = VisitorTuning.CreateDefault();
            var monitor = new RefusalMonitor();
            var at = new float2(10f, 20f);
            Assert.IsNull(monitor.Refused(HotelRef, 10, 300, "Hotel 1", at, 0, 1, tuning));
            Assert.IsNull(monitor.Refused(HotelRef, 11, 300, "Hotel 1", at, 0, 2, tuning));
            var warning = monitor.Refused(HotelRef, 12, 300, "Hotel 1", at, 0, 3, tuning);
            Assert.IsNotNull(warning, "the third refusal in 7 days warns");
            Assert.AreEqual(NotificationSeverity.Warning, warning.Severity);
            Assert.AreEqual(at, warning.WorldFocus, "the warning has the hotel's location for Show me");
            StringAssert.Contains("Hotel 1", warning.Title);
            Assert.IsNull(monitor.Refused(HotelRef, 12, 300, "Hotel 1", at, 0, 4, tuning), "only one warning");
            Assert.IsNull(monitor.Refused(HotelRef, 13, 300, "Hotel 1", at, 0, 5, tuning));
            Assert.IsNotNull(monitor.Refused(HotelRef, 13, 250, "Hotel 1", at, 0, 6, tuning), "a new price re-arms it");
            Assert.IsNull(monitor.Refused(HotelRef, 20, 250, "Hotel 1", at, 0, 7, tuning));
            Assert.IsNull(monitor.Refused(HotelRef, 21, 250, "Hotel 1", at, 0, 8, tuning));
            Assert.IsNotNull(monitor.Refused(HotelRef, 22, 250, "Hotel 1", at, 0, 9, tuning), "3 more refusals 7 days on warn again");
        }

        // --- 4.3 ---------------------------------------------------------------------------------------------------

        [TestCase(10, new[] { 7, 3 }, 370)]
        [TestCase(14, new[] { 7, 7 }, 500)]
        [TestCase(4, new[] { 3, 1 }, 165)]
        [TestCase(1, new[] { 1 }, 45)]
        [TestCase(7, new[] { 7 }, 250)]
        public void Cheapest_AtTheDefaultPrices(int days, int[] passes, int total)
        {
            var (chosen, price) = PassPlanner.Cheapest(days, DefaultPassPrices);
            CollectionAssert.AreEqual(passes, chosen);
            Assert.AreEqual(total, price);
        }

        [Test]
        public void EveryStayFrom1To14Days_IsCoveredExactly_AtTheLowestPrice()
        {
            for (var days = 1; days <= 14; days++)
            {
                var (passes, total) = PassPlanner.Cheapest(days, DefaultPassPrices);
                var sum = 0;
                long cost = 0;
                foreach (var p in passes)
                {
                    sum += p;
                    cost += DefaultPassPrices[System.Array.IndexOf(PassPlanner.PassDays, p)];
                }

                Assert.AreEqual(days, sum, $"{days} days");
                Assert.AreEqual(cost, total);
                Assert.LessOrEqual(total, days * 45L, "never dearer than day passes");
            }
        }

        [Test]
        public void ATie_GoesToTheFewestPasses()
        {
            var flat = new[] { 10, 30, 50, 70 };
            var (passes, total) = PassPlanner.Cheapest(7, flat);
            CollectionAssert.AreEqual(new[] { 7 }, passes);
            Assert.AreEqual(70, total);
            (passes, _) = PassPlanner.Cheapest(6, flat);
            Assert.AreEqual(2, passes.Length, "3 + 3 or 5 + 1, not six days");
        }

        [Test]
        public void ThePriceAtPurchase_IsKept()
        {
            var (system, world) = VisitorSim.HotelWorld();
            var now = VisitorSystem.At(VisitorSim.DayOf(2027, 1, 12), 12.0);
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 10, now);
            var guest = system.Registry.Find(group.Members[0]);
            CollectionAssert.AreEqual(new[] { 7, 3 }, guest.Passes);
            Assert.AreEqual(370, guest.PassesPaidTaler);
            world.PassPrices = new[] { 90, 240, 380, 500 };
            Assert.AreEqual(370, system.Registry.Find(group.Members[0]).PassesPaidTaler, "a later price change does not touch it");
            Assert.AreEqual(370, system.Income.LiftPassToday);
        }

        [Test]
        public void ADayVisitor_BuysAOneDayPass()
        {
            var (system, world) = VisitorSim.HotelWorld();
            var now = VisitorSystem.At(VisitorSim.DayOf(2027, 1, 12), 9.0);
            system.Spawn(world, VisitorKind.DayVisitor, world.ParkingLotList[0], 3, 1, now);
            Assert.AreEqual(3 * 45, world.Received);
            Assert.AreEqual(0, system.Income.AccommodationToday);
        }

        private static float Factor(float reputation) => new FixedVisitorWorld().ReputationFactor(reputation);
    }

    /// <summary>Shared set-ups for the visitor simulation tests.</summary>
    public static class VisitorSim
    {
        public static readonly float2 HotelAt = new float2(1000f, 200f);
        public static readonly float2 LotAt = new float2(1100f, 200f);

        /// <summary>The local day index of a date.</summary>
        public static long DayOf(int year, int month, int day)
        {
            var target = new System.DateTime(year, month, day);
            for (long d = 0; d < 2000; d++)
            {
                if (Mogul.Simulation.Time.GameCalendar.LocalDateTimeAt(VisitorSystem.At(d, 12.0)).Date == target)
                {
                    return d;
                }
            }

            throw new System.ArgumentException("date out of range");
        }

        /// <summary>A hotel (id 1, value Tl 75) and a parking lot (id 1) by the bottom of a one-lift loop.</summary>
        public static (VisitorSystem, FixedVisitorWorld) HotelWorld(int capacity = 40, ResortNetwork network = null)
        {
            var world = new FixedVisitorWorld
            {
                Network = network ?? VisitorTestWorld.Loop(Mogul.Simulation.Economy.ResortValue.PisteColour.Blue,
                    VisitorTestWorld.Hotel(1, HotelAt.x, HotelAt.y), VisitorTestWorld.Lot(1, LotAt.x, LotAt.y)),
            };
            world.AccommodationList.Add(new VisitorHome(VisitorHomeKind.Hotel, 1, HotelAt, capacity, 75.0, "Hotel 1"));
            world.ParkingLotList.Add(new VisitorHome(VisitorHomeKind.ParkingLot, 1, LotAt, 150, 0.0, "Lot 1"));
            var system = new VisitorSystem();
            system.SetOpenToPublic(true); // the player has opened the resort (game-play-open-to-public)
            return (system, world);
        }

        /// <summary>Steps from <paramref name="from"/> to <paramref name="to"/> in steps of <paramref name="step"/> seconds.</summary>
        public static void Run(VisitorSystem system, IVisitorWorld world, long from, long to, long step = 10, System.Action<long> each = null)
        {
            for (var t = from; t < to;)
            {
                var next = System.Math.Min(to, t + step);
                system.Step(world, t, next);
                t = next;
                each?.Invoke(t);
            }
        }

        public static List<Visitor> All(VisitorSystem system) => new List<Visitor>(system.Registry.All);
    }
}
