using System;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// Quotes are rounded once, on their total, and their parts add up (price-rounding "Round the final price, not its
    /// parts", "Shown parts add up to the rounded price"; build-costs; game-economy-balance-parameters task 4.2).
    /// </summary>
    public sealed class QuoteRoundingTests
    {
        /// <summary>The design's example prices: a T-bar at Tl 100,000 per station and Tl 250 per metre, Tl 150 per tree.</summary>
        private static CostCalculator Example() => new CostCalculator(StartingBalanceTests.ShippedWith(
            @"{ ""lifts"": { ""lift.tow.tbar"": { ""stationTaler"": 100000, ""perMetreTaler"": 250 } }, ""terrain"": { ""perTreeTaler"": 150 } }").Prices);

        [Test]
        public void RoundedPrice()
        {
            var quote = Example().QuoteLine(TowLiftCatalogue.TBarId, 655f, 0);
            Assert.AreEqual(363_750L, quote.RawTotalTaler);
            Assert.AreEqual(364_000L, quote.TotalTaler);
        }

        [Test]
        public void LiftWithManyParts()
        {
            var quote = Example().QuoteLine(TowLiftCatalogue.TBarId, 655f, 3);
            Assert.AreEqual(364_200L, quote.RawTotalTaler);
            Assert.AreEqual(364_000L, quote.TotalTaler);
            Assert.AreEqual(200_000L, quote.PartTaler(QuotePartKind.Stations));
            Assert.AreEqual(164_000L, quote.PartTaler(QuotePartKind.Line));
            Assert.AreEqual(0L, quote.PartTaler(QuotePartKind.Clearing));
            Assert.AreEqual(450L, quote.RawPartTaler(QuotePartKind.Clearing));
        }

        [Test]
        public void LongerLine_CostsMore_BeforeRounding()
        {
            var costs = new CostCalculator(DefaultPrices.List);
            var tbar = DefaultPrices.List.Lift(TowLiftCatalogue.TBarId);
            var a = costs.QuoteLine(TowLiftCatalogue.TBarId, 400f, 0);
            var b = costs.QuoteLine(TowLiftCatalogue.TBarId, 800f, 0);
            Assert.AreEqual(400 * tbar.PerMetreTaler, b.RawTotalTaler - a.RawTotalTaler);
        }

        [Test]
        public void TreesInTheCorridor()
        {
            var quote = new CostCalculator(DefaultPrices.List).QuoteLine(TowLiftCatalogue.TBarId, 500f, 25);
            Assert.AreEqual(25 * DefaultPrices.List.PerTreeTaler, quote.RawPartTaler(QuotePartKind.Clearing));
        }

        [Test]
        public void MidStation()
        {
            var costs = new CostCalculator(DefaultPrices.List);
            var with = costs.QuoteLine(GondolaLiftCatalogue.Gondola8Id, 2000f, 0, 3);
            var without = costs.QuoteLine(GondolaLiftCatalogue.Gondola8Id, 2000f, 0, 2);
            Assert.AreEqual(DefaultPrices.List.Lift(GondolaLiftCatalogue.Gondola8Id).StationTaler, with.RawTotalTaler - without.RawTotalTaler);
        }

        [Test]
        public void ApartmentInTheForest()
        {
            var id = ApartmentCatalogue.IdOf(ApartmentSize.Medium, ApartmentVariant.Regular);
            var quote = new CostCalculator(DefaultPrices.List).QuoteBuilding(id, 6);
            var raw = DefaultPrices.List.Building(id).BuildTaler + 6 * DefaultPrices.List.PerTreeTaler;
            Assert.AreEqual(raw, quote.RawTotalTaler);
            Assert.AreEqual(DefaultPrices.List.Rounding.Round(raw), quote.TotalTaler);
        }

        [Test]
        public void ClearingAForestPatch_IsInTheSlopePriceBeforeRounding()
        {
            var quote = new CostCalculator(DefaultPrices.List).QuoteSlope(300f, 12, 2, 0, 0);
            Assert.AreEqual(12 * DefaultPrices.List.PerTreeTaler + 2 * DefaultPrices.List.PerRockTaler, quote.RawPartTaler(QuotePartKind.Clearing));
        }

        [Test]
        public void PartsAddUp_ForRandomLinesSlopesFlattensAndBuildings()
        {
            var costs = new CostCalculator(DefaultPrices.List);
            var rounding = DefaultPrices.List.Rounding;
            var random = new Random(104);
            var lifts = new[] { TowLiftCatalogue.ButtonId, TowLiftCatalogue.TBarId, GondolaLiftCatalogue.Gondola8Id };
            var buildings = new[] { ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular), "parking-lot", "amenity.toilets" };
            for (var i = 0; i < 500; i++)
            {
                var quotes = new[]
                {
                    costs.QuoteLine(lifts[random.Next(lifts.Length)], 50f + (float)random.NextDouble() * 2500f, random.Next(0, 200), random.Next(2, 4)),
                    costs.QuoteSlope(20f + (float)random.NextDouble() * 1500f, random.Next(0, 400), random.Next(0, 30),
                        random.Next(0, 2) == 0 ? 0 : random.NextDouble() * 20_000, random.NextDouble() * 15_000),
                    costs.QuoteBuilding(buildings[random.Next(buildings.Length)], random.Next(0, 40)),
                };
                foreach (var quote in quotes)
                {
                    long sum = 0;
                    var step = rounding.StepFor(quote.RawTotalTaler);
                    foreach (var part in quote.Parts)
                    {
                        sum += part.Taler;
                        Assert.AreEqual(0, part.Taler % step, $"part {part.Kind} of {quote} is on the total's step");
                    }

                    Assert.AreEqual(quote.TotalTaler, sum, quote.ToString());
                    Assert.AreEqual(rounding.Round(quote.RawTotalTaler), quote.TotalTaler, quote.ToString());
                }
            }
        }
    }
}
