using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>Passes are sold at the period price of the moment of service (game-play-lift-pass-types-periods task 2.1).</summary>
    public sealed class PassPeriodSalesTests
    {
        private static (VisitorSystem, FixedVisitorWorld) PeakWorld()
        {
            var (system, world) = PassSalesTests.World();
            world.PriceBook = new PassPrices();
            world.PriceBook.SetPercent(PricePeriod.Peak, 120);
            return (system, world);
        }

        [Test]
        public void TenDayVisitorsOnAPeakDay_BookTl540()
        {
            var (system, world) = PeakWorld();
            var day = VisitorSim.DayOf(2026, 12, 28);
            long paid = 0;
            system.PassSold += (_, __, taler) => paid += taler;
            var g = system.Spawn(world, VisitorKind.DayVisitor, world.ParkingLotList[0], 10, 1, VisitorSystem.At(day, 9.0));
            VisitorSim.Run(system, world, VisitorSystem.At(day, 9.0), VisitorSystem.At(day, 12.0));
            Assert.AreEqual(10, g.Members.Count(id => system.Registry.Find(id).PassesPaidTaler == 54));
            Assert.AreEqual(540, paid);
        }

        [Test]
        public void ASevenDayGuestServedOn26December_PaysTl300()
        {
            var (system, world) = PeakWorld();
            var day = VisitorSim.DayOf(2026, 12, 26);
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 8, VisitorSystem.At(day - 1, 19.0));
            var v = system.Registry.Find(g.Members[0]);
            VisitorSim.Run(system, world, VisitorSystem.At(day - 1, 19.0), VisitorSystem.At(day, 13.0));
            CollectionAssert.AreEqual(new[] { 7 }, v.Passes);
            Assert.AreEqual(300, v.PassesPaidTaler);
        }

        [Test]
        public void AGuestWhoPaidBeforeThePeak_IsNotChargedAgain()
        {
            var (system, world) = PeakWorld();
            var day = VisitorSim.DayOf(2026, 12, 17);
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 8, VisitorSystem.At(day - 1, 19.0));
            var v = system.Registry.Find(g.Members[0]);
            VisitorSim.Run(system, world, VisitorSystem.At(day - 1, 19.0), VisitorSystem.At(day, 13.0));
            Assert.AreEqual(250, v.PassesPaidTaler, "17 December is in the low period at 100 %");

            var again = false;
            VisitorSim.Run(system, world, VisitorSystem.At(day, 13.0), VisitorSystem.At(day + 4, 13.0), 20, _ => again |= v.SalesPhase != 0);
            Assert.IsFalse(again, "the 7-day pass covers the peak days");
            Assert.AreEqual(250, v.PassesPaidTaler);
        }
    }
}
