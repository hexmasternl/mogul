using System;
using System.Collections.Generic;
using System.IO;
using Mogul.Simulation.Achievements;
using NUnit.Framework;

namespace Mogul.Tests.Achievements
{
    /// <summary>The player profile file achievements.json (game-play-achievements task 2.1; design §5).</summary>
    public sealed class AchievementStoreTests
    {
        private string _directory;
        private List<string> _log;

        [SetUp]
        public void CreateDirectory()
        {
            _directory = Path.Combine(Path.GetTempPath(), "mogul-achievements-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
            _log = new List<string>();
        }

        [TearDown]
        public void DeleteDirectory()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        private AchievementStore Store() => new AchievementStore(_directory) { Log = _log.Add };

        private static readonly DateTime March3 = new DateTime(2027, 3, 3, 10, 15, 0, DateTimeKind.Utc);

        [Test]
        public void AnUnlockAndProgress_RoundTrip()
        {
            var data = new AchievementProfileData();
            data.For(AchievementCatalogue.FirstLiftId).UnlockedUtc = March3;
            data.For(AchievementCatalogue.Season10000Id).BestProgress = 4_120;
            Store().Save(data);

            var loaded = Store().Load();

            Assert.AreEqual(March3, loaded.Records[AchievementCatalogue.FirstLiftId].UnlockedUtc);
            Assert.AreEqual(DateTimeKind.Utc, loaded.Records[AchievementCatalogue.FirstLiftId].UnlockedUtc.Value.Kind);
            Assert.IsNull(loaded.Records[AchievementCatalogue.Season10000Id].UnlockedUtc);
            Assert.AreEqual(4_120, loaded.Records[AchievementCatalogue.Season10000Id].BestProgress);
            Assert.IsFalse(File.Exists(Path.Combine(_directory, AchievementStore.FileName + ".tmp")), "the temp file replaced the real one");
            StringAssert.Contains("\"formatVersion\": 1", File.ReadAllText(Store().FilePath));
            CollectionAssert.IsEmpty(_log);
        }

        [Test]
        public void TheFile_LivesNextToTheSettings()
        {
            Assert.AreEqual(Path.Combine(_directory, "achievements.json"), Store().FilePath);
            Assert.AreEqual(Path.GetDirectoryName(new Mogul.UI.Settings.SettingsStore(_directory).FilePath), Path.GetDirectoryName(Store().FilePath));
        }

        [Test]
        public void AMissingFile_ReadsAsEmpty()
        {
            CollectionAssert.IsEmpty(Store().Load().Records);
            CollectionAssert.IsEmpty(_log);
        }

        [Test]
        public void AnUnreadableFile_ReadsAsEmpty()
        {
            File.WriteAllText(Store().FilePath, "{ \"formatVersion\": 1, \"achievements\": {} }");
            using (new FileStream(Store().FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                CollectionAssert.IsEmpty(Store().Load().Records);
            }

            Assert.AreEqual(1, _log.Count, "reported");
            Assert.IsFalse(File.Exists(Store().BadFilePath), "an unreadable file is not damaged");
        }

        [TestCase("{ this is not json")]
        [TestCase("[1, 2, 3]")]
        [TestCase("{ \"achievements\": { \"first-lift\": 7 } }")]
        [TestCase("{ \"achievements\": { \"first-lift\": { \"unlockedUtc\": \"yesterday\" } } }")]
        public void AMalformedFile_ReadsAsEmpty_AndIsKeptAsBad(string content)
        {
            File.WriteAllText(Store().FilePath, content);

            CollectionAssert.IsEmpty(Store().Load().Records);

            Assert.AreEqual(content, File.ReadAllText(Store().BadFilePath));
            Assert.AreEqual(1, _log.Count, "reported");
        }

        [Test]
        public void AMalformedFile_IsReplacedByTheNextWrite_WithTheBadCopyKept()
        {
            File.WriteAllText(Store().FilePath, "{ broken");
            var data = Store().Load();
            data.For(AchievementCatalogue.FirstLiftId).UnlockedUtc = March3;
            Store().Save(data);

            Assert.AreEqual("{ broken", File.ReadAllText(Store().BadFilePath));
            Assert.AreEqual(March3, Store().Load().Records[AchievementCatalogue.FirstLiftId].UnlockedUtc);
        }

        [Test]
        public void AnUnknownId_SurvivesARewrite()
        {
            File.WriteAllText(Store().FilePath,
                "{ \"formatVersion\": 1, \"achievements\": { \"future-feat\": { \"unlockedUtc\": \"2027-01-02T03:04:05Z\", \"bestProgress\": 3 } } }");
            var data = Store().Load();
            data.For(AchievementCatalogue.FirstLiftId).UnlockedUtc = March3;
            Store().Save(data);

            var loaded = Store().Load();
            Assert.AreEqual(new DateTime(2027, 1, 2, 3, 4, 5, DateTimeKind.Utc), loaded.Records["future-feat"].UnlockedUtc);
            Assert.AreEqual(3, loaded.Records["future-feat"].BestProgress);
            Assert.AreEqual(March3, loaded.Records[AchievementCatalogue.FirstLiftId].UnlockedUtc);
        }

        [Test]
        public void NoAchievementsSection_ReadsAsEmpty_WithoutABadCopy()
        {
            File.WriteAllText(Store().FilePath, "{ \"formatVersion\": 1 }");
            CollectionAssert.IsEmpty(Store().Load().Records);
            Assert.IsFalse(File.Exists(Store().BadFilePath));
        }
    }
}
