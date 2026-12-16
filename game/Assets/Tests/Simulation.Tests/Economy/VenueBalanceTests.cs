using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services.FoodAndDrink;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>Venue prices and spend per visit in the balance file (game-play-food-drink-catalogue-expansion task 1.2).</summary>
    public sealed class VenueBalanceTests
    {
        [Test]
        public void EveryVenueDesign_HasBuildRunningAndSpendAboveZero()
        {
            var balance = BalanceCatalogue.Shipped;
            foreach (var d in VenueCatalogue.All)
            {
                Assert.IsTrue(balance.Buildings.TryGetValue(d.Id, out var price), d.Id + " building entry");
                Assert.Greater(price.BuildTaler, 0, d.Id);
                Assert.Greater(price.RunningPerHourTaler, 0, d.Id);
                Assert.Greater(DefaultPrices.List.VenueSpendPerVisit(d.Id), 0, d.Id + " spend");
                Assert.AreEqual(price.BuildTaler, DefaultPrices.List.Building(d.Id).BuildTaler, d.Id + " price list");
            }
        }

        [Test]
        public void MissingVenueSpend_FailsTheCheck_AndNamesTheDesign()
        {
            var doc = BalanceValidatorTests.ShippedDocument();
            ((Newtonsoft.Json.Linq.JObject)doc["venues"]).Remove("venue.restaurant.creperie");
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("venue.restaurant.creperie") && p.Contains("no balance entry")), string.Join("\n", problems));
        }

        [Test]
        public void MissingVenueBuildingEntry_FailsTheCheck_AndNamesTheDesign()
        {
            var doc = BalanceValidatorTests.ShippedDocument();
            ((Newtonsoft.Json.Linq.JObject)doc["buildings"]).Remove("venue.bar.karaoke");
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("venue.bar.karaoke") && p.Contains("no balance entry")), string.Join("\n", problems));
        }

        [Test]
        public void VenueRunningCost_IsAtMostTwoPerHundredThousandOfBuildCost()
        {
            var balance = BalanceCatalogue.Shipped;
            foreach (var d in VenueCatalogue.All)
            {
                var price = balance.Buildings[d.Id];
                Assert.LessOrEqual(price.RunningPerHourTaler * 100_000L, 2L * price.BuildTaler, d.Id);
            }
        }

        [Test]
        public void TooHighVenueRunningCost_IsReported()
        {
            var doc = BalanceValidatorTests.ShippedDocument();
            doc["buildings"]["venue.bar.village-pub"]["runningPerHourTaler"] = 50;
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("venue.bar.village-pub") && p.Contains("per Tl 100,000")), string.Join("\n", problems));
        }

        [Test]
        public void OverridingTheVillagePubSpend_ChangesTheSpendThatIsRead()
        {
            var doc = BalanceValidatorTests.ShippedDocument();
            doc["venues"]["venue.bar.village-pub"]["spendPerVisitTaler"] = 33;
            var tuned = BalanceFile.Parse(doc);
            Assert.AreEqual(33, tuned.Prices.VenueSpendPerVisit(VenueCatalogue.VillagePubId));
            Assert.AreEqual(12, DefaultPrices.List.VenueSpendPerVisit(VenueCatalogue.VillagePubId));
        }
    }
}
