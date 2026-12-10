using System;
using System.Collections;
using System.IO;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Views;
using Mogul.UI.Saving;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>Renaming the resort moves its save (game-save-game task 3.4, design §8).</summary>
    public sealed class SaveRenameTests : SaveFixture
    {
        [UnityTest]
        public IEnumerator Renaming_MovesTheSaveAndBackup_AndTheHeaderShowsTheNewName()
        {
            yield return NewGame();
            yield return SaveAndWait();
            PlayOn();
            yield return SaveAndWait();
            var oldSlug = Game.Resort.Slug;
            var oldFile = MainFile;
            var oldBackup = BackupFile;
            Assert.IsTrue(File.Exists(oldFile) && File.Exists(oldBackup));

            Assert.AreEqual(ResortRenameResult.Renamed, Game.Rename("Alpenrose", Array.Empty<string>()));
            yield return WaitForSaves();
            yield return null;

            Assert.AreNotEqual(oldSlug, Game.Resort.Slug);
            Assert.IsFalse(File.Exists(oldFile), "the old file moved");
            Assert.IsFalse(File.Exists(oldBackup), "with its backup");
            Assert.IsTrue(File.Exists(MainFile), "alpenrose.mgl");
            Assert.AreEqual("alpenrose.mgl", Path.GetFileName(MainFile));
            Assert.IsTrue(File.Exists(BackupFile), "the moved save is now the backup of the fresh one");
            Assert.AreEqual("Alpenrose", SaveFormat.ReadHeader(File.ReadAllBytes(MainFile)).Name, "the header shows the new name");
            Assert.AreEqual(1, Directory.GetFiles(SavesDirectory, "*.mgl").Length, "one save for the resort");
        }

        [UnityTest]
        public IEnumerator ANameOnlyChange_SavesTheNewNameInPlace()
        {
            yield return NewGame();
            Assert.AreEqual(ResortRenameResult.Renamed, Game.Rename("Alpenrose", Array.Empty<string>()));
            yield return WaitForSaves();
            yield return null;
            Assert.AreEqual(ResortRenameResult.Renamed, Game.Rename("ALPENROSE", Array.Empty<string>()));
            yield return WaitForSaves();
            yield return null;
            Assert.AreEqual("alpenrose", Game.Resort.Slug, "the slug stays");
            Assert.AreEqual("ALPENROSE", SaveFormat.ReadHeader(File.ReadAllBytes(MainFile)).Name);
        }

        [UnityTest]
        public IEnumerator AFailedMove_KeepsTheOldFiles_WarnsAndWritesTheNewSlugFresh()
        {
            yield return NewGame();
            yield return SaveAndWait();
            var oldFile = MainFile;
            var oldBytes = File.ReadAllBytes(oldFile);

            using (new FileStream(oldFile, FileMode.Open, FileAccess.Read, FileShare.None)) // held open: it cannot move
            {
                Assert.AreEqual(ResortRenameResult.Renamed, Game.Rename("Alpenrose", Array.Empty<string>()));
                yield return WaitForSaves();
                yield return null;
            }

            Assert.IsTrue(File.Exists(oldFile), "the old save stays");
            CollectionAssert.AreEqual(oldBytes, File.ReadAllBytes(oldFile));
            Assert.IsTrue(File.Exists(MainFile), "the new slug is written as a fresh file");
            Assert.AreEqual("Alpenrose", SaveFormat.ReadHeader(File.ReadAllBytes(MainFile)).Name);
            Assert.AreEqual(SavedTexts.FailedTitle, GameUi.Hud.Notifications.Latest?.Title, "a Warning says the rename failed");
            Assert.AreEqual(NotificationSeverity.Warning, GameUi.Hud.Notifications.Latest.Severity);
        }
    }
}
