using Mogul.Simulation.Achievements;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Maintenance;
using Mogul.UI.Hud;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Achievements
{
    /// <summary>Debug cheats and sandbox games are not eligible (game-play-achievements task 3.3; achievements "Eligibility").</summary>
    public sealed class AchievementEligibilityTests
    {
        [Test]
        public void ADebugMoneyTap_MakesTheGameIneligible_AndNothingUnlocksAfterwards()
        {
            var session = MaintenanceTestWorld.Session();
            var profile = AchievementSystemTests.MemoryProfile();
            session.Achievements.Attach(profile);
            var hud = new HudSession(() => session);
            var balance = session.BalanceTaler;

            hud.AddToBalance(500_000); // the +Tl 500,000 button of the HUD debug panel

            Assert.AreEqual(balance + 500_000, session.BalanceTaler, "the cheat still works");
            Assert.IsFalse(session.AchievementsEnabled);
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            Assert.IsFalse(profile.IsUnlocked(AchievementCatalogue.FirstLiftId));
        }

        [Test]
        public void ADebugMoneyTakeAway_AlsoCounts()
        {
            var session = MaintenanceTestWorld.Session();
            new HudSession(() => session).AddToBalance(-500_000);
            Assert.IsFalse(session.AchievementsEnabled);
        }

        [Test]
        public void TheDebugCheat_StaysAfterSavingAndLoading()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = GameSession.FromMap(field.Clone(), new MapCover());
            new HudSession(() => session).AddToBalance(500_000);

            var loaded = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), field, new MapCover());

            Assert.IsFalse(loaded.AchievementsEnabled);
        }

        [Test]
        public void AnIneligibleGame_RaisesNoBestProgress()
        {
            var session = MaintenanceTestWorld.Session();
            var profile = AchievementSystemTests.MemoryProfile();
            session.DisableAchievements(); // as the new-game setup does for a sandbox game
            session.Achievements.Attach(profile);

            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(800f, 400f), 400f);

            Assert.AreEqual(0, profile.BestProgress(AchievementCatalogue.Lifts10Id));
            Assert.AreEqual(0, profile.UnlockedCount);
        }

        [Test]
        public void ASandboxGame_DoesNotUnlockTheFirstLift()
        {
            var session = MaintenanceTestWorld.Session();
            session.DisableAchievements(); // the sandbox switch of the new-game setup (game-play-new-game-setup)
            var profile = AchievementSystemTests.MemoryProfile();
            session.Achievements.Attach(profile);

            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);

            Assert.IsFalse(profile.IsUnlocked(AchievementCatalogue.FirstLiftId));
        }

        [Test]
        public void OnceOff_EligibilityNeverComesBack()
        {
            var session = MaintenanceTestWorld.Session();
            session.DisableAchievements();
            session.DisableAchievements();
            Assert.IsFalse(session.AchievementsEnabled);
        }
    }
}
