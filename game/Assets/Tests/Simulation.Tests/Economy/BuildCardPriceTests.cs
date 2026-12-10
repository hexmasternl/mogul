using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Services.Retail;
using Mogul.UI.Build;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>Build card prices from the build price list (game-ui-build-cards task 1.1, spec build-cards "Price on the card").</summary>
    public sealed class BuildCardPriceTests
    {
        private static readonly BuildCardPrices Prices = new BuildCardPrices(DefaultPrices.List);

        [Test]
        public void SkiRental_IsItsPriceListEntry()
        {
            // build-cards "Building price".
            var price = Prices.Building(RetailCatalogue.SkiRentalId);
            Assert.AreEqual(DefaultPrices.List.Building(RetailCatalogue.SkiRentalId).BuildTaler, price.Taler);
            Assert.IsFalse(price.IsMinimum);
            Assert.AreEqual(Mogul.UI.Hud.HudFormat.Taler(price.Taler), BuildCardText.Price(price), "no \"from\" for a building");
        }

        [Test]
        public void TBarMinimum_IsTwoStationsPlusTheMinimumLength()
        {
            // build-cards "Lift minimum price".
            var type = TowLiftCatalogue.TBar;
            var entry = DefaultPrices.List.Lift(type.Id);
            var price = Prices.Lift(type.Id, type.MinLength);
            Assert.AreEqual(DefaultPrices.List.Rounding.Round(2 * entry.StationTaler + (long)System.Math.Round(type.MinLength) * entry.PerMetreTaler), price.Taler);
            Assert.IsTrue(price.IsMinimum);
            StringAssert.StartsWith("from Tl ", BuildCardText.Price(price));
            Assert.AreEqual("from " + Mogul.UI.Hud.HudFormat.Taler(price.Taler), BuildCardText.Price(price));
        }

        [Test]
        public void ChangingAPriceListEntry_ChangesTheCardPrice()
        {
            // build-cards "Same price list as placement".
            var lifts = DefaultPrices.List.Lifts.ToDictionary(p => p.Key, p => p.Value);
            var buildings = DefaultPrices.List.Buildings.ToDictionary(p => p.Key, p => p.Value);
            buildings[RetailCatalogue.SkiRentalId] = new BuildingPrice(123_456, 10);
            lifts[TowLiftCatalogue.TBarId] = new LiftPrice(100_000, 100, 10);
            var list = new PriceList(lifts, buildings, DefaultPrices.List.PerTreeTaler, DefaultPrices.List.PerRockTaler,
                DefaultPrices.List.PerCubicMetreTaler, DefaultPrices.List.PerSquareMetreTaler);
            var prices = new BuildCardPrices(list);
            Assert.AreEqual(123_000, prices.Building(RetailCatalogue.SkiRentalId).Taler, "Tl 123,456 rounded to the Tl 1,000 step");
            Assert.AreEqual(new CostCalculator(list).QuoteBuilding(RetailCatalogue.SkiRentalId, 0).TotalTaler,
                prices.Building(RetailCatalogue.SkiRentalId).Taler, "the card and placement agree");
            Assert.AreEqual(list.Rounding.Round(2 * 100_000 + (long)System.Math.Round(TowLiftCatalogue.TBar.MinLength) * 100),
                prices.Lift(TowLiftCatalogue.TBarId, TowLiftCatalogue.TBar.MinLength).Taler);
        }

        [Test]
        public void Affordability_FollowsTheBalance_AndANegativeBalancePaysNothing()
        {
            var price = Prices.Lift(CableCarCatalogue.CableCar150Id, CableCarCatalogue.MinLength);
            Assert.IsFalse(price.AffordableWith(100_000));
            Assert.IsTrue(price.AffordableWith(price.Taler));
            Assert.IsFalse(new CardPrice(0, false).AffordableWith(-1));
        }

        [Test]
        public void UnknownBuilding_HasNoCardPrice()
        {
            Assert.IsNull(Prices.TryBuilding("nope"));
        }
    }
}
