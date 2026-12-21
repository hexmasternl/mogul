using Mogul.Simulation.Session;
using Mogul.Simulation.Setup;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;

namespace Mogul.Tests.Setup
{
    /// <summary>The game setup on the session and the hand-off to the Game scene (game-play-new-game-setup 1.1, design §1).</summary>
    public sealed class GameSetupTests
    {
        [Test]
        public void ASessionCreatedWithoutASetup_IsCareerNormal()
        {
            var session = GameSession.FromMap(Field(), new MapCover());
            Assert.AreEqual(GameMode.Career, session.Mode);
            Assert.AreEqual(GameMode.Career, session.Setup.Mode);
            Assert.AreEqual(DifficultyPreset.Normal, session.Difficulty.Preset);
            Assert.IsTrue(session.Difficulty.IsIdentity, "Normal changes nothing");
            foreach (var setting in DifficultyValues.Settings)
            {
                Assert.AreEqual(DifficultyLevel.Normal, session.Difficulty.LevelOf(setting), setting.ToString());
            }

            Assert.IsNull(session.Setup.Scenario);
        }

        [Test]
        public void ASessionKeepsTheSetupItWasCreatedWith()
        {
            var setup = new GameSetup(GameMode.Sandbox, DifficultyValues.Normal);
            var session = GameSession.FromMap(Field(), new MapCover(), setup: setup);
            Assert.AreSame(setup, session.Setup);
            Assert.IsTrue(session.Setup.IsSandbox);
        }

        [Test]
        public void TheChoiceIsTakenOnce()
        {
            var setup = new GameSetup(GameMode.Scenario, DifficultyValues.Normal, new ScenarioState("five-thousand-skiers"));
            GameSetupChoice.Pending = setup;
            Assert.AreSame(setup, GameSetupChoice.Take());
            Assert.IsNull(GameSetupChoice.Take(), "used by one game only");
            Assert.IsNull(GameSetupChoice.Pending);
        }

        [Test]
        public void AScenarioGameNeedsItsScenarioState()
        {
            Assert.Throws<System.ArgumentException>(() => new GameSetup(GameMode.Scenario, DifficultyValues.Normal));
        }

        private static Mogul.Simulation.Terrain.HeightField Field() => Mogul.Tests.Lifts.ChairLiftTestLines.Slope(10f);
    }
}
