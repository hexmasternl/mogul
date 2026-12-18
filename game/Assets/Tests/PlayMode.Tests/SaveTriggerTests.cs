using System.Collections;
using System.IO;
using Mogul.Simulation.Saving;
using Mogul.UI.Build;
using Mogul.UI.Saving;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>When saving happens (game-save-game task 3.3, design §7): Home ▸ Main menu (game-ui-hud-updates), quitting and the autosave.</summary>
    public sealed class SaveTriggerTests : SaveFixture
    {
        [UnityTest]
        public IEnumerator MainMenu_SavesBeforeTheMainMenuAppears([Values(false, true)] bool touch)
        {
            yield return NewGame();
            var file = MainFile;
            Assert.IsFalse(File.Exists(file));

            yield return ClickMainMenu(touch);
            Assert.IsTrue(GameUi.IsLeaving);
            if (Service.IsSaving)
            {
                Assert.AreEqual(SavedTexts.Saving, GameUi.Message.PrimaryButton.text, "the dialog says Saving…");
                Assert.IsFalse(GameUi.Message.PrimaryButton.enabledInHierarchy, "and cannot be pressed again");
                Assert.IsFalse(GameUi.HomeButton.enabledInHierarchy, "nor can Home");
            }

            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null, "the main menu", 1200);
            Assert.IsTrue(File.Exists(file), "the resort was saved before the main menu appeared");
            Assert.AreEqual(SaveReason.LeaveToMenu, LastReason);
        }

        private static SaveReason? LastReason { get; set; }

        [SetUp]
        public void ListenForSaves()
        {
            LastReason = null;
            SaveHub.Completed += Record;
        }

        [TearDown]
        public void StopListening() => SaveHub.Completed -= Record;

        private static void Record(SaveResult result) => LastReason = result.Reason;

        [UnityTest]
        public IEnumerator MainMenu_WhenSavingFails_AsksBeforeLeaving()
        {
            yield return NewGame();
            Service.Directory = UnwritableFolder();
            yield return ClickMainMenu();
            yield return WaitSeconds(() => GameUi.Message.IsOpen && !GameUi.Message.IsBusy, "the Leave without saving? question");
            Assert.AreEqual(SavedTexts.LeaveWithoutSavingTitle, GameUi.Message.Title.text);
            Assert.AreEqual(SavedTexts.LeaveAnyway, GameUi.Message.PrimaryButton.text);
            Assert.IsTrue(GameUi.HomeButton.enabledInHierarchy, "the HUD works again");

            yield return null;
            Click(GameUi.Message.SecondaryButton); // Stay
            yield return null;
            Assert.IsFalse(GameUi.Message.IsOpen);
            Assert.AreEqual(SceneNavigator.GameScene, SceneManager.GetActiveScene().name, "Stay keeps playing");
            Assert.IsFalse(GameUi.IsLeaving);
        }

        [UnityTest]
        public IEnumerator TheAutosave_RunsAfterItsInterval_Silently()
        {
            yield return NewGame();
            Assert.AreEqual(300f, Mogul.Presentation.Saving.SaveService.DefaultAutosaveSeconds, "every five minutes");
            Service.AutosaveSeconds = 0.3f;
            yield return WaitSeconds(() => Service.WritesCompleted > 0, "the autosave");
            Assert.AreEqual(SaveReason.Autosave, LastReason);
            Assert.IsTrue(File.Exists(MainFile));
            Assert.AreNotEqual(SavedTexts.SavedTitle, GameUi.Hud.Notifications.Latest?.Title, "a successful autosave shows nothing");
        }

        [UnityTest]
        public IEnumerator APreview_PostponesTheAutosave_UntilItEnds()
        {
            yield return NewGame();
            var tool = new FakePlayTool();
            GameUi.Session.Tools.Register(BuildCategory.Lifts, tool);
            Assert.IsTrue(GameUi.Session.Tools.Start(BuildCategory.Lifts));
            Assert.IsTrue(SaveHub.PreviewActive);

            Service.AutosaveSeconds = 0.2f;
            yield return WaitSeconds(() => Service.AutosaveWaiting, "the autosave to fall due");
            yield return Frames(30);
            Assert.AreEqual(0, Service.WritesCompleted, "no autosave while the preview is shown");

            tool.End(); // cancel the placement
            Assert.IsFalse(SaveHub.PreviewActive);
            yield return WaitSeconds(() => Service.WritesCompleted > 0, "the autosave after the cancel");
            Assert.AreEqual(SaveReason.Autosave, LastReason);
        }

        [UnityTest]
        public IEnumerator Quitting_SavesFirst_ThenQuits()
        {
            yield return NewGame();
            Assert.IsFalse(GameUi.WantsToQuit(), "the first request saves first");
            yield return WaitSeconds(() => Platform.QuitCalls > 0, "the quit after the save");
            Assert.AreEqual(1, Platform.QuitCalls);
            Assert.IsTrue(File.Exists(MainFile));
            Assert.AreEqual(SaveReason.Quit, LastReason);
            Assert.IsTrue(GameUi.WantsToQuit(), "the platform's second request goes through");
        }

        [UnityTest]
        public IEnumerator Quitting_WhenSavingFails_AsksQuitWithoutSaving([Values(false, true)] bool touch)
        {
            yield return NewGame();
            Service.Directory = UnwritableFolder();
            Assert.IsFalse(GameUi.WantsToQuit());
            yield return WaitSeconds(() => GameUi.Message.IsOpen, "the Quit without saving? question");
            Assert.AreEqual(SavedTexts.QuitWithoutSavingTitle, GameUi.Message.Title.text);
            Assert.AreEqual(0, Platform.QuitCalls, "nothing closes without the player's answer");
            Assert.IsFalse(GameUi.WantsToQuit(), "asking again while the question is open does nothing");

            yield return null;
            Click(GameUi.Message.SecondaryButton, touch); // Cancel
            yield return null;
            Assert.IsFalse(GameUi.Message.IsOpen);
            Assert.AreEqual(0, Platform.QuitCalls, "Cancel keeps the game open");

            Assert.IsFalse(GameUi.WantsToQuit());
            yield return WaitSeconds(() => GameUi.Message.IsOpen, "the question again");
            yield return null;
            Click(GameUi.Message.PrimaryButton, touch); // Quit
            yield return null;
            Assert.AreEqual(1, Platform.QuitCalls, "Quit closes the game");
        }
    }
}
