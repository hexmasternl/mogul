using System.IO;
using System.Linq;
using Mogul.Simulation.Economy;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>The balance file check (balance-parameters "The balance file is checked"; game-economy-balance-parameters task 2.1).</summary>
    public sealed class BalanceValidatorTests
    {
        internal const string FilePath = "Assets/Mogul/Content/Resources/Economy/balance.json";

        internal static string ShippedJson() => File.ReadAllText(Path.Combine(ProjectPaths.Project, FilePath));

        internal static JObject ShippedDocument() => JObject.Parse(ShippedJson());

        [Test]
        public void ShippedFile_IsClean()
        {
            var problems = BalanceValidator.Check(BalanceFile.Parse(ShippedJson()));
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void ShippedCatalogue_IsClean()
        {
            var problems = BalanceValidator.Check(BalanceCatalogue.Shipped);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void MissingLiftType_IsReported()
        {
            var doc = ShippedDocument();
            ((JObject)doc["lifts"]).Remove("lift.gondola.10");
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("lift.gondola.10") && p.Contains("no balance entry")), string.Join("\n", problems));
        }

        [Test]
        public void UnknownEntry_IsReported()
        {
            var doc = ShippedDocument();
            doc["lifts"]["lift.tow.rope"] = JObject.Parse(@"{ ""stationTaler"": 1000, ""perMetreTaler"": 10, ""runningPerHourTaler"": 1 }");
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("lift.tow.rope") && p.Contains("not a known")), string.Join("\n", problems));
        }

        [Test]
        public void BrokenTierOrder_IsReported()
        {
            var doc = ShippedDocument();
            var doublePerMetre = (long)doc["lifts"]["lift.chair.double"]["perMetreTaler"];
            doc["lifts"]["lift.tow.tbar"]["perMetreTaler"] = doublePerMetre + 100;
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("tier order for the price per metre")), string.Join("\n", problems));
        }

        [Test]
        public void PriceThatIsNotRound_IsReported()
        {
            var doc = ShippedDocument();
            doc["buildings"]["hotel.small.regular"]["buildTaler"] = 4_012_345;
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("hotel.small.regular") && p.Contains("not round")), string.Join("\n", problems));
        }

        [Test]
        public void ZeroPrice_IsReported()
        {
            var doc = ShippedDocument();
            doc["terrain"]["perTreeTaler"] = 0;
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("terrain.perTreeTaler") && p.Contains("above zero")), string.Join("\n", problems));
        }

        [Test]
        public void BadRoundingSteps_AreReported()
        {
            var doc = ShippedDocument();
            doc["rounding"]["steps"] = JArray.Parse(@"[ { ""from"": 1000, ""step"": 100 }, { ""from"": 100000, ""step"": 0 } ]");
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("step must be above zero")), string.Join("\n", problems));
            Assert.IsTrue(problems.Any(p => p.Contains("descending")), string.Join("\n", problems));
            Assert.IsTrue(problems.Any(p => p.Contains("from 0")), string.Join("\n", problems));
        }

        [Test]
        public void DefaultOutsideItsLimits_IsReported()
        {
            var doc = ShippedDocument();
            doc["playerPrices"]["rental"]["default"] = 2000;
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("playerPrices.rental.default")), string.Join("\n", problems));
        }

        // game-economy-accommodation-income 1.3: the nightly value tables and the price reputation weight.
        private static System.Collections.Generic.List<string> NightlyProblems(System.Action<JObject> edit)
        {
            var doc = ShippedDocument();
            edit((JObject)doc["accommodation"]["nightlyValuePerGuest"]);
            return BalanceValidator.Check(BalanceFile.Parse(doc));
        }

        [Test]
        public void MissingNightlyValueTable_IsReported()
        {
            var problems = NightlyProblems(t => t.Remove("chalet.medium"));
            Assert.IsTrue(problems.Any(p => p.Contains("chalet.medium") && p.Contains("no balance entry")), string.Join("\n", problems));
        }

        [Test]
        public void StarOutsideOneToFive_IsReported()
        {
            var problems = NightlyProblems(t => t["hostel"]["6"] = 90);
            Assert.IsTrue(problems.Any(p => p.Contains("hostel") && p.Contains("not a star from 1 to 5")), string.Join("\n", problems));
        }

        [Test]
        public void NonPositiveNightlyValue_IsReported()
        {
            var problems = NightlyProblems(t => t["hotel"]["1"] = 0);
            Assert.IsTrue(problems.Any(p => p.Contains("hotel") && p.Contains("must be above zero")), string.Join("\n", problems));
        }

        [Test]
        public void NightlyValueThatDoesNotRiseWithTheStars_IsReported()
        {
            var problems = NightlyProblems(t => t["apartment"]["3"] = 40);
            Assert.IsTrue(problems.Any(p => p.Contains("apartment") && p.Contains("above the star below it")), string.Join("\n", problems));
        }

        [Test]
        public void UnknownNightlyValueTable_IsReported()
        {
            var problems = NightlyProblems(t => t["chalet.huge"] = JObject.Parse(@"{ ""2"": 100 }"));
            Assert.IsTrue(problems.Any(p => p.Contains("chalet.huge") && p.Contains("not a known")), string.Join("\n", problems));
        }

        [TestCase(-0.1)]
        [TestCase(1.5)]
        public void PriceReputationWeightOutsideZeroToOne_IsReported(double weight)
        {
            var doc = ShippedDocument();
            doc["visitors"]["priceReputationWeight"] = weight;
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("visitors.priceReputationWeight")), string.Join("\n", problems));
        }

        [Test]
        public void NightlyValueOverride_MergesOverTheShippedTable()
        {
            var balance = BalanceFile.Load(ShippedJson(), @"{ ""accommodation"": { ""nightlyValuePerGuest"": { ""hotel"": { ""3"": 85 } } } }");
            Assert.AreEqual(85.0, balance.NightlyValues.PerGuest(NightlyValueTables.Hotel, 3), 1e-9);
            Assert.AreEqual(125.0, balance.NightlyValues.PerGuest(NightlyValueTables.Hotel, 4), 1e-9);
        }
    }
}
