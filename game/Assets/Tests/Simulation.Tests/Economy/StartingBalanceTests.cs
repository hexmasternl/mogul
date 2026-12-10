using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Tests.Lifts;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// A new game starts with the balance file's starting balance and prices from the file (game-play-larger-start task
    /// 3.2; game-economy-balance-parameters task 3.1).
    /// </summary>
    public sealed class StartingBalanceTests
    {
        /// <summary>The shipped balance with <paramref name="overrideJson"/> merged over it (not checked).</summary>
        internal static BalanceParameters ShippedWith(string overrideJson) =>
            BalanceFile.Parse(BalanceFile.Merge(BalanceValidatorTests.ShippedDocument(), JObject.Parse(overrideJson)));

        private static GameSession Session(BalanceParameters balance = null)
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            return new GameSession(terrain, terrain.RemovedTrees, balance: balance);
        }

        [Test]
        public void ANewGameSession_StartsWithTwoMillionTaler()
        {
            var session = Session();
            Assert.AreEqual(2_000_000L, BalanceCatalogue.Shipped.Start.BalanceTaler);
            Assert.AreEqual(2_000_000L, session.BalanceTaler);
            Assert.AreSame(BalanceCatalogue.Shipped, session.Balance);
        }

        [Test]
        public void StartingBalance_ComesFromTheFile()
        {
            var session = Session(ShippedWith(@"{ ""start"": { ""balanceTaler"": 1000000 } }"));
            Assert.AreEqual(1_000_000L, session.BalanceTaler);
        }

        [Test]
        public void APriceEdit_NeedsNoCodeChange()
        {
            var balance = ShippedWith(@"{ ""lifts"": { ""lift.tow.tbar"": { ""stationTaler"": 120000 } } }");
            var session = Session(balance);
            Assert.AreEqual(120_000L, session.Prices.Lift(TowLiftCatalogue.TBarId).StationTaler);
            var quote = session.Costs.QuoteLine(TowLiftCatalogue.TBarId, 400f, 0);
            Assert.AreEqual(2 * 120_000L, quote.PartTaler(QuotePartKind.Stations));
        }

        [Test]
        public void PriceList_FollowsTheBalanceFile()
        {
            var balance = ShippedWith(@"{ ""lifts"": { ""lift.tow.button"": { ""perMetreTaler"": 180 } } }");
            Assert.AreEqual(180L, balance.Prices.Lift(TowLiftCatalogue.ButtonId).PerMetreTaler);
            Assert.AreEqual(BalanceCatalogue.Shipped.Lifts[TowLiftCatalogue.ButtonId].PerMetreTaler, DefaultPrices.List.Lift(TowLiftCatalogue.ButtonId).PerMetreTaler);
        }
    }
}
