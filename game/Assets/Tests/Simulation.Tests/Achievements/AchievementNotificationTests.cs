using System.Linq;
using Mogul.Simulation.Achievements;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Views;
using Mogul.Tests.Maintenance;
using Mogul.UI.Hud;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Achievements
{
    /// <summary>The unlock notification in the HUD's notification history (game-play-achievements task 3.4; design §7).</summary>
    public sealed class AchievementNotificationTests
    {
        private static AchievementDefinition Lifts(string id, string name, int target) =>
            new AchievementDefinition(id, name, "Build " + target + " lifts.", AchievementMetric.Lifts, target);

        [Test]
        public void FirstLift_RaisesAchievementUnlocked_GrandOpening()
        {
            var session = MaintenanceTestWorld.Session();
            var history = new NotificationHistory(() => 0d);
            history.Listen(session.Achievements);
            session.Achievements.Attach(AchievementSystemTests.MemoryProfile());

            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);

            var n = history.Entries.Select(e => e.Notification).Single(x => x.Title.StartsWith("Achievement"));
            Assert.AreEqual("Achievement unlocked: Grand opening", n.Title);
            Assert.AreEqual("Build your first lift.", n.Message);
            Assert.AreEqual(NotificationSeverity.Info, n.Severity);
            Assert.IsNull(n.ActionId, "no action");
            Assert.IsNull(n.ActionLabel);
            Assert.AreEqual(session.Calendar.GameSeconds, n.RaisedAtGameTime, 1e-9);
            Assert.AreSame(n, history.Takeover, "the pill takes over with it");
        }

        [Test]
        public void ThreeUnlocks_RaiseThreeNotifications()
        {
            var catalogue = new[] { Lifts("a-1", "One", 1), Lifts("a-2", "Two", 2), Lifts("a-3", "Three", 3) };
            var system = new AchievementSystem(catalogue, new AchievementContext { Lifts = _ => 3 });
            var history = new NotificationHistory(() => 0d);
            history.Listen(system);

            system.Attach(new AchievementProfile(null, catalogue, log: _ => { }));

            CollectionAssert.AreEquivalent(new[] { "Achievement unlocked: One", "Achievement unlocked: Two", "Achievement unlocked: Three" },
                history.Entries.Select(e => e.Notification.Title).ToList());
        }

        [Test]
        public void MoreThanThreeUnlocks_RaiseOneNotification_ListingTheNames()
        {
            var catalogue = Enumerable.Range(1, 5).Select(i => Lifts("a-" + i, "Feat " + i, i)).ToArray();
            var system = new AchievementSystem(catalogue, new AchievementContext { Lifts = _ => 5 });
            var history = new NotificationHistory(() => 0d);
            history.Listen(system);

            system.Attach(new AchievementProfile(null, catalogue, log: _ => { })); // as after loading an older save

            Assert.AreEqual(1, history.Entries.Count);
            var n = history.Entries[0].Notification;
            Assert.AreEqual("5 achievements unlocked", n.Title);
            Assert.AreEqual("• Feat 1\n• Feat 2\n• Feat 3\n• Feat 4\n• Feat 5", n.Message);
            Assert.AreEqual(NotificationSeverity.Info, n.Severity);
        }

        [Test]
        public void NotificationsRaisedBeforeTheHudListens_ReachItWhenItConnects()
        {
            var catalogue = new[] { Lifts("a-1", "One", 1) };
            var system = new AchievementSystem(catalogue, new AchievementContext { Lifts = _ => 1 });
            system.Attach(new AchievementProfile(null, catalogue, log: _ => { }));

            var history = new NotificationHistory(() => 0d);
            history.Listen(system);

            Assert.AreEqual("Achievement unlocked: One", history.Latest.Title);
        }

        [Test]
        public void AnAlreadyUnlockedAchievement_IsNotAnnouncedAgain()
        {
            var catalogue = new[] { Lifts("a-1", "One", 1) };
            var profile = new AchievementProfile(null, catalogue, log: _ => { });
            new AchievementSystem(catalogue, new AchievementContext { Lifts = _ => 1 }).Attach(profile);

            var second = new AchievementSystem(catalogue, new AchievementContext { Lifts = _ => 1 });
            var history = new NotificationHistory(() => 0d);
            history.Listen(second);
            second.Attach(profile);

            CollectionAssert.IsEmpty(history.Entries);
        }
    }
}
