using System.Collections;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// Keyboard and controller navigation. Arrow keys, Enter and Escape reach UI Toolkit as navigation
    /// events through the project-wide UI action map (UI/Navigate, UI/Submit, UI/Cancel); these tests send
    /// those events to the focused element, which is what the input layer does for a key press.
    /// </summary>
    public sealed class KeyboardNavigationTests : MogulUiFixture
    {
        private static VisualElement Focused => (VisualElement)Menu.Root.focusController.focusedElement;

        private static void Move(NavigationMoveEvent.Direction direction)
        {
            using var evt = NavigationMoveEvent.GetPooled(direction);
            Focused.SendEvent(evt);
        }

        private static void Submit()
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            Focused.SendEvent(evt);
        }

        private static void Cancel()
        {
            using var evt = NavigationCancelEvent.GetPooled();
            Focused.SendEvent(evt);
        }

        [UnityTest]
        public IEnumerator NewGameHasFocusOnOpen()
        {
            Boot();
            yield return LoadMainMenu();

            Assert.AreSame(Q("new-game"), Focused);
        }

        [UnityTest]
        public IEnumerator DownSkipsDisabledContinueThenEnterOpensSettingsAndEscapeCloses()
        {
            Boot();
            yield return LoadMainMenu();
            Q("new-game").Focus();
            yield return null;

            Move(NavigationMoveEvent.Direction.Down);
            yield return null;
            Assert.AreSame(Q("achievements"), Focused, "Continue is disabled, so Down skips it (to Achievements)");
            Move(NavigationMoveEvent.Direction.Down);
            yield return null;
            Assert.AreSame(Q("settings"), Focused);

            Submit();
            yield return null;
            Assert.IsTrue(Menu.SettingsPanel.IsOpen);

            Cancel();
            yield return null;
            Assert.IsFalse(Menu.SettingsPanel.IsOpen);
            Assert.AreSame(Q("settings"), Focused);
        }

        [UnityTest]
        public IEnumerator UpAndDownStopAtTheEnds()
        {
            Boot();
            yield return LoadMainMenu();
            Q("new-game").Focus();
            yield return null;

            Move(NavigationMoveEvent.Direction.Up);
            yield return null;
            Assert.AreSame(Q("new-game"), Focused);

            Move(NavigationMoveEvent.Direction.Down);
            Move(NavigationMoveEvent.Direction.Down);
            Move(NavigationMoveEvent.Direction.Down);
            yield return null;
            Assert.AreSame(Q("quit"), Focused);
        }

        [UnityTest]
        public IEnumerator EnterOnNewGameOpensTheNewGameScreen_AndEnterThereLoadsGame()
        {
            Boot();
            yield return LoadMainMenu();
            Q("new-game").Focus();
            yield return null;

            Submit();
            yield return null;
            Assert.IsTrue(Menu.NewGame.IsOpen, "Enter on New game opens the New game screen");
            Assert.AreSame(Menu.NewGame.Modes[0].Root, Focused, "the selected mode card (Career) has focus");
            Submit();
            yield return Frames(3);
            Assert.AreEqual(Mogul.UI.MainMenu.NewGameStep.Setup, Menu.NewGame.Step, "Enter is Next on the mode step");
            Assert.AreSame(Menu.NewGame.Maps.Selected.Root, Focused, "the selected map card has focus");
            Submit();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "Game scene");
        }
    }
}
