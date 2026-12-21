using System;
using System.IO;
using Mogul.Simulation.Achievements;
using NUnit.Framework;

namespace Mogul.Tests.Achievements
{
    /// <summary>The player profile service (game-play-achievements task 2.2; achievements "Unlocks are permanent", "Best progress is kept").</summary>
    public sealed class AchievementProfileTests
    {
        private string _directory;

        [SetUp]
        public void CreateDirectory()
        {
            _directory = Path.Combine(Path.GetTempPath(), "mogul-achievements-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void DeleteDirectory()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        private AchievementProfile Profile() => new AchievementProfile(new AchievementStore(_directory) { Log = null }) { Log = null };

        private static readonly DateTime First = new DateTime(2027, 3, 3, 10, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Later = new DateTime(2027, 4, 1, 9, 0, 0, DateTimeKind.Utc);

        [Test]
        public void Unlock_IsIdempotent_AndKeepsTheFirstDate()
        {
            var profile = Profile();
            Assert.IsFalse(profile.IsUnlocked(AchievementCatalogue.FirstLiftId));

            Assert.IsTrue(profile.Unlock(AchievementCatalogue.FirstLiftId, First));
            Assert.IsFalse(profile.Unlock(AchievementCatalogue.FirstLiftId, Later), "a second unlock changes nothing");

            Assert.IsTrue(profile.IsUnlocked(AchievementCatalogue.FirstLiftId));
            Assert.AreEqual(First, profile.UnlockedUtc(AchievementCatalogue.FirstLiftId));
            Assert.AreEqual(1, profile.UnlockedCount);
            Assert.AreEqual(1, profile.Writes, "only the first unlock is written");
        }

        [Test]
        public void AnUnlock_SurvivesARestart()
        {
            Profile().Unlock(AchievementCatalogue.FirstLiftId, First);

            var restarted = Profile();

            Assert.IsTrue(restarted.IsUnlocked(AchievementCatalogue.FirstLiftId));
            Assert.AreEqual(First, restarted.UnlockedUtc(AchievementCatalogue.FirstLiftId));
        }

        [Test]
        public void Progress_NeverDrops()
        {
            var profile = Profile();
            Assert.IsTrue(profile.OfferProgress(AchievementCatalogue.Season10000Id, 4_120));
            Assert.IsFalse(profile.OfferProgress(AchievementCatalogue.Season10000Id, 3_000), "a lower value in a later game");
            Assert.AreEqual(4_120, profile.BestProgress(AchievementCatalogue.Season10000Id));

            Assert.IsTrue(profile.OfferProgress(AchievementCatalogue.Season10000Id, 5_000));
            Assert.AreEqual(5_000, Profile().BestProgress(AchievementCatalogue.Season10000Id), "written");
        }

        [Test]
        public void Progress_IsCappedAtTheTarget()
        {
            var profile = Profile();
            Assert.IsTrue(profile.OfferProgress(AchievementCatalogue.Season10000Id, 25_000));
            Assert.AreEqual(10_000, profile.BestProgress(AchievementCatalogue.Season10000Id));
            Assert.IsFalse(profile.OfferProgress(AchievementCatalogue.Season10000Id, 30_000), "already at the target");
        }

        [Test]
        public void ABatch_WritesOnce()
        {
            var profile = Profile();
            var changes = 0;
            profile.Changed += () => changes++;
            using (profile.Batch())
            {
                profile.Unlock(AchievementCatalogue.FirstLiftId, First);
                profile.Unlock(AchievementCatalogue.FirstGondolaId, First);
                profile.OfferProgress(AchievementCatalogue.Rescues100Id, 12);
                Assert.AreEqual(0, profile.Writes, "nothing written inside the batch");
            }

            Assert.AreEqual(1, profile.Writes);
            Assert.AreEqual(1, changes);
            Assert.AreEqual(2, Profile().UnlockedCount);
        }

        [Test]
        public void UnknownIds_DoNotCount_ButAreKept()
        {
            File.WriteAllText(Path.Combine(_directory, AchievementStore.FileName),
                "{ \"formatVersion\": 1, \"achievements\": { \"future-feat\": { \"unlockedUtc\": \"2027-01-02T03:04:05Z\", \"bestProgress\": 0 } } }");
            var profile = Profile();
            Assert.AreEqual(0, profile.UnlockedCount);
            profile.Unlock(AchievementCatalogue.FirstLiftId, First);

            Assert.IsTrue(Profile().IsUnlocked("future-feat"));
        }

        [Test]
        public void AFailedWrite_KeepsTheUnlockForThisRun()
        {
            var blocker = Path.Combine(_directory, "not-a-directory");
            File.WriteAllText(blocker, "a file where the profile folder should be");
            string logged = null;
            var profile = new AchievementProfile(new AchievementStore(blocker) { Log = null }) { Log = m => logged = m };

            Assert.IsTrue(profile.Unlock(AchievementCatalogue.FirstLiftId, First));

            Assert.IsTrue(profile.IsUnlocked(AchievementCatalogue.FirstLiftId));
            Assert.IsNotNull(logged);
        }
    }
}
