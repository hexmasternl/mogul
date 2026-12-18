using System.Linq;
using Mogul.Simulation.Economy;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>The parking section of the balance file (balance-parameters "Parking values in the balance file"; game-play-parking-lot-upgrade 1.1).</summary>
    public sealed class ParkingBalanceTests
    {
        private static JArray Anchors(JObject doc) => (JArray)doc["parking"]["willingness"];

        [Test]
        public void ShippedFile_HasTheParkingValues()
        {
            var parking = BalanceFile.Parse(BalanceValidatorTests.ShippedJson()).Parking;
            Assert.AreEqual(2, parking.DefaultFeeTaler);
            Assert.AreEqual(0, parking.MinFeeTaler);
            Assert.AreEqual(50, parking.MaxFeeTaler);
            Assert.AreEqual(3, parking.WillingnessTaler(1), 1e-9);
            Assert.AreEqual(6, parking.WillingnessTaler(11), 1e-9);
            Assert.AreEqual(10, parking.WillingnessTaler(26), 1e-9);
            Assert.AreEqual(10, parking.WarningThreshold);
            Assert.AreEqual(1, parking.WarningPeriodDays);
            Assert.AreEqual(670, parking.Type("parking-lot").PerSpaceTaler);
            Assert.AreEqual(60_000, parking.Type("parking-lot-large").BaseTaler);
            Assert.AreEqual(650, parking.Type("parking-lot-large").PerSpaceTaler);
        }

        [Test]
        public void ShippedFile_IsClean()
        {
            var problems = BalanceValidator.Check(BalanceFile.Parse(BalanceValidatorTests.ShippedJson()));
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void WillingnessFromTheFile()
        {
            var doc = BalanceValidatorTests.ShippedDocument();
            Anchors(doc)[0]["taler"] = 4;
            var balance = BalanceFile.Parse(doc);
            Assert.AreEqual(4, balance.Parking.WillingnessTaler(1), 1e-9, "at 1 lift a car with tolerance 1.0 pays up to Tl 4");
            Assert.AreEqual(4, balance.Prices.Parking.WillingnessTaler(1), 1e-9, "the game's price list reads the same file");
        }

        [Test]
        public void BrokenAnchors_AreReported()
        {
            var doc = BalanceValidatorTests.ShippedDocument();
            Anchors(doc)[1]["taler"] = 8;
            Anchors(doc)[2]["taler"] = 6;
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("willingness falls with more lifts")), string.Join("\n", problems));
        }

        [Test]
        public void AnchorsOutOfOrder_AreReported()
        {
            var doc = BalanceValidatorTests.ShippedDocument();
            Anchors(doc)[1]["lifts"] = 30;
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("rising order of lifts")), string.Join("\n", problems));
        }

        [Test]
        public void DefaultFeeOutsideItsLimits_IsReported()
        {
            var doc = BalanceValidatorTests.ShippedDocument();
            doc["parking"]["fee"]["default"] = 60;
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("parking.fee.default")), string.Join("\n", problems));
        }

        [Test]
        public void LargeLotCheaper_IsReported()
        {
            var doc = BalanceValidatorTests.ShippedDocument();
            doc["parking"]["types"]["parking-lot-large"]["baseTaler"] = 0;
            doc["parking"]["types"]["parking-lot-large"]["perSpaceTaler"] = 100;
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("parking lot price order")), string.Join("\n", problems));
        }

        [Test]
        public void LargeLotCheaperToRun_IsReported()
        {
            var doc = BalanceValidatorTests.ShippedDocument();
            doc["parking"]["types"]["parking-lot-large"]["runningPerSpacePerHourTaler"] = 0.1;
            var problems = BalanceValidator.Check(BalanceFile.Parse(doc));
            Assert.IsTrue(problems.Any(p => p.Contains("parking lot price order")), string.Join("\n", problems));
        }
    }
}
