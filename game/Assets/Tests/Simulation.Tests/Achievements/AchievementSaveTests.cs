using System.IO;
using Mogul.Simulation.Achievements;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Maintenance;
using Mogul.Tests.Saving;
using NUnit.Framework;
using Newtonsoft.Json.Linq;
using Unity.Mathematics;

namespace Mogul.Tests.Achievements
{
    /// <summary>Saving the achievement eligibility and counters in format 48 (game-play-achievements task 3.2; design §6).</summary>
    public sealed class AchievementSaveTests
    {
        private static GameSession RoundTrip(GameSession session, Mogul.Simulation.Terrain.HeightField field) =>
            GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), field, new MapCover());

        private static GameSession NewGame(out Mogul.Simulation.Terrain.HeightField field)
        {
            field = MaintenanceTestWorld.ValleyAndSlope();
            var session = GameSession.FromMap(field.Clone(), new MapCover());
            session.InPlayArea = _ => true;
            return session;
        }

        [Test]
        public void ANewGame_IsEligible()
        {
            Assert.IsTrue(NewGame(out _).AchievementsEnabled);
        }

        [Test]
        public void AnIneligibleGame_StaysIneligible_AfterARoundTrip_WithItsCounters()
        {
            var session = NewGame(out var field);
            session.DisableAchievements();
            session.AchievementCounters.SeasonBreakdowns = 2;
            session.AchievementCounters.LoansRepaid = 1;
            session.AchievementCounters.Rescues = 9;

            var loaded = RoundTrip(session, field);

            Assert.IsFalse(loaded.AchievementsEnabled);
            Assert.AreEqual(2, loaded.AchievementCounters.SeasonBreakdowns);
            Assert.AreEqual(1, loaded.AchievementCounters.LoansRepaid);
            Assert.AreEqual(9, loaded.AchievementCounters.Rescues);
        }

        [Test]
        public void AnIneligibleLoadedGame_UnlocksNothing()
        {
            var session = NewGame(out var field);
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            session.DisableAchievements();

            var loaded = RoundTrip(session, field);
            var profile = AchievementSystemTests.MemoryProfile();
            loaded.Achievements.Attach(profile);

            Assert.IsFalse(profile.IsUnlocked(AchievementCatalogue.FirstLiftId));
            Assert.AreEqual(0, loaded.Achievements.Evaluations);
        }

        [Test]
        public void ASaveWithoutAchievements_LoadsEligible()
        {
            var session = NewGame(out var field);
            var body = JObject.Parse(SaveFormat.ToJson(session.Capture()));
            body.Remove("Achievements");
            var migrated = Migrations.Run(body, 47); // a format 47 body: the achievements came in 48
            Assert.AreEqual(true, (bool)migrated["Achievements"]["Enabled"]);

            var loaded = GameSession.Restore(SaveFormat.FromJson(migrated.ToString()), field, new MapCover());
            Assert.IsTrue(loaded.AchievementsEnabled);
            Assert.AreEqual(0, loaded.AchievementCounters.Rescues);
        }

        [Test]
        public void TheVersion47Fixture_LoadsEligible()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v47.mgl")));
            Assert.AreEqual(47, header.FormatVersion);
            Assert.IsTrue(snapshot.Achievements.Enabled);

            var loaded = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.IsTrue(loaded.AchievementsEnabled);
        }

        [Test]
        public void TheVersion48Fixture_IsAnIneligibleGame()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v48.mgl")));
            Assert.AreEqual(48, header.FormatVersion);
            var loaded = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.IsFalse(loaded.AchievementsEnabled);
            Assert.AreEqual(7, loaded.AchievementCounters.Rescues);
        }
    }
}
