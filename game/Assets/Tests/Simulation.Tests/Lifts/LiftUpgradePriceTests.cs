using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>lift-upgrades "Upgrade price" and lift-replacement "Replacement price" (game-play-lift-upgrades design §5).</summary>
    public sealed class LiftUpgradePriceTests
    {
        [Test]
        public void StrongerDrive_PriceFollowsTheLine()
        {
            var session = MaintenanceTestWorld.Session();
            var shorter = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 400f);
            var longer = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(800f, 400f), 800f);

            var shortLine = session.LinePriceOf(shorter.Id);
            var longLine = session.LinePriceOf(longer.Id);
            var shortPrice = session.UpgradePrice(shorter.Id, LiftUpgradeCatalogue.StrongerDriveId);
            var longPrice = session.UpgradePrice(longer.Id, LiftUpgradeCatalogue.StrongerDriveId);

            Assert.AreEqual(System.Math.Round(0.2 * shortLine), shortPrice);
            Assert.AreEqual(System.Math.Round(0.2 * longLine), longPrice);
            Assert.Greater(longPrice, shortPrice, "the longer lift's upgrade costs more");
        }

        [Test]
        public void LinePrice_IsTheBuildPriceWithoutTrees()
        {
            var session = MaintenanceTestWorld.Session();
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            var quote = session.Costs.QuoteTowLine(lift.Plan);

            Assert.AreEqual(quote.RawPartTaler(QuotePartKind.Stations) + quote.RawPartTaler(QuotePartKind.Line), session.LinePriceOf(lift.Id));
        }

        [Test]
        public void LinePrice_CountsTheStations()
        {
            var session = MaintenanceTestWorld.Session();
            var prices = session.Costs.Prices;
            var p = prices.Lift(GondolaLiftCatalogue.Gondola8Id);

            Assert.AreEqual(3 * p.StationTaler + 1000 * p.PerMetreTaler, prices.LinePrice(GondolaLiftCatalogue.Gondola8Id, 3, 999.6f));
        }

        [Test]
        public void SalvageCredit_TBarReplacedByGondola()
        {
            Assert.AreEqual(3_880_000L, PriceList.ReplacementPrice(4_000_000L, 600_000L));
        }

        [Test]
        public void ReplacementPrice_NeverBelowZero()
        {
            Assert.AreEqual(0L, PriceList.ReplacementPrice(100_000L, 1_000_000L));
        }

        [Test]
        public void UnknownLift_HasNoLinePrice()
        {
            Assert.AreEqual(0L, MaintenanceTestWorld.Session().LinePriceOf(999));
        }
    }
}
