using System;
using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Setup;
using Mogul.Simulation.Visitors;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// Scenarios and the other modes in the real scenes (game-play-new-game-setup 4.3, 4.4, 4.5, 6.1; spec game-scenarios):
    /// a scenario starts from the New game screen (empty start or the renamed start save), the Goals panel shows its
    /// section, the outcome panel opens on a win or loss with Keep playing, Try again and Main menu, and every mode keeps
    /// its setup through save and Continue.
    /// </summary>
    public sealed class ScenarioPlayTests : SaveFixture
    {
        private const string Rescue = "rescue-a-failing-resort";
        private const string FiveThousand = "five-thousand-skiers";
        private static readonly DateTime Day0 = new DateTime(2026, 11, 1);

        private IEnumerator MainMenuWithTheSaveFolder()
        {
            Boot(catalog: new FileSaveCatalog());
            yield return LoadMainMenu();
        }

        private static IEnumerator StartScenario(string id, string name)
        {
            Click(Q("new-game"));
            var screen = Menu.NewGame;
            screen.SelectMode(GameMode.Scenario);
            screen.Next();
            Assert.AreEqual(Mogul.UI.MainMenu.NewGameStep.Scenario, screen.Step);
            Assert.IsTrue(screen.Scenarios.Select(id), "a card for " + id);
            screen.SetName(name);
            Assert.IsTrue(screen.CanStart, screen.NameIssueText);
            screen.StartGame();
            yield return WaitForGameScene();
        }

        private static IEnumerator BackToMainMenuAndContinue()
        {
            yield return ClickMainMenu();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null && Menu.Message != null,
                "the main menu", 1200);
            yield return null;
            Assert.IsTrue(Q("continue").enabledSelf, "Continue is enabled");
            Click(Q("continue"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();
        }

        /// <summary>Moves the clock to 23:30 on <paramref name="date"/> and plays past midnight (the nightly evaluation).</summary>
        private static void PlayThroughTheNightOf(DateTime date)
        {
            Game.Calendar.Set(VisitorSystem.At((long)(date.Date - Day0).TotalDays, 23.5));
            PlayOn(3600.0);
        }

        [UnityTest]
        public IEnumerator ScenarioStart_Rescue_IsTheRenamedStartSave_WithGoalsInTheGoalsPanel_AndContinueKeepsIt()
        {
            yield return MainMenuWithTheSaveFolder();
            yield return StartScenario(Rescue, "Alpenrose");

            Assert.AreEqual(GameMode.Scenario, Game.Mode);
            Assert.AreEqual(Rescue, Game.Setup.Scenario.ScenarioId);
            Assert.AreEqual("Alpenrose", Game.Resort.Name, "the player's name, not the start save's");
            Assert.Greater(Game.Lifts.Count, 0, "the prebuilt lifts");
            Assert.Less(Game.Ledger.BalanceTaler, 0, "in debt");
            Assert.Less(Game.ResortValue.Reputation.Value, 50.0);

            GameUi.Milestones.Open();
            yield return null;
            Assert.IsTrue(IsShown(GameUi.Milestones.ScenarioSection), "the scenario section");
            Assert.AreEqual("Rescue a failing resort", GameUi.Milestones.ScenarioHeading.text);
            StringAssert.Contains("30 Apr 2028", GameUi.Milestones.ScenarioDeadline.text);
            StringAssert.Contains("days left", GameUi.Milestones.ScenarioDeadline.text);
            Assert.AreEqual(2, GameUi.Milestones.ScenarioGoalRows.Count);
            GameUi.Milestones.Close();

            yield return SaveAndWait();
            yield return BackToMainMenuAndContinue();
            Assert.AreEqual(GameMode.Scenario, Game.Mode, "Continue keeps the scenario");
            Assert.AreEqual(Rescue, Game.Setup.Scenario.ScenarioId);
            Assert.AreEqual(new DateTime(2028, 4, 30), Game.Setup.Scenario.Deadline);
            Assert.AreEqual("Alpenrose", Game.Resort.Name);
            Assert.AreEqual(ScenarioOutcome.Running, Game.Scenario.Outcome);
        }

        [UnityTest]
        public IEnumerator ProgressVisible_FiveThousand_ShowsYesterdaysVisitors_AndKeepPlayingAfterAWin()
        {
            yield return MainMenuWithTheSaveFolder();
            yield return StartScenario(FiveThousand, "Snowfield");
            Assert.AreEqual(0, Game.Lifts.Count, "an empty start");

            Game.Visitors.DailyVisitors.Restore(1_240, Enumerable.Empty<int>());
            Game.Scenario.Evaluate();
            GameUi.Milestones.Open();
            yield return null;
            var row = GameUi.Milestones.ScenarioGoalRows[0];
            StringAssert.Contains("1,240 / 5,000", string.Join(" ", row.Query<Label>().ToList().Select(l => l.text)));
            GameUi.Milestones.Close();

            Game.Visitors.DailyVisitors.Restore(0, Enumerable.Range(1, 5_000));
            PlayThroughTheNightOf(new DateTime(2027, 1, 20));
            yield return null;
            Assert.AreEqual(ScenarioOutcome.Won, Game.Scenario.Outcome);
            Assert.IsTrue(Game.Speed.IsPaused, "the game pauses");
            var panel = GameUi.ScenarioOutcome;
            Assert.IsTrue(panel.IsOpen && IsShown(panel.Container), "the win screen");
            Assert.AreEqual(ScenarioOutcomePanel.WonTitle, panel.Title.text);
            Assert.IsTrue(IsShown(panel.KeepPlayingButton) && IsShown(panel.TryAgainButton) && IsShown(panel.MainMenuButton));
            foreach (var b in new[] { panel.KeepPlayingButton, panel.TryAgainButton, panel.MainMenuButton })
            {
                Assert.GreaterOrEqual(b.worldBound.height, 44f, b.name + " is a 44 px target");
            }

            Click(panel.KeepPlayingButton);
            yield return null;
            Assert.IsFalse(panel.IsOpen);
            Assert.IsTrue(Game.Speed.IsPaused, "continues paused");
            Assert.IsNull(Game.Setup.Scenario.Deadline, "no deadline");
            Game.Speed.Select(GameSpeed.Play);
            Assert.IsFalse(Game.Speed.IsPaused, "a won game plays on");
            GameUi.Milestones.Open();
            yield return null;
            StringAssert.StartsWith("Scenario won", GameUi.Milestones.ScenarioHeading.text);
        }

        [UnityTest]
        public IEnumerator ContinueALostScenario_OpensPausedOnTheLoseScreen_AndTryAgainStartsItAnew()
        {
            yield return MainMenuWithTheSaveFolder();
            yield return StartScenario(FiveThousand, "Snowfield");
            PlayThroughTheNightOf(Game.Setup.Scenario.Deadline.Value);
            yield return null;
            Assert.AreEqual(ScenarioOutcome.Lost, Game.Scenario.Outcome);
            var panel = GameUi.ScenarioOutcome;
            Assert.IsTrue(panel.IsOpen);
            Assert.AreEqual(ScenarioOutcomePanel.LostTitle, panel.Title.text);
            Assert.IsFalse(IsShown(panel.KeepPlayingButton), "a loss has no Keep playing");
            Assert.AreEqual(1, panel.GoalLines.Count);
            StringAssert.Contains("not met", panel.GoalLines[0].Value);

            Click(panel.MainMenuButton); // saves, then leaves
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null, "the main menu", 1200);
            yield return null;
            Click(Q("continue"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();
            Assert.AreEqual(ScenarioOutcome.Lost, Game.Scenario.Outcome);
            Assert.IsTrue(Game.Speed.IsPaused);
            Assert.IsTrue(GameUi.ScenarioOutcome.IsOpen, "the lose screen is open");
            Game.Speed.Select(GameSpeed.Play);
            Assert.IsTrue(Game.Speed.IsPaused, "a lost game cannot be unpaused");

            Click(GameUi.ScenarioOutcome.TryAgainButton);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && GameUi != null
                                       && SimulationRunner.Current != null && SimulationRunner.Current.Session != null
                                       && SimulationRunner.Current.Session.Scenario != null
                                       && SimulationRunner.Current.Session.Scenario.Outcome == ScenarioOutcome.Running, "the new scenario game", 1200);
            yield return WaitForGameScene();
            Assert.AreEqual(FiveThousand, Game.Setup.Scenario.ScenarioId);
            Assert.AreEqual("Snowfield 2", Game.Resort.Name, "the same name, suffixed so the slug is unique");
            Assert.AreEqual(new DateTime(2029, 4, 30), Game.Setup.Scenario.Deadline);
        }

        // ---- 6.1: each mode keeps its setup through save and Continue ----

        [UnityTest]
        public IEnumerator CareerHard_And_Sandbox_KeepTheirSetup_ThroughSaveAndContinue([Values(GameMode.Career, GameMode.Sandbox)] GameMode mode)
        {
            yield return MainMenuWithTheSaveFolder();
            Click(Q("new-game"));
            var screen = Menu.NewGame;
            screen.SelectMode(mode);
            screen.Next();
            if (mode == GameMode.Career)
            {
                screen.SelectPreset(DifficultyPreset.Hard);
            }

            screen.SetName("Mode Test");
            screen.StartGame();
            yield return WaitForGameScene();
            Assert.AreEqual(mode, Game.Mode);
            var preset = Game.Difficulty.Preset;
            PlayOn(60.0);
            yield return SaveAndWait();
            yield return BackToMainMenuAndContinue();

            Assert.AreEqual(mode, Game.Mode, "Continue keeps the mode");
            Assert.AreEqual(preset, Game.Difficulty.Preset, "and the difficulty");
            Assert.IsNull(Game.Scenario);
            if (mode == GameMode.Sandbox)
            {
                Assert.IsTrue(Game.Ledger.Unlimited, "Sandbox money after loading");
                Assert.IsTrue(Game.Bank.Disabled);
            }
            else
            {
                Assert.AreEqual(DifficultyPreset.Hard, Game.Difficulty.Preset);
            }
        }
    }
}
