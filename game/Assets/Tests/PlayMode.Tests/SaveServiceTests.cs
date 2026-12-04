using System;
using System.Collections;
using System.IO;
using Mogul.Presentation.Saving;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Views;
using Mogul.UI.Saving;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>The save service (game-save-game task 3.2, design §6) in the real Game scene.</summary>
    public sealed class SaveServiceTests : MogulUiFixture
    {
        private static SaveService Service => SaveService.Current;

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene
                                       && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }
                                       && GameUi != null && GameUi.Hud != null
                                       && SimulationRunner.Current != null && SimulationRunner.Current.Session != null
                                       && Service != null, "Game scene with the save service");
            yield return null;
        }

        private IEnumerator SaveAndWait(SaveReason reason = SaveReason.Manual)
        {
            Service.Save(reason);
            yield return WaitForSaves();
            yield return null;
        }

        /// <summary>Waits up to 20 s of real time: the first save also warms up the encoder.</summary>
        private static IEnumerator WaitForSaves()
        {
            var until = Time.realtimeSinceStartup + 20f;
            while (Service.IsSaving && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            Assert.IsFalse(Service.IsSaving, "the save finished within 20 s");
        }

        /// <summary>Moves the game on by whole steps (the scene's speed control may be paused).</summary>
        private static void PlayOn(double gameSeconds = 5.0) => SimulationRunner.Current.Session.Advance(gameSeconds);

        private string MainFile => SavePaths.FileFor(SavesDirectory, SimulationRunner.Current.Session.Resort.Slug);

        private string BackupFile => SavePaths.BackupFor(SavesDirectory, SimulationRunner.Current.Session.Resort.Slug);

        [UnityTest]
        public IEnumerator TheGameScene_HasTheSaveService_WiredToTheRunnerAndCamera()
        {
            yield return NewGame();
            Assert.AreSame(SimulationRunner.Current, Service.Runner);
            Assert.IsNotNull(Service.Rig, "the camera view is saved");
            Assert.AreSame(Service, SaveHub.Handler, "the UI reaches it through the hub");
            Assert.AreEqual(SavesDirectory, Service.Directory, "tests never write to the player's folder");
        }

        [UnityTest]
        public IEnumerator TwoSaves_LeaveTheSave_AndThePreviousOneAsBackup()
        {
            yield return NewGame();
            yield return SaveAndWait();
            Assert.IsTrue(Service.LastResult.Value.Succeeded, Service.LastResult.Value.Error);
            Assert.IsTrue(File.Exists(MainFile));
            Assert.IsFalse(File.Exists(BackupFile), "no backup after the first save");
            var first = SaveFormat.ReadHeader(File.ReadAllBytes(MainFile)).GameTime;

            PlayOn();
            yield return SaveAndWait();
            Assert.IsTrue(File.Exists(MainFile));
            Assert.IsTrue(File.Exists(BackupFile), ".mgl.bak after the second save");
            Assert.AreEqual(first, SaveFormat.ReadHeader(File.ReadAllBytes(BackupFile)).GameTime, "the backup is the previous save");
            Assert.Greater(SaveFormat.ReadHeader(File.ReadAllBytes(MainFile)).GameTime, first);
            Assert.IsFalse(File.Exists(SavePaths.TempFor(SavesDirectory, SimulationRunner.Current.Session.Resort.Slug)), "no temp file left");

            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(MainFile));
            Assert.AreEqual(SimulationRunner.Current.Session.Resort.Name, header.Name);
            Assert.AreEqual(Application.version, header.GameVersion);
            Assert.IsTrue(snapshot.View.HasView, "the camera view is in the save");
            Assert.IsNotEmpty(snapshot.Map.Id);
            Assert.AreNotEqual(0u, snapshot.Map.HeightsCrc);
        }

        [UnityTest]
        public IEnumerator AManualSave_ShowsGameSaved()
        {
            yield return NewGame();
            yield return SaveAndWait();
            Assert.AreEqual(SavedTexts.SavedTitle, GameUi.Hud.Notifications.Shown?.Title);
            Assert.AreEqual(NotificationSeverity.Info, GameUi.Hud.Notifications.Shown.Severity);
        }

        [UnityTest]
        public IEnumerator AnUnwritableFolder_GivesAWarning_AndPlayContinues()
        {
            yield return NewGame();
            var blocker = Path.Combine(SettingsDirectory, "not-a-folder");
            File.WriteAllText(blocker, "a file where the save folder should be");
            Service.Directory = blocker;
            yield return SaveAndWait(SaveReason.Autosave);

            Assert.IsFalse(Service.LastResult.Value.Succeeded);
            Assert.AreEqual(SavedTexts.FailedTitle, GameUi.Hud.Notifications.Shown?.Title, "even an autosave reports a failure");
            Assert.AreEqual(NotificationSeverity.Warning, GameUi.Hud.Notifications.Shown.Severity);
            Assert.IsNotNull(SimulationRunner.Current.Session, "the game is still there");
            var steps = SimulationRunner.Current.Session.Clock.Steps;
            PlayOn();
            yield return null;
            Assert.Greater(SimulationRunner.Current.Session.Clock.Steps, steps, "the game runs on");
            Assert.IsTrue(SimulationRunner.Current.enabled);
        }

        [UnityTest]
        public IEnumerator ThreeQuickRequests_GiveAtMostTwoWrites()
        {
            yield return NewGame();
            var results = 0;
            Service.Save(SaveReason.Manual, _ => results++);
            Service.Save(SaveReason.Autosave, _ => results++);
            Service.Save(SaveReason.Manual, _ => results++);
            yield return WaitForSaves();
            Assert.LessOrEqual(Service.WritesCompleted, 2);
            Assert.GreaterOrEqual(Service.WritesCompleted, 1);
            Assert.AreEqual(3, results, "every request hears back");
        }

        [UnityTest]
        public IEnumerator AWriterStoppedAfterTheTempFile_LeavesTheOldSaveLoadable()
        {
            yield return NewGame();
            yield return SaveAndWait();
            var before = File.ReadAllBytes(MainFile);

            Service.AfterTempWritten = _ => throw new IOException("killed");
            PlayOn();
            yield return SaveAndWait();
            Assert.IsFalse(Service.LastResult.Value.Succeeded);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(MainFile), "the save on disk is untouched");
            Assert.DoesNotThrow(() => SaveFormat.Decode(File.ReadAllBytes(MainFile)));

            Service.AfterTempWritten = null;
            yield return SaveAndWait();
            Assert.IsTrue(Service.LastResult.Value.Succeeded, "the next save replaces the stale temp file");
            Assert.IsFalse(File.Exists(SavePaths.TempFor(SavesDirectory, SimulationRunner.Current.Session.Resort.Slug)));
        }
    }
}
