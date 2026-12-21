using System.Linq;
using Mogul.Simulation.Setup;
using NUnit.Framework;

namespace Mogul.Tests.Setup
{
    /// <summary>The difficulty table and its check (game-play-new-game-setup 2.1, spec game-difficulty "Five difficulty values").</summary>
    public sealed class DifficultyTableTests
    {
        [Test]
        public void TheShippedTable_HasNoProblems()
        {
            CollectionAssert.IsEmpty(DifficultyTable.Check(DifficultyTable.Shipped));
        }

        [TestCase(DifficultySetting.StartingMoney, 1.5, 1.0, 0.6)]
        [TestCase(DifficultySetting.ConstructionPrices, 0.8, 1.0, 1.25)]
        [TestCase(DifficultySetting.VisitorDemand, 1.2, 1.0, 0.85)]
        [TestCase(DifficultySetting.BreakdownRate, 0.5, 1.0, 1.5)]
        public void TheShippedTable_MatchesTheSpecTable(DifficultySetting setting, double easy, double normal, double hard)
        {
            var table = DifficultyTable.Shipped;
            Assert.AreEqual(easy, table.Factor(setting, DifficultyLevel.Easy));
            Assert.AreEqual(normal, table.Factor(setting, DifficultyLevel.Normal));
            Assert.AreEqual(hard, table.Factor(setting, DifficultyLevel.Hard));
        }

        [Test]
        public void TheShippedWeather_MatchesTheSpec()
        {
            var table = DifficultyTable.Shipped;
            var mild = table.Weather(DifficultyLevel.Easy);
            Assert.AreEqual(1.15f, mild.PrecipitationFactor, 1e-6f, "Mild: 15 % more precipitation");
            Assert.AreEqual(-0.5f, mild.TemperatureOffset, 1e-6f, "Mild: 0.5 °C colder");
            Assert.AreEqual(0.85f, mild.WindFactor, 1e-6f, "Mild: 15 % less wind");
            Assert.IsTrue(table.Weather(DifficultyLevel.Normal).IsNormal, "Normal changes nothing");
            var harsh = table.Weather(DifficultyLevel.Hard);
            Assert.AreEqual(0.85f, harsh.PrecipitationFactor, 1e-6f, "Harsh: 15 % less precipitation");
            Assert.AreEqual(1f, harsh.TemperatureOffset, 1e-6f, "Harsh: 1 °C warmer");
            Assert.AreEqual(1.2f, harsh.WindFactor, 1e-6f, "Harsh: 20 % more wind");
        }

        [Test]
        public void ThePresets_SetEveryValue()
        {
            var hard = DifficultyValues.FromPreset(DifficultyPreset.Hard);
            Assert.AreEqual(DifficultyPreset.Hard, hard.Preset);
            Assert.IsTrue(hard.Levels.All(l => l == DifficultyLevel.Hard), "Preset fills every value");
            Assert.AreEqual(0.6, hard.StartingMoney);
            Assert.AreEqual(1.25, hard.ConstructionPrices);
            Assert.AreEqual(0.85, hard.VisitorDemand);
            Assert.AreEqual(1.5, hard.BreakdownRate);

            var normal = DifficultyValues.FromPreset(DifficultyPreset.Normal);
            Assert.IsTrue(normal.IsIdentity, "the table's Normal is the identity");
            Assert.AreEqual(DifficultyValues.Normal.Levels, normal.Levels);
        }

        [Test]
        public void ACustomMix_TakesEachValueFromItsLevel()
        {
            var custom = DifficultyValues.Custom(new[]
            {
                DifficultyLevel.Easy, DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Hard,
            });
            Assert.AreEqual(DifficultyPreset.Custom, custom.Preset);
            Assert.AreEqual(1.5, custom.StartingMoney, "starting money × 1.5");
            Assert.AreEqual(1.5, custom.BreakdownRate, "breakdown rate × 1.5");
            Assert.AreEqual(1.0, custom.ConstructionPrices);
            Assert.AreEqual(1.0, custom.VisitorDemand);
            Assert.IsTrue(custom.Weather.IsNormal);
        }

        [Test]
        public void ABrokenTable_IsReported()
        {
            const string json = @"{
              ""startingMoney"": { ""easy"": 1.5, ""normal"": 1.1, ""hard"": 0.6 },
              ""constructionPrices"": { ""easy"": 0, ""normal"": 1, ""hard"": 1.25 },
              ""visitorDemand"": { ""easy"": 1.2, ""normal"": 1 },
              ""weatherHarshness"": {
                ""easy"": { ""precipitationFactor"": 1.15, ""temperatureOffset"": -0.5, ""windFactor"": 0.85 },
                ""normal"": { ""precipitationFactor"": 1, ""temperatureOffset"": 0.5, ""windFactor"": 1 },
                ""hard"": { ""precipitationFactor"": 0.85, ""windFactor"": 1.2 }
              },
              ""breakdownRate"": { ""easy"": ""half"", ""normal"": 1, ""hard"": 1.5 }
            }";
            var problems = DifficultyTable.Check(DifficultyTable.Parse(json));
            TestContext.WriteLine(string.Join("\n", problems));
            Assert.AreEqual(6, problems.Count);
            Assert.That(problems, Has.Some.Contains("startingMoney.normal must be 1"));
            Assert.That(problems, Has.Some.Contains("constructionPrices.easy must be a factor above 0"));
            Assert.That(problems, Has.Some.Contains("visitorDemand.hard is missing"));
            Assert.That(problems, Has.Some.Contains("weatherHarshness.normal must be the identity"));
            Assert.That(problems, Has.Some.Contains("weatherHarshness.hard is missing"));
            Assert.That(problems, Has.Some.Contains("breakdownRate.easy is missing or not a number"));
        }

        [Test]
        public void TextThatIsNotJson_Throws()
        {
            Assert.Throws<Newtonsoft.Json.JsonReaderException>(() => DifficultyTable.Parse("{ not json"));
        }
    }
}
