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

            Assert.IsInstanceOf<SessionResortStatusSource>(Hud.Status, "the balance comes from the session; the rest from the placeholder (game-play-economy)");
            Assert.AreEqual("Tl 1,000,000", Hud.Money.Value.Text);
            Assert.AreEqual(HudFormat.Minus + "4 °C", Hud.Weather.Temperature.Text);
            Assert.AreEqual("114 cm", Hud.Weather.SnowTop.Text);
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
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null, "main menu");
            yield return Frames(2);
            Assert.IsNull(GameUi, "the Game scene's UI is gone");
            Assert.IsNull(Menu.Root.Q("money-pill"));
            Assert.IsNull(Menu.Root.panel.visualTree.Q("money-pill"), "no HUD element on the panel");
            Assert.IsNull(Menu.Root.panel.visualTree.Q("hud-top"));
        }
    }
}
