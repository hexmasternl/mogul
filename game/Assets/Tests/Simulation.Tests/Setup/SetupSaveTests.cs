using System;
using System.IO;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Setup;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Weather;
using Mogul.Tests.Saving;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Setup
{
    /// <summary>
    /// The setup section of the save (game-play-new-game-setup 1.2, design §6): spec save-game "Setup round trip",
    /// new-game-setup "Round trip" and "Older save", and the mode in the save header.
    /// </summary>
    public sealed class SetupSaveTests
    {
        private static DifficultyValues HardValues() => new DifficultyValues(DifficultyPreset.Hard,
            new[] { DifficultyLevel.Hard, DifficultyLevel.Hard, DifficultyLevel.Hard, DifficultyLevel.Hard, DifficultyLevel.Hard },
            0.6, 1.25, 0.85, new WeatherHarshness(0.85f, 1f, 1.2f), 1.5);

        private static DifficultyValues CustomValues() => new DifficultyValues(DifficultyPreset.Custom,
            new[] { DifficultyLevel.Easy, DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Hard },
            1.5, 1.0, 1.0, WeatherHarshness.Normal, 1.5);

        private static GameSetup ScenarioSetup()
        {
            var scenario = new ScenarioState("rescue-a-failing-resort")
            {
                Name = "Rescue a failing resort",
                Deadline = new DateTime(2028, 4, 30),
                Outcome = ScenarioOutcome.Running,
            };
            scenario.LastGoalValues.Add(-250_000);
            scenario.LastGoalValues.Add(42.5);
            return new GameSetup(GameMode.Scenario, HardValues(), scenario);
        }

        private static GameSession NewGame(GameSetup setup) => GameSession.FromMap(SaveTestWorld.BaseField(), SaveTestWorld.Cover(), setup: setup);

        private static GameSession RoundTrip(GameSession session, out string first, out string second)
        {
            first = SaveFormat.ToJson(session.Capture());
            var file = SaveFormat.Encode(SaveTestWorld.Header(session), session.Capture());
            var (_, snapshot) = SaveFormat.Decode(file);
            var loaded = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            second = SaveFormat.ToJson(loaded.Capture());
            return loaded;
        }

        [Test]
        public void SetupRoundTrip_HardCareer_Sandbox_AndScenario()
        {
            foreach (var setup in new[]
                     {
                         new GameSetup(GameMode.Career, HardValues()), new GameSetup(GameMode.Sandbox, DifficultyValues.Normal), ScenarioSetup(),
                     })
            {
                var loaded = RoundTrip(NewGame(setup), out var first, out var second);
                var a = JObject.Parse(first)["Setup"];
                var b = JObject.Parse(second)["Setup"];
                Assert.IsTrue(JToken.DeepEquals(a, b), $"{setup}: the second save holds the same setup\n{a}\n{b}");
                Assert.AreEqual(setup.Mode, loaded.Mode);
                Assert.AreEqual(setup.Difficulty.Preset, loaded.Difficulty.Preset);
                CollectionAssert.AreEqual(setup.Difficulty.Levels, loaded.Difficulty.Levels);
                Assert.AreEqual(setup.Difficulty.StartingMoney, loaded.Difficulty.StartingMoney);
                Assert.AreEqual(setup.Difficulty.ConstructionPrices, loaded.Difficulty.ConstructionPrices);
                Assert.AreEqual(setup.Difficulty.VisitorDemand, loaded.Difficulty.VisitorDemand);
                Assert.AreEqual(setup.Difficulty.Weather, loaded.Difficulty.Weather);
                Assert.AreEqual(setup.Difficulty.BreakdownRate, loaded.Difficulty.BreakdownRate);
            }
        }

        [Test]
        public void TheScenarioStateIsRestored()
        {
            var loaded = RoundTrip(NewGame(ScenarioSetup()), out _, out _);
            var s = loaded.Setup.Scenario;
            Assert.IsNotNull(s);
            Assert.AreEqual("rescue-a-failing-resort", s.ScenarioId);
            Assert.AreEqual("Rescue a failing resort", s.Name);
            Assert.AreEqual(new DateTime(2028, 4, 30), s.Deadline);
            CollectionAssert.AreEqual(new[] { -250_000.0, 42.5 }, s.LastGoalValues);
            Assert.AreEqual(ScenarioOutcome.Running, s.Outcome);
        }

        [Test]
        public void ACustomCareerGame_ContinuesWithTheSameDifficulty()
        {
            var loaded = RoundTrip(NewGame(new GameSetup(GameMode.Career, CustomValues())), out _, out _);
            Assert.AreEqual(GameMode.Career, loaded.Mode);
            Assert.AreEqual(DifficultyPreset.Custom, loaded.Difficulty.Preset);
            Assert.AreEqual(DifficultyLevel.Easy, loaded.Difficulty.LevelOf(DifficultySetting.StartingMoney));
            Assert.AreEqual(DifficultyLevel.Hard, loaded.Difficulty.LevelOf(DifficultySetting.BreakdownRate));
            Assert.AreEqual(1.5, loaded.Difficulty.BreakdownRate);
        }

        [Test]
        public void OlderSave_LoadsAsCareerNormal()
        {
            var body = JObject.Parse(SaveFormat.ToJson(NewGame(new GameSetup(GameMode.Sandbox, HardValues())).Capture()));
            body.Remove("Setup");
            var migrated = Migrations.Run(body, 48); // a format 48 body: the setup came in 49
            Assert.AreEqual("Career", (string)migrated["Setup"]["Mode"]);
            Assert.AreEqual("Normal", (string)migrated["Setup"]["Preset"]);

            var loaded = GameSession.Restore(SaveFormat.FromJson(migrated.ToString()), SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(GameMode.Career, loaded.Mode);
            Assert.AreEqual(DifficultyPreset.Normal, loaded.Difficulty.Preset);
            Assert.IsTrue(loaded.Difficulty.IsIdentity);
            foreach (var setting in DifficultyValues.Settings)
            {
                Assert.AreEqual(DifficultyLevel.Normal, loaded.Difficulty.LevelOf(setting));
            }
        }

        [Test]
        public void TheVersion48Fixture_LoadsAsCareerNormal()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v48.mgl")));
            Assert.AreEqual(48, header.FormatVersion);
            Assert.AreEqual("", header.Mode, "older headers have no mode");
            var loaded = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(GameMode.Career, loaded.Mode);
            Assert.IsTrue(loaded.Difficulty.IsIdentity);
        }

        [Test]
        public void TheVersion49Fixture_IsACustomCareerGame()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v49.mgl")));
            Assert.AreEqual(49, header.FormatVersion);
            Assert.AreEqual("Career", header.Mode);
            var loaded = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(DifficultyPreset.Custom, loaded.Difficulty.Preset);
            Assert.AreEqual(DifficultyLevel.Easy, loaded.Difficulty.LevelOf(DifficultySetting.StartingMoney));
            Assert.AreEqual(DifficultyLevel.Hard, loaded.Difficulty.LevelOf(DifficultySetting.WeatherHarshness));
        }

        [Test]
        public void TheHeaderNamesTheModeAndScenario()
        {
            var file = SaveFormat.Encode(SaveTestWorld.Header(NewGame(ScenarioSetup())), NewGame(ScenarioSetup()).Capture());
            var header = SaveFormat.ReadHeader(file);
            Assert.AreEqual("Scenario", header.Mode);
            Assert.AreEqual("Rescue a failing resort", header.ScenarioName);
        }
    }
}
