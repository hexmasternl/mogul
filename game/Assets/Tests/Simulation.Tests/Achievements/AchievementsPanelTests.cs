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
    }
}
