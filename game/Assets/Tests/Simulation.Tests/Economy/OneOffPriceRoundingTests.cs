using System.Linq;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Progression;
using Mogul.Simulation.Session;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// Build cards, accommodation options and land prices are round; running costs are booked unrounded
    /// (price-rounding "Round the final price, not its parts"; game-economy-balance-parameters task 4.3).
    /// </summary>
    public sealed class OneOffPriceRoundingTests
    {
        private static PriceRounding Rounding => BalanceCatalogue.Shipped.Rounding;

        [Test]
        public void BuildCard_ShowsARoundPrice()
        {
            var cards = new BuildCardPrices(DefaultPrices.List);
            foreach (var type in TowLiftCatalogue.All)
            {
                var price = cards.Lift(type.Id, type.MinLength);
                Assert.IsTrue(price.IsMinimum);
                Assert.AreEqual(Rounding.Round(price.Taler), price.Taler, type.Id);
                Assert.IsTrue(BalanceValidator.IsRound(price.Taler, BalanceCatalogue.Shipped.RoundingSteps), type.Id + " " + price.Taler);
            }

            foreach (var id in ChairLiftCatalogue.All.Select(t => t.Id).Concat(DetachableLiftCatalogue.All.Select(t => t.Id)))
            {
                var price = cards.Lift(id, 333.3f);
                Assert.IsTrue(BalanceValidator.IsRound(price.Taler, BalanceCatalogue.Shipped.RoundingSteps), id + " " + price.Taler);
            }

            foreach (var id in DefaultPrices.List.Buildings.Keys)
            {
                var price = cards.Building(id);
                Assert.IsTrue(BalanceValidator.IsRound(price.Taler, BalanceCatalogue.Shipped.RoundingSteps), id + " " + price.Taler);
            }
        }

        [Test]
        public void OptionPurchase_IsRound()
        {
            foreach (var row in AccommodationOptionTable.All)
            {
                var quote = EnableOptionCommand.QuoteOf(row.Option);
                Assert.AreEqual(Rounding.Round(row.PriceTaler), quote.TotalTaler, row.Name);
                Assert.IsTrue(BalanceValidator.IsRound(quote.TotalTaler, BalanceCatalogue.Shipped.RoundingSteps), row.Name);
            }
        }

        [Test]
        public void LandPrice_IsRound()
        {
            foreach (var offer in AreaUnlockSettings.Default.Offers)
            {
                var quote = GameSession.LandQuote(offer);
                Assert.Greater(quote.TotalTaler, 0, offer.AreaId);
                Assert.AreEqual(offer.PriceTaler, quote.TotalTaler, offer.AreaId);
                Assert.IsTrue(BalanceValidator.IsRound(quote.TotalTaler, BalanceCatalogue.Shipped.RoundingSteps), offer.AreaId);
            }
        }

        [Test]
        public void RunningCosts_AreNotRounded()
        {
            // price-rounding "Running costs are not rounded": a Small Regular apartment books its Tl 15 per game hour.
            var perHour = DefaultPrices.List.Building("apartment.small.regular").RunningPerHourTaler;
            Assert.AreEqual(15L, perHour);
            var running = new RunningCosts();
            var ledger = new Ledger(1_000);
            running.Accrue(3_600, perHour, ledger);
            Assert.AreEqual(1_000 - 15, ledger.BalanceTaler);
        }
    }
}
