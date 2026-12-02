using System.Collections;
using System.Linq;
using Mogul.UI.Settings;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    public sealed class ShellTests : MogulUiFixture
    {
        [UnityTest]
        public IEnumerator BootingTwiceLeavesOneAppRoot()
        {
            Boot();
            Boot();
            yield return null;

            Assert.AreEqual(1, Object.FindObjectsByType<AppRoot>(FindObjectsInactive.Include).Length);
        }

        [UnityTest]
        public IEnumerator FirstLaunchUsesDefaults()
        {
            Boot();
            yield return LoadMainMenu();

            Assert.AreEqual(GameSettings.Default, App.Settings.Current);
            Assert.IsFalse(Menu.Root.ClassListContains(ThemeService.NightClass));
            Assert.AreEqual(MainMenuTests.Hex("#f4f9fe"), Menu.Root.Q("screen").resolvedStyle.backgroundColor, "surface-100");
            Assert.AreEqual(MainMenuTests.Hex("#0d2a4a"), Menu.Root.Q<Button>("new-game").resolvedStyle.color, "ink");
            Assert.AreEqual(DisplayMode.Fullscreen, DisplayModes.Applied.Single());
        }

        [UnityTest]
        public IEnumerator SwitchingThemeChangesResolvedColourNextFrame()
        {
            Boot();
            yield return LoadMainMenu();
            var screen = Menu.Root.Q("screen");
            Assert.AreEqual(MainMenuTests.Hex("#f4f9fe"), screen.resolvedStyle.backgroundColor);

            Theme? raised = null;
            App.Theme.Changed += t => raised = t;
            App.Settings.Set(App.Settings.Current.WithTheme(Theme.Night));
            yield return null; // the frame in which the change is drawn

            Assert.AreEqual(Theme.Night, raised);
            Assert.AreEqual(MainMenuTests.Hex("#0b1a2e"), screen.resolvedStyle.backgroundColor);
        }

        [UnityTest]
        public IEnumerator SmallerSafeAreaKeepsButtonsInside()
        {
            Boot();
            var texture = UseScreenSize(1280, 720);
            // A notch-like safe area: 120 px cut from the left, 60 px from the top, 40 px from the bottom.
            var safe = new Rect(120, 40, 1280 - 120 - 30, 720 - 60 - 40);
            App.Ui.SafeAreaSource = () => new SafeAreaInfo(safe, new Vector2(1280, 720));
            yield return LoadMainMenu();
            yield return Frames(3);

            var panelRect = Menu.Root.panel.visualTree.worldBound;
            var sx = panelRect.width / 1280f;
            var sy = panelRect.height / 720f;
            var safeInPanel = new Rect(
                safe.xMin * sx,
                (720 - safe.yMax) * sy,
                safe.width * sx,
                safe.height * sy);

            var buttons = Buttons(Menu.Root);
            Assert.IsNotEmpty(buttons);
            foreach (var button in buttons)
            {
                AssertInside(safeInPanel, button.worldBound, button.name);
            }

            AssertInside(safeInPanel, Menu.Root.Q<Label>("version").worldBound, "version label");
            AssertInside(safeInPanel, Menu.Root.Q<Label>("title").worldBound, "title");

            var screen = Menu.Root.Q("screen").worldBound;
            Assert.AreEqual(panelRect.size, screen.size, "the menu background fills the whole screen, not only the safe area");
            Object.Destroy(texture);
        }
    }
}
