using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Economy;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>Lodging in the price list (lodging-catalogue spec; game-play-chalets-guesthouses-hostels task 1.2).</summary>
    public sealed class LodgingPriceTests
    {
        [Test]
        public void EveryLodgingDesign_HasAPrice()
        {
            foreach (var d in LodgingCatalogue.All)
            {
                Assert.IsTrue(DefaultPrices.List.TryGetBuilding(d.Id, out var p), d.Id);
                Assert.Greater(p.BuildTaler, 0, d.Id);
                Assert.Greater(p.RunningPerHourTaler, 0, d.Id);
            }
        }

        [TestCase("chalet.small", 700_000, 30)]
        [TestCase("chalet.medium", 1_000_000, 45)]
        [TestCase("chalet.large", 1_600_000, 70)]
        [TestCase("guesthouse.small", 500_000, 20)]
        [TestCase("guesthouse.medium", 800_000, 35)]
        [TestCase("guesthouse.large", 1_200_000, 50)]
        [TestCase("hostel.small", 600_000, 25)]
        [TestCase("hostel.medium", 1_100_000, 45)]
        [TestCase("hostel.large", 1_800_000, 70)]
        public void Prices_AsTheSpecTable(string id, long build, long running)
        {
            var p = DefaultPrices.List.Building(id);
            Assert.AreEqual(build, p.BuildTaler);
            Assert.AreEqual(running, p.RunningPerHourTaler);
        }

        [TestCase(LodgingType.Chalet)]
        [TestCase(LodgingType.Guesthouse)]
        [TestCase(LodgingType.Hostel)]
        public void BiggerCostsMore(LodgingType type)
        {
            var small = DefaultPrices.List.Building(LodgingCatalogue.IdOf(type, LodgingSize.Small));
            var medium = DefaultPrices.List.Building(LodgingCatalogue.IdOf(type, LodgingSize.Medium));
            var large = DefaultPrices.List.Building(LodgingCatalogue.IdOf(type, LodgingSize.Large));
            Assert.Greater(large.BuildTaler, medium.BuildTaler);
            Assert.Greater(medium.BuildTaler, small.BuildTaler);
            Assert.Greater(large.RunningPerHourTaler, medium.RunningPerHourTaler);
            Assert.Greater(medium.RunningPerHourTaler, small.RunningPerHourTaler);
        }

        [Test]
        public void SmallChalet_BooksTl30PerGameHour()
        {
            var running = new RunningCosts();
            var ledger = new Ledger(1_000);
            running.Accrue(3_600, DefaultPrices.List.Building("chalet.small").RunningPerHourTaler, ledger);
            Assert.AreEqual(1_000 - 30, ledger.BalanceTaler);
        }
    }
}
