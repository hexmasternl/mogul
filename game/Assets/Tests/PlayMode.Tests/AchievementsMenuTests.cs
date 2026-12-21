using System;
using System.Collections;
using Mogul.Simulation.Achievements;
using Mogul.UI.MainMenu;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// The Achievements button and panel on the main menu, in play mode (game-play-achievements tasks 4.1, 4.3, 5.2;
    /// achievements-panel spec).
    /// </summary>
    public sealed class AchievementsMenuTests : MogulUiFixture
    {
        private static AchievementsPanel Panel => Menu.Achievements;

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        private IEnumerator OpenFromTheMenu(bool touch = false)
        {
            yield return LoadMainMenu();
            yield return Frames(2);
            Click(Q("achievements"), touch);
            yield return Frames(2);
            Assert.IsTrue(Panel.IsOpen, "the Achievements button opens the panel");
        }

        // ---- 4.1 ----

        [UnityTest]
        public IEnumerator TheButton_OpensThePanel_AndBackReturnsToTheMenu()
        {
            Boot();
            var texture = UseScreenSize(1920, 1080);
            yield return OpenFromTheMenu();

            Assert.IsTrue(IsShown(Panel.Panel), "the panel is shown");
            Assert.IsFalse(IsShown(Menu.Root.Q("main-menu")), "the menu steps aside");
            Click(Panel.BackButton);
            yield return Frames(2);

            Assert.IsFalse(Panel.IsOpen);
            Assert.IsTrue(IsShown(Menu.Root.Q("main-menu")), "Back returns to the menu");
            Assert.AreEqual(Q("achievements"), Menu.Root.focusController.focusedElement, "focus goes back to the button");
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator Escape_ClosesThePanel()
        {
            Boot();
            var texture = UseScreenSize(1920, 1080);
            yield return OpenFromTheMenu();

            Send(NavigationCancelEvent.GetPooled(), Panel.Panel);
            yield return Frames(2);

            Assert.IsFalse(Panel.IsOpen, "Escape");
            Assert.IsTrue(IsShown(Menu.Root.Q("main-menu")));
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator TheCount_MatchesTheProfile_OnTheButtonAndInThePanel()
        {
            var app = Boot();
            var texture = UseScreenSize(1920, 1080);
            app.Achievements.Unlock(AchievementCatalogue.FirstLiftId, DateTime.UtcNow);
            app.Achievements.Unlock(AchievementCatalogue.SummitId, DateTime.UtcNow);
            yield return OpenFromTheMenu();

            var expected = AchievementsPanel.CountText(2, AchievementCatalogue.All.Count);
            Assert.AreEqual("2 / 24 unlocked", expected);
            Assert.AreEqual(expected, Panel.CountLabel.text);
            Assert.AreEqual(expected, Menu.Root.Q<Label>("achievements-caption").text);
            Object.Destroy(texture);
        }

        // ---- 5.2: an unlock survives a restart (stands in for the development build check) ----

        [UnityTest]
        public IEnumerator FirstLift_StaysUnlockedAfterARestart()
        {
            var first = Boot();
            var texture = UseScreenSize(1920, 1080);
            yield return LoadMainMenu();
            yield return Frames(2);

            // The first lift is built: the game's evaluation unlocks first-lift in the player's profile on disk.
            var context = new AchievementContext { Lifts = kind => kind == AchievementLiftKind.Any ? 1 : 0 };
            var system = new AchievementSystem(AchievementCatalogue.All, context);
            system.Attach(first.Achievements);
            Assert.IsTrue(first.Achievements.IsUnlocked(AchievementCatalogue.FirstLiftId));
            Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(SettingsDirectory, AchievementStore.FileName)), "written to disk");
            Object.Destroy(texture);

            // Restart: a new app root reads the profile from the same settings folder.
            var second = Boot();
            Assert.AreNotSame(first, second);
            texture = UseScreenSize(1920, 1080);
            yield return OpenFromTheMenu();

            var row = Panel.RowOf(AchievementCatalogue.FirstLiftId);
            Assert.IsTrue(row.IsUnlocked, "first-lift is still unlocked after the restart");
            Assert.AreEqual(AchievementsPanel.UnlockedText, row.StateText.text);
            Assert.IsNull(row.LockIcon);
            Assert.AreEqual("1 / 24 unlocked", Panel.CountLabel.text);
            Object.Destroy(texture);
        }

        // ---- 4.3 layout and input ----

        [UnityTest]
        public IEnumerator Layout_FitsTheScreen_At720pAnd4K_WithTallRowsAndALargeBack([Values(1280, 3840)] int width)
        {
            var app = Boot();
            var height = width * 9 / 16;
            var texture = UseScreenSize(width, height);
            app.Achievements.Unlock(AchievementCatalogue.FirstLiftId, new DateTime(2027, 3, 3, 12, 0, 0, DateTimeKind.Utc));
            app.Achievements.Unlock(AchievementCatalogue.FirstChairliftId, new DateTime(2027, 3, 9, 12, 0, 0, DateTimeKind.Utc));
            app.Achievements.OfferProgress(AchievementCatalogue.Lifts10Id, 4);
            yield return OpenFromTheMenu();
            yield return Frames(2);

            var screen = Menu.Root.panel.visualTree.worldBound;
            AssertInside(screen, Panel.Frame.worldBound, $"the panel at {width}×{height}", 1f);
            AssertInside(Panel.Frame.worldBound, Panel.BackButton.worldBound, "Back", 1f);
            AssertInside(Panel.Frame.worldBound, Panel.CountLabel.worldBound, "the count", 1f);
            Assert.GreaterOrEqual(Panel.BackButton.layout.width + 0.5f, 44f, $"Back width {Panel.BackButton.layout}");
            Assert.GreaterOrEqual(Panel.BackButton.layout.height + 0.5f, 44f, $"Back height {Panel.BackButton.layout}");
            foreach (var a in AchievementCatalogue.All)
            {
                var r = Panel.RowOf(a.Id);
                Assert.IsNotNull(r.Badge.resolvedStyle.backgroundImage.vectorImage, $"{a.Id}: the badge frame");
                Assert.IsNotNull(r.BadgeIcon.resolvedStyle.backgroundImage.vectorImage, $"{a.Id}: the badge icon {r.IconId}");
                Assert.AreEqual(48f, r.Badge.layout.width, 0.5f, $"{a.Id}: badge size");
                var row = r.Root;
                Assert.GreaterOrEqual(row.layout.height + 0.5f, AchievementsPanel.MinRowHeight, $"{a.Id} row {row.layout}");
                Assert.LessOrEqual(row.layout.width, Panel.List.contentViewport.layout.width + 0.5f, $"{a.Id} has no horizontal overflow");
            }

            var viewport = Panel.List.contentViewport.worldBound;
            AssertInside(screen, viewport, "the list", 1f);
            Assert.Greater(Panel.List.contentContainer.layout.height, viewport.height, "24 rows overflow the list, so it scrolls");
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator TheList_ScrollsByWheelAndScrollBar_AndTheLastRowComesIntoView()
        {
            Boot();
            var texture = UseScreenSize(1280, 720);
            yield return OpenFromTheMenu();
            yield return Frames(2);

            var list = Panel.List;
            var viewport = list.contentViewport.worldBound;
            var wheel = new Event { type = EventType.ScrollWheel, delta = new Vector2(0f, 10f), mousePosition = viewport.center };
            using (var e = WheelEvent.GetPooled(wheel))
            {
                e.target = list;
                list.SendEvent(e);
            }

            yield return Frames(3);
            Assert.Greater(list.scrollOffset.y, 0f, "the mouse wheel scrolls the list");

            Assert.IsTrue(IsShown(list.verticalScroller), "the scroll bar is shown while the list overflows");
            list.verticalScroller.value = list.verticalScroller.highValue;
            yield return Frames(3);
            var last = Panel.RowOf(AchievementCatalogue.All[AchievementCatalogue.All.Count - 1].Id).Root.worldBound;
            Assert.LessOrEqual(last.yMax, list.contentViewport.worldBound.yMax + 1f, "the scroll bar brings the last row into view");
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator TouchOnly_OpensScrollsAndCloses()
        {
            Boot();
            var texture = UseScreenSize(1280, 720);
            yield return OpenFromTheMenu(touch: true);
            yield return Frames(2);

            // A finger on a row lands on the list's content (the rows ignore picking), where the ScrollView's own
            // clamped touch drag scrolls it; nothing on a row takes the pointer. Synthetic touch moves are not run by
            // UI Toolkit's drag scrolling without a capturing child, so the drag itself is left to the device check.
            var list = Panel.List;
            Assert.AreEqual(ScrollView.TouchScrollBehavior.Clamped, list.touchScrollBehavior, "drag and swipe scroll the list");
            var start = Panel.RowOf(AchievementCatalogue.FirstLiftId).Root.worldBound.center;
            var picked = list.panel.Pick(start);
            Assert.AreEqual(list.contentContainer, picked, "a finger on a row reaches the list");
            Click(picked, touch: true);
            yield return Frames(2);
            Assert.IsTrue(Panel.IsOpen, "a tap on a row leaves the panel open");
            Assert.IsNull(list.panel.GetCapturingElement(PointerId.touchPointerIdBase), "no row holds on to the finger");

            // The scroll bar is shown for a finger too and moves the list.
            var scroller = list.verticalScroller;
            Assert.IsTrue(IsShown(scroller));
            scroller.value = scroller.highValue * 0.5f;
            yield return Frames(2);
            Assert.Greater(list.scrollOffset.y, 0f, "the list scrolls");

            Click(Panel.BackButton, touch: true);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "a tap on Back closes the panel");
            Assert.IsTrue(IsShown(Menu.Root.Q("main-menu")));
            Object.Destroy(texture);
        }
    }
}
