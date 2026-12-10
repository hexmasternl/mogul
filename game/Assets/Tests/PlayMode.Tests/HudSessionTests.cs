using System.Collections;
using Mogul.UI.Hud;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>A new game shows the HUD with the placeholder figures; Main menu leaves it (game-player-hud 2.2).</summary>
    public sealed class HudSessionTests : HudFixture
    {
        [UnityTest]
        public IEnumerator NewGame_ShowsThePlaceholderFigures_AndMainMenuSitsBottomLeft()
        {
            yield return NewGame();
            var texture = UseClearedScreenSize(1920, 1080);
            yield return Frames(3);

            Assert.IsInstanceOf<SessionResortStatusSource>(Hud.Status, "the balance and the weather come from the session (game-play-economy, game-play-weather)");
            Assert.AreEqual("Tl 2,000,000", Hud.Money.Value.Text);
            var game = Mogul.Presentation.Session.SimulationRunner.Current.Session;
            var village = game.WeatherAt(game.WeatherHeights.Village);
            Assert.AreEqual(HudFormat.Temperature(village.AirC), Hud.Weather.Temperature.Text, "the weather service's village temperature");
            Assert.AreEqual(HudFormat.Wind(game.WeatherAt(game.WeatherHeights.Mid).WindKmh), Hud.Weather.Wind.Text, "the mid-mountain wind");
            Assert.AreEqual(village.Sky, Hud.Weather.Sky);
            Assert.AreEqual("114 cm", Hud.Weather.SnowTop.Text, "a new game starts with the starting depths");
            Assert.AreEqual("64 cm", Hud.Weather.SnowValley.Text);
            Assert.AreEqual("0", Hud.Visitors.Resort.Text);
            Assert.AreEqual("0", Hud.Visitors.Slopes.Text);
            Assert.IsFalse(Hud.Money.ShowsWarning);

            var safe = Hud.Root.Q("safe-area").worldBound;
            var menu = Hud.MainMenuButton.worldBound;
            Assert.AreEqual(safe.xMin + 24f, menu.xMin, 1f, "Main menu sits at the left");
            Assert.AreEqual(safe.yMax - 24f, menu.yMax, 1f, "Main menu sits at the bottom");
            Capture(texture, "hud-new-game");
        }

        [UnityTest]
        public IEnumerator MainMenu_ReturnsToTheMainMenu_WithNoHud()
        {
            yield return NewGame();
            Click(Hud.MainMenuButton);
            // Leaving saves first on a worker thread; batch-mode frames are short, so allow more than the default 300.
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null, "main menu", 3000);
            yield return Frames(2);
            Assert.IsNull(GameUi, "the Game scene's UI is gone");
            Assert.IsNull(Menu.Root.Q("money-pill"));
            Assert.IsNull(Menu.Root.panel.visualTree.Q("money-pill"), "no HUD element on the panel");
            Assert.IsNull(Menu.Root.panel.visualTree.Q("hud-top"));
        }
    }
}
