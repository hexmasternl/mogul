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
    public sealed class SettingsPanelTests : MogulUiFixture
    {
        private static VisualElement Panel => Menu.SettingsPanel.Root;

        private static string[] Selected(string optionsName) =>
            Panel.Q(optionsName).Children()
                .Where(c => c.ClassListContains(SettingsPanel.SelectedClass))
                .Select(c => ((Button)c).text)
                .ToArray();

        [UnityTest]
        public IEnumerator DesktopPanelShowsAllSettingsWithCurrentValuesAndClose()
        {
            Boot();
            yield return LoadMainMenu();

            Click(Q("settings"));
            yield return null;

            Assert.IsTrue(Menu.SettingsPanel.IsOpen);
            Assert.AreEqual("Settings", Panel.Q<Label>("settings-title").text);
            CollectionAssert.AreEqual(new[] { "Day" }, Selected("theme-options"));
            CollectionAssert.AreEqual(new[] { "Fullscreen" }, Selected("display-mode-options"));
            CollectionAssert.AreEqual(new[] { "100%" }, Selected("ui-scale-options"));
            CollectionAssert.AreEqual(new[] { "85%", "100%", "115%", "130%" },
                Panel.Q("ui-scale-options").Children().Select(c => ((Button)c).text).ToArray());
            Assert.IsNotNull(Panel.Q<Button>("close"));
        }

        [UnityTest]
        public IEnumerator MobilePanelHidesDisplayMode()
        {
            Boot(mobile: true);
            yield return LoadMainMenu();

            Click(Q("settings"));
            yield return null;

            Assert.IsNull(Panel.Q("display-mode-setting"));
            Assert.IsNotNull(Panel.Q("theme-setting"));
            Assert.IsNotNull(Panel.Q("ui-scale-setting"));
        }

        [UnityTest]
        public IEnumerator CloseReturnsFocusToSettings()
        {
            Boot();
            yield return LoadMainMenu();

            Click(Q("settings"));
            yield return null;
            Click(Panel.Q<Button>("close"));
            yield return null;

            Assert.IsFalse(Menu.SettingsPanel.IsOpen);
            Assert.AreSame(Q("settings"), Menu.Root.focusController.focusedElement);
        }

        [UnityTest]
        public IEnumerator EscapeClosesPanelLikeClose()
        {
            Boot();
            yield return LoadMainMenu();

            Click(Q("settings"));
            yield return null;
            var focused = (VisualElement)Menu.Root.focusController.focusedElement ?? Panel;
            using (var cancel = NavigationCancelEvent.GetPooled())
            {
                focused.SendEvent(cancel);
            }

            yield return null;
            Assert.IsFalse(Menu.SettingsPanel.IsOpen);
            Assert.AreSame(Q("settings"), Menu.Root.focusController.focusedElement);
        }

        [UnityTest]
        public IEnumerator NightAppliesImmediatelyToPanelAndMenuBehindAndIsSaved()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("settings"));
            yield return null;

            Click(Panel.Q<Button>("theme-night"));
            yield return null;

            Assert.IsTrue(Menu.Root.ClassListContains(ThemeService.NightClass));
            Assert.AreEqual(MainMenuTests.Hex("#0b1a2e"), Menu.Root.Q("screen").resolvedStyle.backgroundColor, "menu behind");
            Assert.AreEqual(MainMenuTests.Hex("#12263f"), Panel.resolvedStyle.backgroundColor, "panel");
            CollectionAssert.AreEqual(new[] { "Night" }, Selected("theme-options"));
            Assert.AreEqual(Theme.Night, new SettingsStore(SettingsDirectory).Load().Theme, "saved");
        }

        [UnityTest]
        public IEnumerator WindowedAppliesImmediatelyAndIsSaved()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("settings"));
            yield return null;

            Click(Panel.Q<Button>("display-mode-windowed"));

            Assert.AreEqual(DisplayMode.Windowed, DisplayModes.Applied.Last());
            Assert.AreEqual(DisplayMode.Windowed, new SettingsStore(SettingsDirectory).Load().DisplayMode);
        }

        [UnityTest]
        public IEnumerator UiScale130KeepsEverythingOnScreenAt1280x720()
        {
            Boot();
            var texture = UseScreenSize(1280, 720);
            yield return LoadMainMenu();
            Click(Q("settings"));
            yield return Frames(2);

            var widthAt100 = Q("new-game").worldBound.width;
            var screenAt100 = Menu.Root.panel.visualTree.worldBound;

            Click(Panel.Q<Button>("ui-scale-130"));
            yield return Frames(3);

            Assert.AreEqual(130, App.Settings.Current.UiScale);
            Assert.AreEqual(130, new SettingsStore(SettingsDirectory).Load().UiScale);

            // Layout is in panel units; 130% shrinks the panel's logical size by 1.3, so controls appear 1.3× larger.
            var screen = Menu.Root.panel.visualTree.worldBound;
            Assert.AreEqual(screenAt100.width / 1.3f, screen.width, 2f, "panel width at 130%");
            // Within pixel snapping: the panel's fractional widths round to device pixels differently per scale.
            Assert.AreEqual(widthAt100, Q("new-game").worldBound.width, 2f, "button keeps its panel-unit size");

            foreach (var button in Buttons(Menu.Root))
            {
                AssertInside(screen, button.worldBound, button.name);
            }

            AssertInside(screen, Panel.worldBound, "settings panel");
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator SavedSettingsAreRestoredBeforeTheMenuIsShown()
        {
            WriteSettings(new GameSettings(Theme.Night, DisplayMode.Windowed, 115));
            Boot();

            // Applied while booting, before any scene exists.
            Assert.AreEqual(Theme.Night, App.Theme.Current);
            Assert.AreEqual(new Vector2Int(1670, 939), App.Ui.Panel.referenceResolution);
            Assert.AreEqual(DisplayMode.Windowed, DisplayModes.Applied.Single());

            var themedAtStart = false;
            yield return LoadScene(SceneNavigator.MainMenuScene);
            // The controller registers in Start, which runs before the scene's first rendered frame.
            yield return WaitFor(() => Menu?.SettingsPanel != null, "menu start");
            themedAtStart = Menu.Root.ClassListContains(ThemeService.NightClass);
            Assert.IsTrue(themedAtStart, "menu must appear in the Night theme straight away");
        }

        [UnityTest]
        public IEnumerator PanelHasDuskTitleBarWithGoldHeading()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("settings"));
            yield return Frames(2);

            Assert.AreEqual(MainMenuTests.Hex("#13345c"), Panel.Q("title-bar").resolvedStyle.backgroundColor);
            Assert.AreEqual(MainMenuTests.Hex("#f5b942"), Panel.Q<Label>("settings-title").resolvedStyle.color);
        }

        [UnityTest]
        public IEnumerator PanelShadowUsesTheThemeShadowColour()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("settings"));
            yield return Frames(2);

            var shadow = Menu.Root.Q("settings-shadow");
            Assert.IsNotNull(shadow.resolvedStyle.backgroundImage.texture, "shadow sprite");
            AssertColour(new Color(13 / 255f, 42 / 255f, 74 / 255f, 0.16f), shadow.resolvedStyle.unityBackgroundImageTintColor);
            Assert.Greater(shadow.worldBound.width, Panel.worldBound.width, "shadow extends past the panel");

            Click(Panel.Q<Button>("theme-night"));
            yield return null;
            AssertColour(new Color(0, 0, 0, 0.45f), shadow.resolvedStyle.unityBackgroundImageTintColor);
        }

        private static void AssertColour(Color expected, Color actual)
        {
            Assert.AreEqual(expected.r, actual.r, 0.01f, "r");
            Assert.AreEqual(expected.g, actual.g, 0.01f, "g");
            Assert.AreEqual(expected.b, actual.b, 0.01f, "b");
            Assert.AreEqual(expected.a, actual.a, 0.01f, "a");
        }
    }
}
