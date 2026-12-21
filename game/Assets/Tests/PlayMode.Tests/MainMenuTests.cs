using System.Collections;
using System.Linq;
using Mogul.UI.MainMenu;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    public sealed class MainMenuTests : MogulUiFixture
    {
        [UnityTest]
        public IEnumerator MenuShowsTitleAndActionsInOrder()
        {
            Boot();
            yield return LoadMainMenu();

            Assert.AreEqual("MOGUL", Menu.Root.Q<Label>("title").text);
            Assert.IsTrue(Menu.Root.Q<Label>("title").ClassListContains("title"));
            var actions = Menu.Root.Q("actions").Children().Select(c => c.name).ToArray();
            CollectionAssert.AreEqual(new[] { "new-game", "continue", "achievements", "settings", "quit" }, actions);
        }

        [UnityTest]
        public IEnumerator NewGameLoadsGameSceneAndMainMenuReturns()
        {
            Boot();
            yield return LoadMainMenu();

            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && GameUi != null, "Game scene");
            Assert.IsNull(Menu, "main menu should no longer be shown");
            yield return null;

            yield return ClickMainMenu();
            // Leaving saves first on a worker thread; batch-mode frames are short, so allow more than the default 300.
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu?.SettingsPanel != null, "MainMenu scene", 3000);
            yield return null;
            Assert.AreEqual("MOGUL", Menu.Root.Q<Label>("title").text);
            Assert.AreEqual(5, Menu.Root.Q("actions").childCount);
        }

        [UnityTest]
        public IEnumerator ContinueIsDisabledWithReasonAndInert()
        {
            Boot();
            yield return LoadMainMenu();

            var continueButton = Q("continue");
            Assert.IsFalse(continueButton.enabledSelf);
            var caption = Menu.Root.Q<Label>("continue-caption");
            Assert.AreEqual("No saved games yet", caption.text);
            Assert.AreEqual(DisplayStyle.Flex, caption.resolvedStyle.display);

            Click(continueButton);
            Click(continueButton, touch: true);
            yield return Frames(5);

            Assert.AreEqual(SceneNavigator.MainMenuScene, SceneManager.GetActiveScene().name);
            Assert.IsFalse(Menu.SettingsPanel.IsOpen);
        }

        [UnityTest]
        public IEnumerator ContinueWithASaveIsEnabledAndKeepsItsCaption()
        {
            Boot(hasSave: true);
            yield return LoadMainMenu();

            Assert.IsTrue(Q("continue").enabledSelf);
            var caption = Menu.Root.Q<Label>("continue-caption");
            Assert.AreEqual(MainMenuController.ContinueCaptionWithSave, caption.text);
            Assert.AreEqual(DisplayStyle.Flex, caption.resolvedStyle.display, "the caption stays, so Continue keeps its height");
        }

        [UnityTest]
        public IEnumerator QuitCallsPlatformQuitOnDesktop()
        {
            Boot();
            yield return LoadMainMenu();

            Click(Q("quit"));
            Assert.AreEqual(1, Platform.QuitCalls);
        }

        [UnityTest]
        public IEnumerator QuitIsAbsentOnMobileAndOrderIsKept()
        {
            Boot(mobile: true);
            yield return LoadMainMenu();

            Assert.IsNull(Q("quit"));
            var actions = Menu.Root.Q("actions").Children().Select(c => c.name).ToArray();
            CollectionAssert.AreEqual(new[] { "new-game", "continue", "achievements", "settings" }, actions);
        }

        [UnityTest]
        public IEnumerator TapWorksLikeClick()
        {
            Boot();
            yield return LoadMainMenu();

            Click(Q("settings"), touch: true);
            Assert.IsTrue(Menu.SettingsPanel.IsOpen);
            yield return Frames(2); // lay out the panel before tapping into it
            Click(Menu.SettingsPanel.Root.Q<Button>("theme-night"), touch: true);
            Assert.AreEqual(Mogul.UI.Settings.Theme.Night, App.Settings.Current.Theme);
            Click(Menu.SettingsPanel.Root.Q<Button>("close"), touch: true);
            Assert.IsFalse(Menu.SettingsPanel.IsOpen);

            Click(Q("new-game"), touch: true);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "Game scene");
        }

        [UnityTest]
        public IEnumerator EveryButtonIsAtLeastHitTargetSize()
        {
            Boot();
            // At 1920×1080 one reference pixel is one screen pixel, so pixel snapping cannot shave sizes.
            var texture = UseScreenSize(1920, 1080);
            yield return LoadMainMenu();

            AssertHitTargets(Menu.Root);

            Click(Q("settings"));
            yield return Frames(2);
            AssertHitTargets(Menu.Root);

            Click(Menu.SettingsPanel.Root.Q<Button>("close"));
            Click(Q("new-game"));
            yield return WaitFor(() => GameUi != null, "Game scene");
            yield return Frames(2);
            AssertHitTargets(GameUi.Root);
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator FocusedActionShowsBrandRing()
        {
            Boot();
            var texture = UseScreenSize(1920, 1080);
            yield return LoadMainMenu();

            var newGame = Q("new-game");
            newGame.Focus();
            yield return Frames(2);

            Assert.AreEqual(3f, newGame.resolvedStyle.borderTopWidth, 0.01f);
            Assert.AreEqual(Hex("#1f5fa8"), newGame.resolvedStyle.borderTopColor);
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator ActionsHaveEightPixelGaps()
        {
            Boot();
            yield return LoadMainMenu();

            var buttons = Menu.Root.Q("actions").Children().ToList();
            for (var i = 1; i < buttons.Count; i++)
            {
                var gap = buttons[i].worldBound.yMin - buttons[i - 1].worldBound.yMax;
                Assert.GreaterOrEqual(gap, 8f - 0.5f, $"gap above {buttons[i].name}");
            }
        }

        private static void AssertHitTargets(VisualElement root)
        {
            var buttons = Buttons(root);
            Assert.IsNotEmpty(buttons);
            foreach (var button in buttons)
            {
                Assert.GreaterOrEqual(button.layout.width, 44f - 0.01f, $"{button.name} width");
                Assert.GreaterOrEqual(button.layout.height, 44f - 0.01f, $"{button.name} height");
            }
        }

        internal static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var colour);
            return colour;
        }
    }
}
