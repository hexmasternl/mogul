using System;
using System.Linq;
using Mogul.Simulation.Achievements;
using Mogul.Tests.Hud;
using Mogul.UI.MainMenu;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Mogul.Tests.Achievements
{
    /// <summary>
    /// The Achievements panel built from the main menu's UXML, edit mode (game-play-achievements tasks 4.1, 4.2;
    /// achievements-panel spec). Layout, Escape, touch and the menu button run in play mode (AchievementsMenuTests).
    /// </summary>
    public sealed class AchievementsPanelTests
    {
        public const string MenuPath = "Assets/Mogul/UI/MainMenu/MainMenu.uxml";

        private static readonly DateTime March3 = new DateTime(2027, 3, 3, 12, 0, 0, DateTimeKind.Utc);

        internal static VisualElement Menu() => AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(MenuPath).Instantiate();

        private static (VisualElement Root, AchievementsPanel Panel, AchievementProfile Profile) Open(Action<AchievementProfile> prepare = null)
        {
            var root = Menu();
            var profile = AchievementSystemTests.MemoryProfile();
            prepare?.Invoke(profile);
            var panel = new AchievementsPanel(root, profile);
            panel.Open();
            return (root, panel, profile);
        }

        // ---- 4.1 the button and the panel ----

        [Test]
        public void TheMenu_HasAchievements_BetweenContinueAndSettings_StyledLikeTheOtherActions()
        {
            var actions = Menu().Q("actions").Children().OfType<Button>().Select(b => b.name).ToList();
            CollectionAssert.AreEqual(new[] { "new-game", "continue", "achievements", "settings", "quit" }, actions);
            var button = Menu().Q<Button>("achievements");
            Assert.IsTrue(button.ClassListContains("mogul-button") && button.ClassListContains("menu-action"));
            Assert.AreEqual("Achievements", button.Q<Label>("achievements-label").text);
            Assert.IsNotNull(button.Q<Label>("achievements-caption"), "a caption, so it is as tall as the other actions");
        }

        [Test]
        public void ThePanel_IsHiddenUntilOpened()
        {
            var root = Menu();
            var panel = new AchievementsPanel(root, AchievementSystemTests.MemoryProfile());
            Assert.IsFalse(panel.IsOpen);
            Assert.AreEqual(DisplayStyle.None, panel.Container.style.display.value);

            panel.Open();

            Assert.IsTrue(panel.IsOpen);
            Assert.AreEqual(DisplayStyle.Flex, panel.Container.style.display.value);
            Assert.AreEqual("Achievements", root.Q<Label>("achievements-title").text);
        }

        [Test]
        public void Back_ClosesThePanel()
        {
            var (_, panel, _) = Open();
            var closed = 0;
            panel.Closed += () => closed++;

            StaffPanelTests.Tap(panel.BackButton);

            Assert.IsFalse(panel.IsOpen);
            Assert.AreEqual(1, closed);
            Assert.AreEqual(DisplayStyle.None, panel.Container.style.display.value);
            Assert.AreEqual("Back", panel.BackButton.text);
        }

        [Test]
        public void TheCount_MatchesTheProfile()
        {
            var (_, panel, profile) = Open(p =>
            {
                foreach (var a in AchievementCatalogue.All.Take(7))
                {
                    p.Unlock(a.Id, March3);
                }
            });

            Assert.AreEqual(7, profile.UnlockedCount);
            Assert.AreEqual("7 / 24 unlocked", panel.CountLabel.text);
        }

        [Test]
        public void TheCount_FollowsAnUnlockWhileOpen()
        {
            var (_, panel, profile) = Open();
            Assert.AreEqual("0 / 24 unlocked", panel.CountLabel.text);

            profile.Unlock(AchievementCatalogue.FirstLiftId, March3);

            Assert.AreEqual("1 / 24 unlocked", panel.CountLabel.text);
            Assert.IsTrue(panel.RowOf(AchievementCatalogue.FirstLiftId).IsUnlocked);
        }

        [Test]
        public void TheList_HasOneRowPerAchievement_InCatalogueOrder()
        {
            var (_, panel, profile) = Open(p => p.Unlock(AchievementCatalogue.Lifts10Id, March3));

            var names = panel.List.contentContainer.Children().Select(c => c.name).ToList();
            CollectionAssert.AreEqual(AchievementCatalogue.All.Select(a => "achievement-" + a.Id).ToList(), names, "unlocked rows keep their place");
        }

        // ---- 4.2 row states ----

        private static string[] Texts(AchievementsPanel.Row row) =>
            row.Root.Query<Label>().ToList().Select(l => l.text).ToArray();

        [Test]
        public void AnUnlockedRow_ShowsItsNameAndTheDate_WithoutTheLock()
        {
            var (_, panel, _) = Open(p => p.Unlock(AchievementCatalogue.FirstLiftId, March3));
            var row = panel.RowOf(AchievementCatalogue.FirstLiftId);

            Assert.IsTrue(row.IsUnlocked);
            Assert.AreEqual("Grand opening", row.Name.text);
            Assert.AreEqual("Build your first lift.", row.Description.text);
            Assert.AreEqual(AchievementsPanel.UnlockedText, row.StateText.text);
            Assert.AreEqual(AchievementsPanel.DateText(March3), row.Detail.text);
            Assert.AreEqual("3 March 2027", AchievementsPanel.DateText(new DateTime(2027, 3, 3, 12, 0, 0, DateTimeKind.Local)));
            Assert.IsNull(row.LockIcon);
            Assert.IsFalse(row.Root.ClassListContains(AchievementsPanel.LockedClass));
            Assert.IsTrue(row.BadgeIcon.ClassListContains("achievement-badge__icon--first-lift"));
        }

        [Test]
        public void ALockedRow_ShowsTheLockIconAndLocked_WithoutABar()
        {
            var (_, panel, _) = Open();
            var row = panel.RowOf(AchievementCatalogue.FirstLiftId);

            Assert.IsFalse(row.IsUnlocked);
            Assert.AreEqual("Grand opening", row.Name.text, "a locked row that is not hidden shows its name");
            Assert.IsNotNull(row.LockIcon);
            Assert.IsTrue(row.LockIcon.ClassListContains("achievement-row__state-icon--lock"));
            Assert.AreEqual(AchievementsPanel.LockedText, row.StateText.text);
            Assert.IsNull(row.Detail, "no date and no progress");
            Assert.IsNull(row.BarFill);
            Assert.IsTrue(row.Root.ClassListContains(AchievementsPanel.LockedClass));
        }

        [Test]
        public void ACountedRow_ShowsTheBarAndBestOfTarget()
        {
            var (_, panel, _) = Open(p => p.OfferProgress(AchievementCatalogue.Season10000Id, 4_120));
            var row = panel.RowOf(AchievementCatalogue.Season10000Id);

            Assert.IsNotNull(row.LockIcon);
            Assert.AreEqual("4,120 / 10,000", row.Detail.text);
            Assert.AreEqual(0.412f, row.Progress, 0.0001f);
            Assert.AreEqual(Length.Percent(41.2f).value, row.BarFill.style.width.value.value, 0.01f);
            Assert.AreEqual(LengthUnit.Percent, row.BarFill.style.width.value.unit);
        }

        [Test]
        public void ACountedRow_ShowsZeroBeforeAnyProgress_AndTheDateOnceUnlocked()
        {
            var (_, panel, profile) = Open();
            Assert.AreEqual("0 / 10", panel.RowOf(AchievementCatalogue.Lifts10Id).Detail.text);
            Assert.AreEqual(0f, panel.RowOf(AchievementCatalogue.Lifts10Id).Progress);

            profile.OfferProgress(AchievementCatalogue.Lifts10Id, 10);
            profile.Unlock(AchievementCatalogue.Lifts10Id, March3);

            var row = panel.RowOf(AchievementCatalogue.Lifts10Id);
            Assert.IsNull(row.BarFill, "an unlocked counted row shows the date, not the bar");
            Assert.AreEqual(AchievementsPanel.DateText(March3), row.Detail.text);
        }

        [Test]
        public void ALockedHiddenRow_IsMasked_AndNeverShowsItsRealNameOrProgress()
        {
            var (_, panel, _) = Open(p => p.OfferProgress(AchievementCatalogue.Lifts25Id, 12));
            foreach (var id in new[] { AchievementCatalogue.ComebackId, AchievementCatalogue.Lifts25Id })
            {
                var real = AchievementCatalogue.Find(id);
                var row = panel.RowOf(id);
                Assert.IsTrue(row.IsMasked, id);
                Assert.AreEqual(AchievementsPanel.HiddenName, row.Name.text);
                Assert.AreEqual(AchievementsPanel.HiddenDescription, row.Description.text);
                Assert.AreEqual(AchievementCatalogue.HiddenIconId, row.IconId, "the ? badge");
                Assert.IsTrue(row.BadgeIcon.ClassListContains("achievement-badge__icon--hidden"));
                Assert.IsFalse(row.BadgeIcon.ClassListContains("achievement-badge__icon--" + real.IconId));
                Assert.IsNull(row.BarFill, "no progress that would give it away");
                Assert.IsNull(row.Detail);
                CollectionAssert.DoesNotContain(Texts(row), real.Name, id);
                CollectionAssert.DoesNotContain(Texts(row), real.Description, id);
                Assert.IsTrue(row.Root.ClassListContains(AchievementsPanel.HiddenClass));
            }

            var everything = string.Join("\n", panel.List.Query<Label>().ToList().Select(l => l.text));
            StringAssert.DoesNotContain(AchievementCatalogue.Find(AchievementCatalogue.ComebackId).Name, everything);
        }

        [Test]
        public void AnUnlockedHiddenRow_ShowsItsRealName()
        {
            var (_, panel, _) = Open(p => p.Unlock(AchievementCatalogue.ComebackId, March3));
            var row = panel.RowOf(AchievementCatalogue.ComebackId);
            var real = AchievementCatalogue.Find(AchievementCatalogue.ComebackId);

            Assert.IsFalse(row.IsMasked);
            Assert.AreEqual(real.Name, row.Name.text);
            Assert.AreEqual(real.Description, row.Description.text);
            Assert.AreEqual(real.IconId, row.IconId);
            Assert.AreEqual(AchievementsPanel.DateText(March3), row.Detail.text);
        }
    }
}
