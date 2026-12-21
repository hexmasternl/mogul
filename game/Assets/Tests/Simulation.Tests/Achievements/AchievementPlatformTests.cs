using System;
using System.Collections.Generic;
using System.IO;
using Mogul.Simulation.Achievements;
using NUnit.Framework;

namespace Mogul.Tests.Achievements
{
    /// <summary>A platform that records its calls.</summary>
    public sealed class RecordingAchievementPlatform : IAchievementPlatform
    {
        public List<string> Calls { get; } = new List<string>();

        public void Unlock(string id) => Calls.Add("Unlock(" + id + ")");

        public void SetProgress(string id, int value, int target) => Calls.Add($"SetProgress({id}, {value}, {target})");
    }

    /// <summary>A platform whose every call throws.</summary>
    public sealed class ThrowingAchievementPlatform : IAchievementPlatform
    {
        public int Calls { get; private set; }

        public void Unlock(string id)
        {
            Calls++;
            throw new InvalidOperationException("the store is down");
        }

        public void SetProgress(string id, int value, int target)
        {
            Calls++;
            throw new InvalidOperationException("the store is down");
        }
    }

    /// <summary>The platform hook (game-play-achievements task 2.3; achievements "Platform interface").</summary>
    public sealed class AchievementPlatformTests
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

        private static readonly DateTime When = new DateTime(2027, 3, 3, 10, 0, 0, DateTimeKind.Utc);

        private AchievementProfile Profile(IAchievementPlatform platform) =>
            new AchievementProfile(new AchievementStore(_directory) { Log = _log.Add }, platform: platform, log: _log.Add);

        private static readonly string[] CountedProgressAtZero =
        {
            "SetProgress(lifts-10, 0, 10)", "SetProgress(slopes-20, 0, 20)", "SetProgress(daily-1000, 0, 1000)",
            "SetProgress(season-10000, 0, 10000)", "SetProgress(stars-5, 0, 5)", "SetProgress(reputation-90, 0, 90)",
            "SetProgress(balance-10m, 0, 10000000)", "SetProgress(rescues-100, 0, 100)", "SetProgress(seasons-5, 0, 5)",
            "SetProgress(lifts-25, 0, 25)",
        };

        [Test]
        public void AnUnlock_ReachesThePlatform()
        {
            var platform = new RecordingAchievementPlatform();
            var profile = Profile(platform);
            platform.Calls.Clear(); // the startup catch-up

            profile.Unlock(AchievementCatalogue.FirstGondolaId, When);

            CollectionAssert.AreEqual(new[] { "Unlock(first-gondola)" }, platform.Calls);
        }

        [Test]
        public void AProgressRise_ReachesThePlatform_AndAnUnchangedValueDoesNot()
        {
            var platform = new RecordingAchievementPlatform();
            var profile = Profile(platform);
            platform.Calls.Clear();

            profile.OfferProgress(AchievementCatalogue.Season10000Id, 4_120);
            profile.OfferProgress(AchievementCatalogue.Season10000Id, 3_000);

            CollectionAssert.AreEqual(new[] { "SetProgress(season-10000, 4120, 10000)" }, platform.Calls);
        }

        [Test]
        public void AtStartup_EveryUnlockAndEveryCountedProgress_IsPassedAgain()
        {
            var first = Profile(null);
            first.Unlock(AchievementCatalogue.FirstLiftId, When);
            first.Unlock(AchievementCatalogue.FirstGondolaId, When);
            first.Unlock(AchievementCatalogue.SummitId, When);
            first.OfferProgress(AchievementCatalogue.Season10000Id, 4_120);

            var platform = new RecordingAchievementPlatform();
            Profile(platform);

            var expected = new List<string> { "Unlock(first-lift)", "Unlock(first-gondola)", "Unlock(summit)" };
            foreach (var call in CountedProgressAtZero)
            {
                expected.Add(call == "SetProgress(season-10000, 0, 10000)" ? "SetProgress(season-10000, 4120, 10000)" : call);
            }

            CollectionAssert.AreEqual(expected, platform.Calls);
        }

        [Test]
        public void AFailingPlatform_DoesNotStopTheLocalUnlock()
        {
            var platform = new ThrowingAchievementPlatform();
            var profile = Profile(platform);
            Assert.Greater(platform.Calls, 0, "the startup catch-up was tried");
            _log.Clear();

            Assert.DoesNotThrow(() => profile.Unlock(AchievementCatalogue.FirstLiftId, When));
            Assert.DoesNotThrow(() => profile.OfferProgress(AchievementCatalogue.Rescues100Id, 5));

            Assert.IsTrue(profile.IsUnlocked(AchievementCatalogue.FirstLiftId));
            Assert.IsTrue(Profile(null).IsUnlocked(AchievementCatalogue.FirstLiftId), "stored locally");
            Assert.AreEqual(2, _log.Count, "each failure is logged");
            StringAssert.Contains("first-lift", _log[0]);
        }

        [Test]
        public void TheLocalPlatform_DoesNothing()
        {
            var local = new LocalAchievementPlatform();
            Assert.DoesNotThrow(() => local.Unlock(AchievementCatalogue.FirstLiftId));
            Assert.DoesNotThrow(() => local.SetProgress(AchievementCatalogue.Season10000Id, 1, 10_000));
            Assert.IsInstanceOf<LocalAchievementPlatform>(new AchievementProfile(null).Platform, "the default");
        }
    }
}
