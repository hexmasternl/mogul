using Mogul.Simulation.Economy;
using Mogul.Simulation.Session;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>Lift pass prices (lift-pass-pricing spec; game-play-economy task 6.4, edit-mode part).</summary>
    public sealed class PassPricesTests
    {
        [Test]
        public void NewGame_HasTheFivePassesAtTheirDefaults()
        {
            var prices = new GameSession(Mogul.Tests.Lifts.SyntheticTowTerrain.Slope(10f), new System.Collections.Generic.HashSet<int>()).PassPrices;
            Assert.AreEqual(5, PassPrices.Types.Count);
            CollectionAssert.AreEqual(new[] { "pass-1d", "pass-3d", "pass-5d", "pass-7d", "pass-season" }, new[]
            {
                PassPrices.Types[0].Id, PassPrices.Types[1].Id, PassPrices.Types[2].Id, PassPrices.Types[3].Id, PassPrices.Types[4].Id,
            });
            Assert.AreEqual(45, prices.Get(PassPrices.OneDayId));
            Assert.AreEqual(120, prices.Get(PassPrices.ThreeDayId));
            Assert.AreEqual(190, prices.Get(PassPrices.FiveDayId));
            Assert.AreEqual(250, prices.Get(PassPrices.SevenDayId));
            Assert.AreEqual(450, prices.Get(PassPrices.SeasonId));
            Assert.AreEqual(PassKind.Season, PassPrices.Types[4].Kind);
        }

        [TestCase(1500, 999)]
        [TestCase(999, 999)]
        [TestCase(0, 0)]
        [TestCase(-5, 0)]
        [TestCase(48, 48)]
        public void Prices_AreClampedTo0To999(int typed, int expected)
        {
            var prices = new PassPrices();
            Assert.AreEqual(expected, prices.Set(PassPrices.OneDayId, typed));
            Assert.AreEqual(expected, prices.Get(PassPrices.OneDayId));
        }

        [Test]
        public void LongerPasses_MayCostLess()
        {
            var prices = new PassPrices();
            prices.Set(PassPrices.SevenDayId, 10);
            Assert.AreEqual(10, prices.Get(PassPrices.SevenDayId));
        }

        [TestCase(190, 5, 38)]
        [TestCase(45, 1, 45)]
        [TestCase(120, 3, 40)]
        [TestCase(250, 7, 36)]
        [TestCase(0, 7, 0)]
        public void PricePerDay_IsRoundedToWholeTaler(int price, int days, int perDay)
        {
            Assert.AreEqual(perDay, PassPrices.PerDay(price, days));
        }

        [Test]
        public void Restore_FillsMissingWithDefaults_AndClamps()
        {
            var prices = new PassPrices();
            prices.Restore(new System.Collections.Generic.Dictionary<string, int> { ["pass-3d"] = 5000, ["pass-unknown"] = 3 });
            Assert.AreEqual(999, prices.Get(PassPrices.ThreeDayId));
            Assert.AreEqual(45, prices.Get(PassPrices.OneDayId));
        }

        [Test]
        public void DayPasses_ExcludeTheSeasonPass_AndTenDaysStillBuySevenPlusThree()
        {
            CollectionAssert.AreEqual(new[] { 1, 3, 5, 7 }, System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(PassPrices.DayPassTypes, t => t.Days)));
            var prices = new PassPrices();
            CollectionAssert.AreEqual(new[] { 45, 120, 190, 250 }, Mogul.Simulation.Visitors.PassPlanner.PricesOf(prices));
            var (passes, total) = Mogul.Simulation.Visitors.PassPlanner.Cheapest(10, Mogul.Simulation.Visitors.PassPlanner.PricesOf(prices));
            CollectionAssert.AreEqual(new[] { 7, 3 }, passes);
            Assert.AreEqual(370, total);
        }

        [Test]
        public void Restore_WithoutTheSeasonPass_GivesItsDefault()
        {
            var prices = new PassPrices();
            prices.Restore(new System.Collections.Generic.Dictionary<string, int> { ["pass-1d"] = 50, ["pass-3d"] = 120, ["pass-5d"] = 190, ["pass-7d"] = 250 });
            Assert.AreEqual(50, prices.Get(PassPrices.OneDayId));
            Assert.AreEqual(450, prices.Get(PassPrices.SeasonId));
        }

        [Test]
        public void NewGame_HasEveryPeriodAt100Percent()
        {
            var prices = new PassPrices();
            Assert.AreEqual(100, prices.GetPercent(PricePeriod.Peak));
            Assert.AreEqual(100, prices.GetPercent(PricePeriod.Standard));
            Assert.AreEqual(100, prices.GetPercent(PricePeriod.Low));
        }

        [TestCase(PassPrices.OneDayId, 45, PricePeriod.Peak, 120, 2026, 12, 28, 54)]
        [TestCase(PassPrices.ThreeDayId, 125, PricePeriod.Low, 85, 2027, 1, 12, 106)]
        [TestCase(PassPrices.SevenDayId, 900, PricePeriod.Peak, 150, 2026, 12, 28, 999)]
        [TestCase(PassPrices.SeasonId, 450, PricePeriod.Low, 80, 2027, 1, 12, 450)]
        public void EffectivePrice_IsBaseTimesThePeriodPercentage(string id, int basePrice, PricePeriod period, int percent, int y, int m, int d, int expected)
        {
            var prices = new PassPrices();
            prices.Set(id, basePrice);
            prices.SetPercent(period, percent);
            Assert.AreEqual(expected, prices.EffectivePrice(id, new System.DateTime(y, m, d)));
        }

        [TestCase(250, 200)]
        [TestCase(117, 115)]
        [TestCase(118, 120)]
        [TestCase(10, 50)]
        [TestCase(85, 85)]
        public void Percent_IsLimitedAndRoundedToSteps(int typed, int expected)
        {
            var prices = new PassPrices();
            Assert.AreEqual(expected, prices.SetPercent(PricePeriod.Peak, typed));
            Assert.AreEqual(expected, prices.GetPercent(PricePeriod.Peak));
        }

        [Test]
        public void EffectivePrice_SwitchesWithTheCalendar()
        {
            var prices = new PassPrices();
            prices.SetPercent(PricePeriod.Peak, 120);
            Assert.AreEqual(45, prices.DayPassPricesOn(new System.DateTime(2026, 12, 19))[0]);
            Assert.AreEqual(54, prices.DayPassPricesOn(new System.DateTime(2026, 12, 20))[0]);
        }

        [Test]
        public void RestorePercents_FillsMissingWith100()
        {
            var prices = new PassPrices();
            prices.RestorePercents(new System.Collections.Generic.Dictionary<string, int> { ["peak"] = 115 });
            Assert.AreEqual(115, prices.GetPercent(PricePeriod.Peak));
            Assert.AreEqual(100, prices.GetPercent(PricePeriod.Low));
            prices.RestorePercents(null);
            Assert.AreEqual(100, prices.GetPercent(PricePeriod.Peak));
        }
    }
}
