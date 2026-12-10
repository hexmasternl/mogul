using System;
using Mogul.Simulation.Economy;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>Partial overrides (balance-parameters "Partial overrides"; game-economy-balance-parameters task 2.3).</summary>
    public sealed class BalanceMergeTests
    {
        [Test]
        public void OneValueOverridden()
        {
            var baseJson = BalanceValidatorTests.ShippedJson();
            var merged = BalanceFile.Load(baseJson, @"{ ""start"": { ""balanceTaler"": 1000000 } }");
            var original = BalanceFile.Parse(baseJson);
            Assert.AreEqual(1_000_000L, merged.Start.BalanceTaler);
            Assert.AreEqual(original.Lifts.Count, merged.Lifts.Count);
            foreach (var pair in original.Lifts)
            {
                Assert.AreEqual(pair.Value.StationTaler, merged.Lifts[pair.Key].StationTaler, pair.Key);
                Assert.AreEqual(pair.Value.PerMetreTaler, merged.Lifts[pair.Key].PerMetreTaler, pair.Key);
            }

            Assert.AreEqual(original.Terrain.PerTreeTaler, merged.Terrain.PerTreeTaler);
            Assert.AreEqual(original.Staff.MechanicWagePerDayTaler, merged.Staff.MechanicWagePerDayTaler);
            Assert.IsTrue(JToken.DeepEquals(BalanceValidatorTests.ShippedDocument()["lifts"],
                BalanceFile.Merge(BalanceValidatorTests.ShippedDocument(), JObject.Parse(@"{ ""start"": { ""balanceTaler"": 1000000 } }"))["lifts"]));
        }

        [Test]
        public void OneLiftOverridden()
        {
            var baseJson = BalanceValidatorTests.ShippedJson();
            var original = BalanceFile.Parse(baseJson).Lifts["lift.tow.tbar"];
            var merged = BalanceFile.Load(baseJson, @"{ ""lifts"": { ""lift.tow.tbar"": { ""stationTaler"": 120000 } } }").Lifts["lift.tow.tbar"];
            Assert.AreEqual(120_000L, merged.StationTaler);
            Assert.AreEqual(original.PerMetreTaler, merged.PerMetreTaler);
            Assert.AreEqual(original.RunningPerHourTaler, merged.RunningPerHourTaler);
        }

        [Test]
        public void OverridesApplyInOrder()
        {
            var merged = BalanceFile.Load(BalanceValidatorTests.ShippedJson(),
                @"{ ""start"": { ""balanceTaler"": 1000000 } }", @"{ ""start"": { ""balanceTaler"": 3000000 } }");
            Assert.AreEqual(3_000_000L, merged.Start.BalanceTaler);
        }

        [Test]
        public void TypoInAnOverride_IsReported()
        {
            var e = Assert.Throws<FormatException>(() =>
                BalanceFile.Load(BalanceValidatorTests.ShippedJson(), @"{ ""lfits"": { ""lift.tow.tbar"": { ""stationTaler"": 120000 } } }"));
            StringAssert.Contains("lfits", e.Message);
        }

        [Test]
        public void MergedResult_IsChecked()
        {
            var e = Assert.Throws<FormatException>(() =>
                BalanceFile.Load(BalanceValidatorTests.ShippedJson(), @"{ ""start"": { ""balanceTaler"": 0 } }"));
            StringAssert.Contains("start.balanceTaler", e.Message);
        }

        [Test]
        public void Merge_LeavesTheBaseUnchanged()
        {
            var doc = BalanceValidatorTests.ShippedDocument();
            var before = (long)doc["start"]["balanceTaler"];
            BalanceFile.Merge(doc, JObject.Parse(@"{ ""start"": { ""balanceTaler"": 1000000 } }"));
            Assert.AreEqual(before, (long)doc["start"]["balanceTaler"]);
        }
    }
}
