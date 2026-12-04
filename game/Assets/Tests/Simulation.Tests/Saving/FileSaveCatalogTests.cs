using System;
using System.IO;
using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.UI.Shell;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>The main menu's view of the save folder (game-save-game task 4.1, design §9).</summary>
    public sealed class FileSaveCatalogTests
    {
        private string _folder;

        [SetUp]
        public void CreateFolder()
        {
            _folder = Path.Combine(Path.GetTempPath(), "mogul-catalog-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void DeleteFolder()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        private void WriteSave(string slug, string name, string savedAtUtc)
        {
            var header = new SaveHeader { Name = name, Slug = slug, GameVersion = "0.1.0", SavedAtUtc = savedAtUtc, MapId = "base-map" };
            File.WriteAllBytes(SavePaths.FileFor(_folder, slug), SaveFormat.Encode(header, new SaveSnapshot(), SaveFormat.Deflate));
        }

        [Test]
        public void AnEmptyFolder_HasNoSave()
        {
            var catalog = new FileSaveCatalog(_folder);
            Assert.IsFalse(catalog.HasAnySave);
            Assert.IsEmpty(catalog.Slugs);
            Assert.IsNull(catalog.Latest);
        }

        [Test]
        public void AMissingFolder_HasNoSave()
        {
            Assert.IsFalse(new FileSaveCatalog(Path.Combine(_folder, "never-made")).HasAnySave);
        }

        [Test]
        public void AStrayNotesFile_IsSkipped()
        {
            File.WriteAllText(Path.Combine(_folder, "notes.mgl"), "my plans for the resort");
            var catalog = new FileSaveCatalog(_folder);
            Assert.IsFalse(catalog.HasAnySave, "a file that is not a readable save does not count");

            WriteSave("alpenrose", "Alpenrose", "2026-12-01T09:00:00Z");
            catalog.Refresh();
            Assert.IsTrue(catalog.HasAnySave);
            CollectionAssert.AreEquivalent(new[] { "alpenrose" }, catalog.Slugs);
        }

        [Test]
        public void TwoSaves_TheMostRecentIsLatest_AndBothSlugsAreTaken()
        {
            WriteSave("alpenrose", "Alpenrose", "2026-12-01T09:00:00Z");
            WriteSave("snow-valley", "Snow Valley", "2026-12-03T18:30:00Z");
            var catalog = new FileSaveCatalog(_folder);
            Assert.IsTrue(catalog.HasAnySave);
            CollectionAssert.AreEquivalent(new[] { "alpenrose", "snow-valley" }, catalog.Slugs);
            Assert.AreEqual("snow-valley", catalog.Latest.Slug);
            Assert.AreEqual("Snow Valley", catalog.Latest.Name);
            Assert.AreEqual(SavePaths.FileFor(_folder, "snow-valley"), catalog.Latest.Path);
            Assert.AreEqual(SaveFormat.Current, catalog.Latest.FormatVersion);
            Assert.AreEqual("0.1.0", catalog.Latest.GameVersion);
            Assert.AreEqual(new DateTime(2026, 12, 3, 18, 30, 0, DateTimeKind.Utc), catalog.Latest.SavedAtUtc);
        }

        [Test]
        public void BackupsAndTempFiles_AreNotSaves()
        {
            WriteSave("alpenrose", "Alpenrose", "2026-12-01T09:00:00Z");
            File.Copy(SavePaths.FileFor(_folder, "alpenrose"), SavePaths.BackupFor(_folder, "old"));
            File.Copy(SavePaths.FileFor(_folder, "alpenrose"), SavePaths.TempFor(_folder, "half"));
            CollectionAssert.AreEquivalent(new[] { "alpenrose" }, new FileSaveCatalog(_folder).Slugs);
        }

        [Test]
        public void ADamagedBody_StillLists_BecauseOnlyTheHeaderIsRead()
        {
            // Continue then finds the damage and falls back to the backup (task 4.2).
            WriteSave("alpenrose", "Alpenrose", "2026-12-01T09:00:00Z");
            var path = SavePaths.FileFor(_folder, "alpenrose");
            var bytes = File.ReadAllBytes(path);
            bytes[bytes.Length - 3] ^= 0xff;
            File.WriteAllBytes(path, bytes);
            Assert.IsTrue(new FileSaveCatalog(_folder).HasAnySave);
        }

        [Test]
        public void Refresh_SeesNewAndRemovedSaves()
        {
            var catalog = new FileSaveCatalog(_folder);
            WriteSave("alpenrose", "Alpenrose", "2026-12-01T09:00:00Z");
            Assert.IsFalse(catalog.HasAnySave, "until refreshed");
            catalog.Refresh();
            Assert.IsTrue(catalog.HasAnySave);
            File.Delete(SavePaths.FileFor(_folder, "alpenrose"));
            catalog.Refresh();
            Assert.IsFalse(catalog.HasAnySave);
        }

        [Test]
        public void TheGame_UsesTheFileCatalog_ByDefault()
        {
            Assert.IsInstanceOf<FileSaveCatalog>(AppRootOptions.Default().SaveCatalog);
            Assert.IsFalse(Enumerable.Any(new EmptySaveCatalog().Slugs));
        }
    }
}
