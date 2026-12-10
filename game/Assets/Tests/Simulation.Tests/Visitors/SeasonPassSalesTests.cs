using Mogul.Simulation.Economy;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>The season pass sale to local skiers (season-passes spec; game-play-lift-pass-types-periods task 3.1).</summary>
    public sealed class SeasonPassSalesTests
    {
        /// <summary>The reputation at which the test world's reputation factor is 1.0.</summary>
        public const float FactorOneReputation = 175f / 3f;

        /// <summary>
        /// The hotel-and-lot world with the season pass sale on, no paying day visitors or stay guests of its own, and a
        /// reputation factor of 1.
        /// </summary>
        public static (VisitorSystem, FixedVisitorWorld) World()
        {
            var (system, world) = VisitorSim.HotelWorld();
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            world.SellsSeasonPasses = true;
            world.AccommodationList.Clear(); // no stay guests: the first-week guarantee would add some to an empty hotel
            world.Reputation = FactorOneReputation;
            system.SeasonPassTuning = new SeasonPassBalance(40, 8f, 16f, 0.1f, 0.35f);
            return (system, world);
        }

        private static long At(int y, int m, int d, double hour) => VisitorSystem.At(VisitorSim.DayOf(y, m, d), hour);

        [Test]
        public void DefaultPrices_Sell30ForTl13500()
        {
            var (system, world) = World();
            VisitorSim.Run(system, world, At(2026, 11, 1, 5.0), At(2026, 11, 1, 7.0), 60);
            Assert.AreEqual(30, system.SeasonPassState.Sold);
            Assert.AreEqual(VisitorSim.DayOf(2026, 11, 1), system.SeasonPassState.SaleDay);
            Assert.AreEqual(13_500, world.Received);
            Assert.AreEqual(13_500, system.Income.LiftPassToday);
            Assert.AreEqual(30, system.PassCounts.Season(PassPrices.SeasonId));
            Assert.AreEqual(30, system.PassCounts.Today(PassPrices.SeasonId));
        }

        [Test]
        public void Acceptance_IsLinearBetween8And16Times()
        {
            var b = new SeasonPassBalance(40, 8f, 16f, 0.1f, 0.35f);
            Assert.AreEqual(0.75f, b.Acceptance(450, 45), 1e-6f);
            Assert.AreEqual(1f, b.Acceptance(360, 45));
            Assert.AreEqual(0f, b.Acceptance(750, 45));
            Assert.AreEqual(1f, b.Acceptance(0, 45));
            Assert.AreEqual(0f, b.Acceptance(450, 0));
            Assert.AreEqual(30, b.Buyers(1f, 450, 45));
        }

        [Test]
        public void TooExpensive_SellsNone()
        {
            var (system, world) = World();
            world.SeasonPassTaler = 750;
            VisitorSim.Run(system, world, At(2026, 11, 1, 5.0), At(2026, 11, 1, 7.0), 60);
            Assert.IsTrue(system.SeasonPassState.SoldIn(2026));
            Assert.AreEqual(0, system.SeasonPassState.Sold);
            Assert.AreEqual(0, world.Received);
        }

        [Test]
        public void WithoutParking_TheSaleWaitsForTheLot()
        {
            var (system, world) = World();
            var lot = world.ParkingLotList[0];
            world.ParkingLotList.Clear();
            VisitorSim.Run(system, world, At(2026, 11, 1, 5.0), At(2026, 12, 10, 5.0), 600);
            Assert.IsFalse(system.SeasonPassState.SoldIn(2026), "no sale while day visitors cannot come");
            world.ParkingLotList.Add(lot);
            VisitorSim.Run(system, world, At(2026, 12, 10, 5.0), At(2026, 12, 10, 7.0), 60);
            Assert.AreEqual(VisitorSim.DayOf(2026, 12, 10), system.SeasonPassState.SaleDay);
            Assert.AreEqual(30, system.SeasonPassState.Sold);
        }

        [Test]
        public void FirstReadyIn2January_SellsNone()
        {
            var (system, world) = World();
            VisitorSim.Run(system, world, At(2027, 1, 2, 5.0), At(2027, 1, 4, 7.0), 600);
            Assert.IsFalse(system.SeasonPassState.SoldIn(2026));
            Assert.AreEqual(0, world.Received);
        }

        [Test]
        public void OneSalePerSeason_AndANewSeasonSellsAgain()
        {
            var (system, world) = World();
            VisitorSim.Run(system, world, At(2026, 11, 1, 5.0), At(2026, 11, 4, 7.0), 600);
            Assert.AreEqual(13_500, world.Received, "no second sale in the same season");

            VisitorSim.Run(system, world, At(2027, 11, 1, 5.0), At(2027, 11, 1, 7.0), 60);
            Assert.IsTrue(system.SeasonPassState.SoldIn(2027));
            Assert.AreEqual(27_000, world.Received);
            Assert.AreEqual(30, system.PassCounts.Season(PassPrices.SeasonId), "the new season's count starts again");
        }
    }
}
