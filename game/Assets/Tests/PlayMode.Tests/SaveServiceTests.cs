using System.Collections;
using System.IO;
using Mogul.Presentation.Session;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Views;
using Mogul.UI.Saving;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The save service (game-save-game task 3.2, design §6) in the real Game scene.</summary>
    public sealed class SaveServiceTests : SaveFixture
    {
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
            Assert.IsFalse(File.Exists(TempFile), "no temp file left");

            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(MainFile));
            Assert.AreEqual(Game.Resort.Name, header.Name);
            Assert.AreEqual(Application.version, header.GameVersion);
            Assert.IsTrue(snapshot.View.HasView, "the camera view is in the save");
            Assert.IsNotEmpty(snapshot.Map.Id);
            Assert.AreNotEqual(0u, snapshot.Map.HeightsCrc);
        }

        /// <summary>
        /// game-play-map-selection 2.3: a base-map game saves the catalogue id <c>base</c> and the same checksum as before
        /// the catalogue (the CRC32 of the committed BaseHeights.bytes).
        /// </summary>
        [UnityTest]
        public IEnumerator ABaseMapGame_SavesTheIdBase_AndTheUnchangedChecksum()
        {
            yield return NewGame();
            yield return SaveAndWait();
            Assert.IsTrue(Service.LastResult.Value.Succeeded, Service.LastResult.Value.Error);
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(MainFile));
            Assert.AreEqual("base", header.MapId);
            Assert.AreEqual("base", snapshot.Map.Id);
            Assert.AreEqual(0xd4e37402u, snapshot.Map.HeightsCrc, "the base map's checksum is unchanged");
            Assert.IsTrue(Service.TryRead(MainFile, out _, out var error), error);
        }

        [UnityTest]
        public IEnumerator AManualSave_ShowsGameSaved()
        {
            yield return NewGame();
            yield return SaveAndWait();
            Assert.AreEqual(SavedTexts.SavedTitle, GameUi.Hud.Notifications.Latest?.Title);
            Assert.AreEqual(NotificationSeverity.Info, GameUi.Hud.Notifications.Latest.Severity);
        }

        [UnityTest]
        public IEnumerator AnUnwritableFolder_GivesAWarning_AndPlayContinues()
        {
            yield return NewGame();
            Service.Directory = UnwritableFolder();
            yield return SaveAndWait(SaveReason.Autosave);

            Assert.IsFalse(Service.LastResult.Value.Succeeded);
            Assert.AreEqual(SavedTexts.FailedTitle, GameUi.Hud.Notifications.Latest?.Title, "even an autosave reports a failure");
            Assert.AreEqual(NotificationSeverity.Warning, GameUi.Hud.Notifications.Latest.Severity);
            var steps = Game.Clock.Steps;
            PlayOn();
            yield return null;
            Assert.Greater(Game.Clock.Steps, steps, "the game runs on");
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
            Assert.IsFalse(File.Exists(TempFile));
        }
    }
}
