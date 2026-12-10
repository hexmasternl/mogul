using Mogul.Simulation.Economy;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>The price rounding rule (price-rounding "Round prices by size"; game-economy-balance-parameters task 4.1).</summary>
    public sealed class PriceRoundingTests
    {
        private static PriceRounding Shipped => BalanceCatalogue.Shipped.Rounding;

        [Test]
        public void LargePrice() => Assert.AreEqual(682_000L, Shipped.Round(681_651));

        [Test]
        public void MiddlePrice() => Assert.AreEqual(52_400L, Shipped.Round(52_449));

        [Test]
        public void SmallPrice() => Assert.AreEqual(460L, Shipped.Round(455));

        [Test]
        public void TinyPrice_IsNotFree() => Assert.AreEqual(10L, Shipped.Round(4));

        [Test]
        public void Zero_StaysZero() => Assert.AreEqual(0L, Shipped.Round(0));

        [TestCase(99_999L, 100_000L)]
        [TestCase(100_000L, 100_000L)]
        [TestCase(100_499L, 100_000L)]
        [TestCase(100_500L, 101_000L)]
        [TestCase(999L, 1_000L)]
        [TestCase(1_050L, 1_100L)]
        [TestCase(15L, 20L)]
        public void StepIsChosenByTheUnroundedAmount(long raw, long expected) => Assert.AreEqual(expected, Shipped.Round(raw));

        [Test]
        public void StepsFromTheFile()
        {
            var balance = StartingBalanceTests.ShippedWith(@"{ ""rounding"": { ""steps"": [ { ""from"": 100000, ""step"": 5000 }, { ""from"": 1000, ""step"": 100 }, { ""from"": 0, ""step"": 10 } ] } }");
            Assert.AreEqual(680_000L, balance.Rounding.Round(681_651));
        }

        [Test]
        public void RoundQuote_RoundsTheTotalOnce_AndThePartsAddUp()
        {
            var quote = Shipped.RoundQuote(new[]
            {
                new QuotePart(QuotePartKind.Stations, 200_000),
                new QuotePart(QuotePartKind.Line, 163_750),
                new QuotePart(QuotePartKind.Clearing, 450),
            }, 3, 0);
            Assert.AreEqual(364_200L, quote.RawTotalTaler);
            Assert.AreEqual(364_000L, quote.TotalTaler);
            Assert.AreEqual(200_000L, quote.PartTaler(QuotePartKind.Stations));
            Assert.AreEqual(164_000L, quote.PartTaler(QuotePartKind.Line));
            Assert.AreEqual(0L, quote.PartTaler(QuotePartKind.Clearing));
            Assert.AreEqual(450L, quote.RawPartTaler(QuotePartKind.Clearing));
            Assert.IsTrue(quote.Parts[2].IsIncluded);
            Assert.AreEqual(3, quote.Trees);
        }

        [Test]
        public void RoundQuote_PutsTheDifferenceOnTheLargestPart()
        {
            // Raw 1,280 rounds to 1,300; the parts round to 1,100 and 100, so the 100 left over goes to the building.
            var quote = Shipped.RoundQuote(new[]
            {
                new QuotePart(QuotePartKind.Building, 1_140),
                new QuotePart(QuotePartKind.Clearing, 140),
            }, 1, 0);
            Assert.AreEqual(1_300L, quote.TotalTaler);
            Assert.AreEqual(quote.TotalTaler, quote.PartTaler(QuotePartKind.Building) + quote.PartTaler(QuotePartKind.Clearing));
            Assert.AreEqual(1_200L, quote.PartTaler(QuotePartKind.Building));
            Assert.AreEqual(100L, quote.PartTaler(QuotePartKind.Clearing));
        }
    }
}
