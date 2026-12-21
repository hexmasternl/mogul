using System.Collections;
using System.Linq;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Setup;
using Mogul.UI.Hud;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The game's difficulty in the Resort settings panel (game-play-new-game-setup 2.6; spec game-difficulty "Shown in
    /// settings"): the preset name and the five values with their levels as text, none of them changeable.
    /// </summary>
    public sealed class ResortSettingsDifficultyTests : HudFixture
    {
        private static ResortSettingsPanel Settings => GameUi.ResortSettings;

        /// <summary>A new game from the main menu with <paramref name="setup"/> handed to the New game screen's Start.</summary>
        private IEnumerator NewGameWith(GameSetup setup)
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            Assert.IsTrue(Menu.NewGame.IsOpen);
            Menu.NewGame.Next(); // Career is selected
            Menu.NewGame.SetDifficulty(setup?.Difficulty ?? DifficultyValues.Normal);
            Menu.NewGame.StartGame();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene
                                       && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }
                                       && Hud != null && GameUi.Game != null, "Game scene with a session");
            UseClearedScreenSize(1280, 720);
            yield return Frames(3);
        }

        [UnityTest]
        public IEnumerator ShownInSettings_ACustomGame()
        {
            var custom = DifficultyValues.Custom(new[]
            {
                DifficultyLevel.Easy, DifficultyLevel.Normal, DifficultyLevel.Hard, DifficultyLevel.Hard, DifficultyLevel.Easy,
            });
            yield return NewGameWith(new GameSetup(GameMode.Career, custom));
            Assert.AreEqual(DifficultyPreset.Custom, GameUi.Game.Difficulty.Preset, "the game started with the chosen setup");

            Settings.Open();
            yield return Frames(3);
            Assert.IsTrue(Settings.IsOpen);
            Assert.AreEqual("Custom", Settings.DifficultyPreset.text);
            var values = Settings.DifficultyValues;
            Assert.AreEqual(5, values.childCount, "one row per value");
            Assert.AreEqual("Easy · × 1.5", values.Q<Label>("resort-difficulty-value-StartingMoney").text);
            Assert.AreEqual("Normal · × 1", values.Q<Label>("resort-difficulty-value-ConstructionPrices").text);
            Assert.AreEqual("Hard · × 0.85", values.Q<Label>("resort-difficulty-value-VisitorDemand").text);
            Assert.AreEqual("Harsh", values.Q<Label>("resort-difficulty-value-WeatherHarshness").text);
            Assert.AreEqual("Easy · × 0.5", values.Q<Label>("resort-difficulty-value-BreakdownRate").text);
            CollectionAssert.AreEqual(new[] { "Starting money", "Construction prices", "Visitor demand", "Weather", "Breakdown rate" },
                values.Children().Select(r => r.Q<Label>().text).ToArray());

            var section = GameUi.Root.Q("resort-difficulty");
            Assert.AreEqual(0, section.Query<Button>().ToList().Count + section.Query<Toggle>().ToList().Count
                               + section.Query<TextField>().ToList().Count, "no control: the difficulty cannot be changed");
            Assert.IsTrue(section.Query<VisualElement>().ToList().All(e => e.pickingMode == PickingMode.Ignore), "nothing in it takes a tap");
            Assert.Greater(Settings.DifficultyPreset.worldBound.height, 0f, "laid out");

            var frame = GameUi.Root.Q("resort-settings-frame").worldBound;
            var safe = GameUi.Root.Q("safe-area").worldBound;
            Assert.LessOrEqual(frame.yMax, safe.yMax + 1f, "the panel fits at 1280 × 720");
            Assert.GreaterOrEqual(frame.yMin, safe.yMin - 1f);
            var footer = Settings.ApplyButton.worldBound;
            Assert.LessOrEqual(footer.yMax, frame.yMax + 1f, "Apply stays inside the panel");
        }

        [UnityTest]
        public IEnumerator ANormalGame_ShowsNormal()
        {
            yield return NewGameWith(null);
            Settings.Open();
            yield return Frames(3);
            Assert.AreEqual("Normal", Settings.DifficultyPreset.text);
            Assert.AreEqual("Normal", Settings.DifficultyValues.Q<Label>("resort-difficulty-value-WeatherHarshness").text);
            Assert.AreEqual("Normal · × 1", Settings.DifficultyValues.Q<Label>("resort-difficulty-value-StartingMoney").text);
        }
    }
}
