using System.IO;
using System.Linq;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Progression;
using Mogul.Simulation.Research;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// The shipped balance file carries the values the code constants had (game-economy-balance-parameters task 1.2).
    /// </summary>
    public sealed class ShippedBalanceFileTests
    {
        private const string FilePath = "Assets/Mogul/Content/Resources/Economy/balance.json";

        private static BalanceParameters Shipped() => BalanceFile.Parse(File.ReadAllText(Path.Combine(ProjectPaths.Project, FilePath)));

        [Test]
        public void ShippedFile_Parses()
        {
            var b = Shipped();
            Assert.AreEqual(1, b.Version);
            Assert.AreEqual(3, b.RoundingSteps.Count);
            CollectionAssert.AreEqual(new[] { 100_000L, 1_000L, 0L }, b.RoundingSteps.Select(s => s.FromTaler).ToArray());
            CollectionAssert.AreEqual(new[] { 1_000L, 100L, 10L }, b.RoundingSteps.Select(s => s.StepTaler).ToArray());
        }

        /// <summary>game-ui-hud-updates 2.1: the snow depth rates sit in the balance file.</summary>
        [Test]
        public void ShippedFile_HasTheSnowDepthRates()
        {
            var b = Shipped();
            Assert.AreEqual(0.15, b.Snow.MeltCmPerDegreeHour, 1e-9);
            Assert.AreEqual(0.0005, b.Snow.SettleFractionPerHour, 1e-9);
            CollectionAssert.IsEmpty(b.Snow.Problems());
            CollectionAssert.IsNotEmpty(new SnowBalance(-0.1, 1.0).Problems(), "negative melt and a whole-depth settling are problems");
        }

        [TestCase("lift.tow.button", 20_000, 60, 25)]
        [TestCase("lift.tow.tbar", 50_000, 125, 40)]
        [TestCase("lift.chair.double", 150_000, 350, 90)]
        [TestCase("lift.chair.triple", 190_000, 425, 110)]
        [TestCase("lift.chair.quad", 225_000, 500, 130)]
        [TestCase("lift.detachable.quad", 900_000, 1_250, 250)]
        [TestCase("lift.detachable.six", 1_100_000, 1_500, 320)]
        [TestCase("lift.detachable.eight", 1_300_000, 1_750, 400)]
        [TestCase("lift.gondola.8", 1_500_000, 2_000, 480)]
        [TestCase("lift.gondola.10", 1_700_000, 2_250, 550)]
        [TestCase("lift.cablecar.80", 2_250_000, 2_000, 600)]
        [TestCase("lift.cablecar.100", 2_600_000, 2_200, 700)]
        [TestCase("lift.cablecar.150", 3_250_000, 2_500, 900)]
        public void ShippedFile_HasTheHalvedLiftValues(string id, long station, long perMetre, long running)
        {
            // Design §6, first rebalance (game-economy-balance-parameters task 5.1), build prices halved (game-economy-lift-build-prices D1).
            Assert.AreEqual(new LiftPrice(station, perMetre, running), Shipped().Lifts[id]);
        }

        [Test]
        public void ShippedFile_HasTheFirstPassTerrainValues()
        {
            var t = Shipped().Terrain;
            Assert.AreEqual(150L, t.PerTreeTaler);
            Assert.AreEqual(600L, t.PerRockTaler);
            Assert.AreEqual(8L, t.PerCubicMetreTaler);
            Assert.AreEqual(2L, t.PerSquareMetreTaler);
            Assert.AreEqual(20L, t.PerSlopeMetreTaler);
        }

        [Test]
        public void ShippedFile_HasThePriceListValues()
        {
            var b = Shipped();
            var code = DefaultPrices.List;
            CollectionAssert.AreEquivalent(code.Lifts.Keys.ToArray(), b.Lifts.Keys.ToArray());
            foreach (var pair in code.Lifts)
            {
                Assert.AreEqual(pair.Value.StationTaler, b.Lifts[pair.Key].StationTaler, pair.Key);
                Assert.AreEqual(pair.Value.PerMetreTaler, b.Lifts[pair.Key].PerMetreTaler, pair.Key);
                Assert.AreEqual(pair.Value.RunningPerHourTaler, b.Lifts[pair.Key].RunningPerHourTaler, pair.Key);
            }

            CollectionAssert.AreEquivalent(code.Buildings.Keys.ToArray(), b.Buildings.Keys.ToArray());
            foreach (var pair in code.Buildings)
            {
                Assert.AreEqual(pair.Value.BuildTaler, b.Buildings[pair.Key].BuildTaler, pair.Key);
                Assert.AreEqual(pair.Value.RunningPerHourTaler, b.Buildings[pair.Key].RunningPerHourTaler, pair.Key);
            }

            Assert.AreEqual(code.PerTreeTaler, b.Terrain.PerTreeTaler);
            Assert.AreEqual(code.PerRockTaler, b.Terrain.PerRockTaler);
            Assert.AreEqual(code.PerCubicMetreTaler, b.Terrain.PerCubicMetreTaler);
            Assert.AreEqual(code.PerSquareMetreTaler, b.Terrain.PerSquareMetreTaler);
            Assert.AreEqual(code.PerSlopeMetreTaler, b.Terrain.PerSlopeMetreTaler);
        }

        [Test]
        public void ShippedFile_HasTheOtherMoneyValues()
        {
            var b = Shipped();
            Assert.AreEqual(2_000_000L, b.Start.BalanceTaler);
            foreach (var option in AccommodationOptionTable.All)
            {
                var key = string.Concat(option.Option.ToString().Select((c, i) => i > 0 && char.IsUpper(c) ? "-" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));
                Assert.AreEqual(option.PriceTaler, b.Option(key).BuildTaler, key);
                Assert.AreEqual(option.RunningPerDayTaler, b.Option(key).RunningPerDayTaler, key);
            }

            Assert.AreEqual(ResearchBudgetPresets.MonthlyTaler(ResearchBudget.None), b.Research.NoneTaler);
            Assert.AreEqual(ResearchBudgetPresets.MonthlyTaler(ResearchBudget.Low), b.Research.LowTaler);
            Assert.AreEqual(ResearchBudgetPresets.MonthlyTaler(ResearchBudget.Medium), b.Research.MediumTaler);
            Assert.AreEqual(ResearchBudgetPresets.MonthlyTaler(ResearchBudget.High), b.Research.HighTaler);
            Assert.AreEqual(ResearchBudgetPresets.TalerPerPoint, b.Research.TalerPerPoint);
            Assert.AreEqual(MaintenanceSystem.WageTalerPerDay, b.Staff.MechanicWagePerDayTaler);
            foreach (var type in PassPrices.Types)
            {
                Assert.AreEqual(type.DefaultPriceTaler, b.PlayerPrices.LiftPassDefault(type.Id), type.Id);
            }

            Assert.AreEqual(PassPrices.MinPrice, b.PlayerPrices.LiftPassMin);
            Assert.AreEqual(PassPrices.MaxPrice, b.PlayerPrices.LiftPassMax);
            Assert.AreEqual(RentalPricing.DefaultPrice, b.PlayerPrices.Rental.DefaultTaler);
            Assert.AreEqual(RentalPricing.MaxPrice, b.PlayerPrices.Rental.MaxTaler);
            Assert.AreEqual(RentalPricing.ExpectedPrice, b.Visitors.RentalExpectedTaler);
            Assert.AreEqual(PriceBook.MinPrice, b.PlayerPrices.NightlyMin);
            Assert.AreEqual(PriceBook.MaxPrice, b.PlayerPrices.NightlyMax);
            Assert.AreEqual(0.85f, b.Visitors.ToleranceMin, 1e-6f);
            Assert.AreEqual(1.25f, b.Visitors.ToleranceMax, 1e-6f);
            Assert.AreEqual(0.6f, b.Visitors.ShopSaleChance, 1e-6f);
            Assert.AreEqual(10, b.Visitors.ShopSaleMinTaler);
            Assert.AreEqual(80, b.Visitors.ShopSaleMaxTaler);
            Assert.AreEqual(0.25f, b.Visitors.ShopMargin, 1e-6f);
            var land = new[] { ("lower-slopes", 750_000L), ("west-flank", 1_500_000L), ("east-flank", 2_500_000L), ("upper-mountain", 4_000_000L), ("summit", 6_000_000L) };
            foreach (var (areaId, taler) in land)
            {
                Assert.IsTrue(b.TryGetLandTaler(areaId, out var price), areaId);
                Assert.AreEqual(taler, price, areaId);
                Assert.AreEqual(taler, AreaUnlockSettings.Default.OfferFor(areaId).PriceTaler, areaId);
            }
        }
    }
}
