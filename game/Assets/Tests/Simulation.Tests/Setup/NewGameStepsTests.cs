using System.Linq;
using Mogul.Editor.Maps;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Setup;
using Mogul.UI.MainMenu;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Mogul.Tests.Setup
{
    /// <summary>
    /// The New game screen's step flow built from the main menu's UXML, edit mode (game-play-new-game-setup 3.1, 3.2;
    /// specs new-game-setup "Mode cards", "Back to the main menu", "Career setup", "Sandbox setup has no difficulty",
    /// "Valid name", "Slug already used"; game-difficulty "Preset fills every value", "Custom mix"). Starting a game and the
    /// touch and keyboard flow run in play mode (NewGameMenuTests).
    /// </summary>
    public sealed class NewGameStepsTests
    {
        private static NewGamePanel Open(params string[] takenSlugs)
        {
            var root = Mogul.Tests.Achievements.AchievementsPanelTests.Menu();
            var catalogue = AssetDatabase.LoadAssetAtPath<MapCatalogue>(MapCatalogue.AssetPath);
            var panel = new NewGamePanel(root, new FixedMapCardSource(MainMenuMapCards.CardsOf(catalogue), MainMenuMapCards.DefaultIdOf(catalogue)),
                () => takenSlugs);
            panel.Open();
            return panel;
        }

        private static bool Shown(VisualElement e) => e.style.display.value != DisplayStyle.None;

        [Test]
        public void ModeCards_CareerScenarioSandbox_WithDescriptions_CareerSelected()
        {
            var panel = Open();
            Assert.AreEqual(NewGameStep.Mode, panel.Step);
            CollectionAssert.AreEqual(new[] { "Career", "Scenario", "Sandbox" }, panel.Modes.Select(m => m.Name.text).ToArray());
            CollectionAssert.AreEqual(new[] { GameMode.Career, GameMode.Scenario, GameMode.Sandbox }, panel.Modes.Select(m => m.Mode).ToArray());
            foreach (var card in panel.Modes)
            {
                Assert.IsNotEmpty(card.Description.text, card.Mode + " has a one-line description");
                Assert.IsTrue(card.Root.ClassListContains("mogul-button"), "the whole card is a button");
                var selected = card.Mode == GameMode.Career;
                Assert.AreEqual(selected, card.IsSelected, card.Mode.ToString());
                Assert.AreEqual(selected, card.Root.ClassListContains(NewGamePanel.ModeSelectedClass));
                Assert.AreEqual(selected ? Visibility.Visible : Visibility.Hidden, card.Check.style.visibility.value, "a check, not colour alone");
            }

            Assert.AreEqual(GameMode.Career, panel.SelectedMode);
            Assert.IsTrue(Shown(panel.ModeSection));
            Assert.IsFalse(Shown(panel.MapSection) || Shown(panel.NameSection) || Shown(panel.DifficultySection) || Shown(panel.ScenarioSection));
            Assert.IsTrue(Shown(panel.NextButton) && Shown(panel.BackButton));
            Assert.IsFalse(Shown(panel.StartButton), "Start shows on the setup step");
        }

        [Test]
        public void BackOnTheModeStep_ClosesWithoutStarting()
        {
            var panel = Open();
            var closed = 0;
            var started = 0;
            panel.Closed += () => closed++;
            panel.StartRequested += _ => started++;
            panel.Back();
            Assert.AreEqual(1, closed);
            Assert.AreEqual(0, started);
            Assert.IsFalse(panel.IsOpen);
        }

        [Test]
        public void CareerSetup_ShowsMapsNameAndDifficulty_WithBaseMapAndNormal()
        {
            var panel = Open();
            panel.Next();
            Assert.AreEqual(NewGameStep.Setup, panel.Step);
            Assert.IsTrue(Shown(panel.MapSection) && Shown(panel.NameSection) && Shown(panel.DifficultySection));
            Assert.IsFalse(Shown(panel.ModeSection));
            Assert.AreEqual(MapCatalogue.BaseId, panel.Maps.SelectedId);
            Assert.AreEqual(DifficultyPreset.Normal, panel.Preset);
            Assert.IsTrue(panel.PresetButtons[DifficultyPreset.Normal].ClassListContains(NewGamePanel.SegmentSelectedClass));
            Assert.IsTrue(Shown(panel.StartButton) && !Shown(panel.NextButton));
            Assert.AreEqual(GameMode.Career, panel.Game.Mode);
            Assert.AreSame(DifficultyValues.Normal, panel.Game.Difficulty, "Normal is today's game exactly");
        }

        [Test]
        public void SandboxSetup_HasNoDifficulty_AndStartsOnNormal()
        {
            var panel = Open();
            panel.SelectMode(GameMode.Sandbox);
            panel.Next();
            Assert.AreEqual(NewGameStep.Setup, panel.Step);
            Assert.IsTrue(Shown(panel.MapSection) && Shown(panel.NameSection));
            Assert.IsFalse(Shown(panel.DifficultySection), "no difficulty choice in Sandbox");
            Assert.IsTrue(panel.Game.IsSandbox);
            Assert.AreSame(DifficultyValues.Normal, panel.Game.Difficulty);
        }

        [Test]
        public void BackFromSetup_ReturnsToTheModeStep_KeepingTheMode()
        {
            var panel = Open();
            panel.SelectMode(GameMode.Sandbox);
            panel.Next();
            panel.Back();
            Assert.IsTrue(panel.IsOpen);
            Assert.AreEqual(NewGameStep.Mode, panel.Step);
            Assert.AreEqual(GameMode.Sandbox, panel.SelectedMode);
            Assert.IsTrue(panel.Modes[2].IsSelected);
        }

        [Test]
        public void ScenarioList_ShowsEveryScenarioWithItsFacts_FirstSelected_ArrowsAndClicksSelect()
        {
            var panel = Open();
            var shown = 0;
            panel.ScenarioStepShown += () => shown++;
            panel.SelectMode(GameMode.Scenario);
            panel.Next();
            Assert.AreEqual(NewGameStep.Scenario, panel.Step);
            Assert.AreEqual(1, shown, "the scenario code is told to fill the list");
            Assert.IsTrue(Shown(panel.ScenarioSection) && Shown(panel.NameSection));
            Assert.IsFalse(Shown(panel.ScenarioEmptyNote), "the catalogue has scenarios");
            Assert.IsFalse(Shown(panel.MapSection) || Shown(panel.DifficultySection));

            var cards = panel.Scenarios.Cards;
            Assert.AreEqual(ScenarioCatalogue.Shipped.Entries.Count, cards.Count);
            Assert.AreEqual(cards.Count, panel.ScenarioList.childCount);
            var rescue = cards.First(c => c.Entry.Id == "rescue-a-failing-resort");
            Assert.AreEqual("Rescue a failing resort", rescue.Name.text);
            StringAssert.Contains(panel.Maps.CardOf("base").Map.Name, rescue.Facts.text);
            StringAssert.Contains("Normal", rescue.Facts.text);
            StringAssert.Contains("30 April 2028", rescue.Facts.text);
            Assert.IsTrue(cards[0].IsSelected, "the first scenario is selected");
            Assert.IsTrue(panel.CanStart);
            Assert.AreEqual(cards[0].Entry.Id, panel.Game.Scenario.ScenarioId);

            Assert.IsTrue(panel.Scenarios.Select("five-thousand-skiers"));
            Assert.AreEqual("five-thousand-skiers", panel.Game.Scenario.ScenarioId);
            Assert.AreEqual(new System.DateTime(2029, 4, 30), panel.Game.Scenario.Deadline);
            Assert.AreEqual("base", panel.Setup.MapId);
        }

        [Test]
        public void ScenarioStep_StartsTheChosenScenarioSetup()
        {
            var panel = Open();
            panel.SelectMode(GameMode.Scenario);
            panel.Next();
            var scenario = new GameSetup(GameMode.Scenario, DifficultyValues.FromPreset(DifficultyPreset.Hard), new ScenarioState("test"));
            panel.SetScenario(scenario, "low-range");
            Assert.IsTrue(panel.CanStart);
            NewGameSetup started = null;
            panel.StartRequested += s => started = s;
            panel.StartGame();
            Assert.AreSame(scenario, started.Game);
            Assert.AreEqual("low-range", started.MapId, "a scenario fixes its map");
        }

        [Test]
        public void ValidName_StartsWithIt_AndNamesTheSaveFile()
        {
            var panel = Open("saved-resort");
            panel.Next();
            panel.SetName("  Alpenrose ");
            Assert.IsEmpty(panel.NameIssueText);
            Assert.IsFalse(Shown(panel.NameIssue));
            Assert.AreEqual("Save file: alpenrose.mgl", panel.SaveFile.text);
            Assert.IsTrue(panel.StartButton.enabledSelf);
            NewGameSetup started = null;
            panel.StartRequested += s => started = s;
            panel.StartGame();
            Assert.AreEqual("Alpenrose", started.ResortName);
        }

        [Test]
        public void SlugAlreadyUsed_SaysSo_AndDisablesStart()
        {
            var panel = Open("alpenrose");
            panel.Next();
            panel.SetName("Alpenrose");
            Assert.AreEqual(NewGamePanel.NameUsedMessage, panel.NameIssue.text);
            Assert.IsTrue(Shown(panel.NameIssue));
            Assert.IsFalse(panel.StartButton.enabledSelf);
            var started = 0;
            panel.StartRequested += _ => started++;
            panel.StartGame();
            Assert.AreEqual(0, started);

            panel.SetName("   ");
            Assert.AreEqual(Mogul.UI.Hud.ResortSettingsPanel.EmptyMessage, panel.NameIssue.text);
            panel.SetName(new string('x', 41));
            Assert.AreEqual(Mogul.UI.Hud.ResortSettingsPanel.TooLongMessage, panel.NameIssue.text);
            Assert.IsFalse(panel.StartButton.enabledSelf);
        }

        [Test]
        public void SuggestedName_IsNewResort_OrTheFirstFreeNumber()
        {
            Assert.AreEqual("New Resort", NewGamePanel.SuggestedName(new string[0]));
            Assert.AreEqual("New Resort 2", NewGamePanel.SuggestedName(new[] { "new-resort" }));
            Assert.AreEqual("New Resort 3", NewGamePanel.SuggestedName(new[] { "new-resort", "new-resort-2" }));
            var panel = Open("new-resort");
            Assert.AreEqual("New Resort 2", panel.NameField.value);
        }

        [Test]
        public void PresetFillsEveryValue()
        {
            var panel = Open();
            panel.Next();
            panel.SelectPreset(DifficultyPreset.Hard);
            Assert.AreEqual(DifficultyPreset.Hard, panel.Game.Difficulty.Preset);
            foreach (var row in panel.DifficultyRows)
            {
                Assert.AreEqual(DifficultyLevel.Hard, panel.Game.Difficulty.LevelOf(row.Setting));
                StringAssert.StartsWith(NewGamePanel.DifficultyRow.LevelName(row.Setting, DifficultyLevel.Hard), row.Value.text, row.Setting.ToString());
                Assert.IsFalse(Shown(row.Levels), "the level buttons show in Custom only");
            }

            Assert.IsTrue(panel.PresetButtons[DifficultyPreset.Hard].ClassListContains(NewGamePanel.SegmentSelectedClass));
            Assert.IsFalse(panel.PresetButtons[DifficultyPreset.Normal].ClassListContains(NewGamePanel.SegmentSelectedClass));
        }

        [Test]
        public void CustomMix_StartsFromTheLastPreset_AndChangesOnlyThePickedValues()
        {
            var panel = Open();
            panel.Next();
            panel.SelectPreset(DifficultyPreset.Custom);
            foreach (var row in panel.DifficultyRows)
            {
                Assert.IsTrue(Shown(row.Levels), "Custom shows each value's three levels");
                Assert.IsTrue(row.SegmentOf(DifficultyLevel.Normal).ClassListContains(NewGamePanel.SegmentSelectedClass), "starts from Normal");
            }

            panel.SetLevel(DifficultySetting.StartingMoney, DifficultyLevel.Easy);
            panel.SetLevel(DifficultySetting.BreakdownRate, DifficultyLevel.Hard);
            var d = panel.Game.Difficulty;
            Assert.AreEqual(DifficultyPreset.Custom, d.Preset);
            Assert.AreEqual(1.5, d.StartingMoney, 1e-9);
            Assert.AreEqual(1.5, d.BreakdownRate, 1e-9);
            Assert.AreEqual(DifficultyLevel.Normal, d.LevelOf(DifficultySetting.ConstructionPrices));
            Assert.AreEqual(DifficultyLevel.Normal, d.LevelOf(DifficultySetting.VisitorDemand));
            Assert.AreEqual(DifficultyLevel.Normal, d.LevelOf(DifficultySetting.WeatherHarshness));
            var money = panel.DifficultyRows[(int)DifficultySetting.StartingMoney];
            Assert.AreEqual(Mogul.UI.Hud.ResortSettingsPanel.ValueText(d, DifficultySetting.StartingMoney), money.Value.text);
            Assert.IsTrue(money.SegmentOf(DifficultyLevel.Easy).ClassListContains(NewGamePanel.SegmentSelectedClass));

            // A preset after Hard: Custom starts from Hard.
            panel.SelectPreset(DifficultyPreset.Hard);
            panel.SelectPreset(DifficultyPreset.Custom);
            Assert.AreEqual(DifficultyLevel.Hard, panel.Game.Difficulty.LevelOf(DifficultySetting.VisitorDemand));
        }

        [Test]
        public void ReopeningResetsTheFlow()
        {
            var panel = Open();
            panel.SelectMode(GameMode.Sandbox);
            panel.Next();
            panel.SetName("Somewhere");
            panel.Back();
            panel.Back();
            panel.Open();
            Assert.AreEqual(NewGameStep.Mode, panel.Step);
            Assert.AreEqual(GameMode.Career, panel.SelectedMode);
            Assert.AreEqual(DifficultyPreset.Normal, panel.Preset);
            Assert.AreEqual("New Resort", panel.NameField.value);
        }
    }
}
