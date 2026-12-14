using System.Collections;
using System.IO;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.UI.Saving;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The Home button and its leave dialog (game-ui-hud-updates 3.5; game-hud "Home button asks before leaving",
    /// "Answering the leave dialog"): round with a home icon and a 44 px hit target, hover opens nothing, a tap pauses
    /// and asks "Return to the main menu?"; Main menu saves and leaves, Cancel, Escape or a tap outside close it and
    /// return to the previous speed, and Stay after a failed save does too.
    /// </summary>
    public sealed class HomeButtonTests : SaveFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static Button Home => GameUi.HomeButton;

        private static MessagePanel Message => GameUi.Message;

        private static IEnumerator OpenTheDialog(bool touch)
        {
            Click(Home, touch);
            yield return null;
            yield return null;
            Assert.IsTrue(Message.IsOpen, "Home opens the dialog");
        }

        [UnityTest]
        public IEnumerator Home_IsRound_WithAHomeIcon_AndAHitTargetOfAtLeast44()
        {
            yield return NewGame();
            UseScreenSize(1920, 1080);
            yield return Frames(3);
            var box = Home.worldBound;
            Assert.GreaterOrEqual(box.width, 44f, "hit target width");
            Assert.GreaterOrEqual(box.height, 44f, "hit target height");
            Assert.AreEqual(box.width / 2f, Home.resolvedStyle.borderTopLeftRadius, 0.5f, "round");
            Assert.IsNotNull(Home.Q(className: "hud-icon--home"), "a home icon");
            Assert.AreEqual("Main menu", Home.tooltip);
        }

        [UnityTest]
        public IEnumerator Hover_OpensNothing()
        {
            yield return NewGame();
            yield return Frames(2);
            using (var move = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseMove, mousePosition = Home.worldBound.center }))
            {
                Home.panel.visualTree.SendEvent(move);
            }

            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsFalse(Message.IsOpen, "no dialog on hover");
        }

        [UnityTest]
        public IEnumerator Tap_AsksWithTheSpecTexts_AndTheClockDoesNotAdvance([Values(false, true)] bool touch)
        {
            yield return NewGame();
            Game.Speed.Select(GameSpeed.Fastest);
            yield return Frames(2);
            yield return OpenTheDialog(touch);

            Assert.AreEqual(SavedTexts.HomeTitle, Message.Title.text);
            Assert.AreEqual("Return to the main menu?", Message.Title.text);
            Assert.AreEqual("Your resort will be saved.", Message.Text.text);
            Assert.AreEqual("Main menu", Message.PrimaryButton.text);
            Assert.AreEqual("Cancel", Message.SecondaryButton.text);
            Assert.GreaterOrEqual(Message.PrimaryButton.worldBound.height, 43.5f, "44 px less pixel snapping at the panel scale");
            Assert.GreaterOrEqual(Message.SecondaryButton.worldBound.width, 43.5f);
            Assert.AreEqual(GameSpeed.Paused, Game.Speed.Current, "the game is paused while asking");

            var clock = Game.Calendar.GameSeconds;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(clock, Game.Calendar.GameSeconds, "the game clock does not advance while the dialog is open");

            // Cancel: Fastest returns.
            Click(Message.SecondaryButton, touch);
            yield return null;
            Assert.IsFalse(Message.IsOpen);
            Assert.AreEqual(GameSpeed.Fastest, Game.Speed.Current);
        }

        [UnityTest]
        public IEnumerator Cancel_AtFast_ClosesSavesNothing_AndRunsAtFastAgain([Values(false, true)] bool touch)
        {
            yield return NewGame();
            var file = MainFile;
            Game.Speed.Select(GameSpeed.Fast);
            yield return OpenTheDialog(touch);
            Assert.AreEqual(GameSpeed.Paused, Game.Speed.Current);

            Click(Message.SecondaryButton, touch);
            yield return null;
            Assert.IsFalse(Message.IsOpen, "Cancel closes the dialog");
            Assert.AreEqual(GameSpeed.Fast, Game.Speed.Current, "back at Fast");
            Assert.IsFalse(GameUi.IsLeaving);
            Assert.IsFalse(Service.IsSaving, "nothing is saved by it");
            Assert.IsFalse(File.Exists(file), "no save file");
            Assert.AreEqual(SceneNavigator.GameScene, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator Escape_ClosesAndRestoresTheSpeed()
        {
            yield return NewGame();
            Game.Speed.Select(GameSpeed.Faster);
            yield return OpenTheDialog(false);
            using (var cancel = NavigationCancelEvent.GetPooled())
            {
                Message.Panel.SendEvent(cancel);
            }

            yield return null;
            Assert.IsFalse(Message.IsOpen, "Escape closes the dialog");
            Assert.AreEqual(GameSpeed.Faster, Game.Speed.Current);
        }

        [UnityTest]
        public IEnumerator TapOutside_ClosesAndRestoresTheSpeed([Values(false, true)] bool touch)
        {
            yield return NewGame();
            Game.Speed.Select(GameSpeed.Play);
            yield return OpenTheDialog(touch);
            MessagePanelTests.TapOutside(Message, touch);
            yield return null;
            Assert.IsFalse(Message.IsOpen, "a tap on the dimmed area closes the dialog");
            Assert.AreEqual(GameSpeed.Play, Game.Speed.Current);
        }

        [UnityTest]
        public IEnumerator PausedBeforeHome_StaysPausedAfterCancel()
        {
            yield return NewGame();
            Game.Speed.Select(GameSpeed.Paused);
            yield return OpenTheDialog(true);
            Click(Message.SecondaryButton, true);
            yield return null;
            Assert.AreEqual(GameSpeed.Paused, Game.Speed.Current);
        }

        [UnityTest]
        public IEnumerator MainMenu_SavesTheResort_ThenShowsTheMainMenu([Values(false, true)] bool touch)
        {
            yield return NewGame();
            var file = MainFile;
            Game.Speed.Select(GameSpeed.Fast);
            yield return OpenTheDialog(touch);
            Click(Message.PrimaryButton, touch);
            yield return null;
            Assert.IsTrue(GameUi == null || GameUi.IsLeaving, "Main menu leaves");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null, "the main menu", 3000);
            Assert.IsTrue(File.Exists(file), "the resort was saved before the main menu appeared");
        }

        [UnityTest]
        public IEnumerator FailedSave_ThenStay_KeepsPlaying_AtThePreviousSpeed()
        {
            yield return NewGame();
            Service.Directory = UnwritableFolder();
            Game.Speed.Select(GameSpeed.Fast);
            yield return OpenTheDialog(false);
            Click(Message.PrimaryButton);
            yield return WaitSeconds(() => Message.IsOpen && !Message.IsBusy && Message.Title.text == SavedTexts.LeaveWithoutSavingTitle,
                "the Leave without saving? question");
            Assert.AreEqual(GameSpeed.Paused, Game.Speed.Current, "still paused while asking");

            yield return null;
            Click(Message.SecondaryButton); // Stay
            yield return null;
            Assert.IsFalse(Message.IsOpen);
            Assert.AreEqual(SceneNavigator.GameScene, SceneManager.GetActiveScene().name, "Stay keeps playing");
            Assert.AreEqual(GameSpeed.Fast, Game.Speed.Current, "at the speed from before Home");
            Assert.IsTrue(Home.enabledInHierarchy, "Home works again");
        }
    }
}
