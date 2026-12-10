using System.Collections;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The notification drawer in the running game (spec player-notifications, game-player-hud 4.4).</summary>
    public sealed class NotificationDrawerTests : HudFixture
    {
        private PlaceholderNotificationFeed _feed;

        private NotificationDrawerController Drawer => Hud.Drawer;

        private IEnumerator NewGameWithFeed()
        {
            yield return NewGame();
            var texture = UseClearedScreenSize(1920, 1080);
            _feed = new PlaceholderNotificationFeed();
            Hud.UseNotifications(_feed);
            yield return Frames(2);
            _ = texture;
        }

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.35f); }

        [UnityTest]
        public IEnumerator ClickingTheTitle_OpensTheFullMessage_WithSeverityTimeAndClose([Values(false, true)] bool touch)
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Urgent, "Skier injured on Talabfahrt", "A skier fell near the second turn. Rescue is on the way.", 2 * 86400 + 14 * 3600 + 5 * 60);
            yield return Settle();

            Click(Drawer.Pill.TitleButton, touch);
            yield return Settle();
            Assert.IsTrue(Hud.Notifications.IsOpen);
            Assert.IsTrue(Drawer.DrawerVisible, "the drawer opens");
            Assert.AreEqual("Urgent", Drawer.DrawerSeverity.text);
            Assert.IsTrue(Drawer.DrawerIcon.ClassListContains("hud-icon--urgent"));
            Assert.AreEqual("Skier injured on Talabfahrt", Drawer.DrawerTitle.text);
            Assert.AreEqual("A skier fell near the second turn. Rescue is on the way.", Drawer.Message.text);
            Assert.AreEqual("Day 3, 14:05", Drawer.Time.text);
            Assert.IsTrue(IsShown(Drawer.CloseButton));
            Assert.GreaterOrEqual(Drawer.Drawer.worldBound.yMin, Hud.MoneyPill.worldBound.yMax, "it opens downward, under the pills");
        }

        [UnityTest]
        public IEnumerator LongMessage_ScrollsInsideTheDrawer_AtMostHalfTheScreenHigh()
        {
            yield return NewGameWithFeed();
            var message = string.Concat(System.Linq.Enumerable.Repeat("The queue at the valley station keeps growing. ", 120));
            _feed.Raise(NotificationSeverity.Warning, "Queue at Dorfbahn", message);
            yield return Settle();
            Click(Drawer.Pill.TitleButton);
            yield return Settle();

            var screen = HudRoot.worldBound.height;
            Capture(App.Ui.Panel.targetTexture, "hud-notification-long");
            Assert.LessOrEqual(Drawer.Scroll.worldBound.height, screen * 0.5f + 1f, "capped at half the screen");
            Assert.Greater(Drawer.Message.layout.height, Drawer.Scroll.contentViewport.layout.height, "the message is taller and scrolls");
            Assert.Greater(Drawer.Scroll.verticalScroller.highValue, 0f, "the scroller has somewhere to go");
            AssertInside(HudRoot.worldBound, Drawer.CloseButton.worldBound, "Close stays on screen");
        }

        [UnityTest]
        public IEnumerator CloseButton_IsAtLeast44x44()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Warning, "Queue", "Warning.");
            yield return Settle();
            Click(Drawer.Pill.TitleButton);
            yield return Settle();
            Assert.GreaterOrEqual(Drawer.CloseButton.layout.width, 44f);
            Assert.GreaterOrEqual(Drawer.CloseButton.layout.height, 44f);
        }

        // ---------- game-ui-notification-pill 3.1: the drawer list ----------

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        private static VisualElement Focused => (VisualElement)HudRoot.focusController.focusedElement;

        private System.Collections.Generic.List<VisualElement> Rows() => Drawer.List.Query(className: NotificationDrawerController.RowClass).ToList();

        [UnityTest]
        public IEnumerator OpenTheDrawer_ListsTheHistoryNewestFirst_WithTheUnreadMark([Values(false, true)] bool touch)
        {
            yield return NewGameWithFeed();
            var a = _feed.Raise(NotificationSeverity.Info, "Dorfbahn reopened", "Info.", 3600);
            var b = _feed.Raise(NotificationSeverity.Warning, "Queue at Dorfbahn: 16 min", "Warning.", 7200);
            var c = _feed.Raise(NotificationSeverity.Urgent, "Skier injured", "Urgent.", 9000);
            Hud.Notifications.MarkRead(a.Id);
            Hud.Notifications.EndTakeover();
            yield return Settle();

            Click(Drawer.Pill.Handle, touch);
            yield return Settle();
            Assert.IsTrue(Drawer.ShowingList, "the handle opens the list");
            Assert.IsTrue(Drawer.DrawerVisible);
            Assert.GreaterOrEqual(Drawer.Drawer.worldBound.yMin, Hud.NotificationPill.worldBound.yMax, "below the pill");
            var rows = Rows();
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("notification-row-" + c.Id, rows[0].name, "newest first");
            Assert.AreEqual("notification-row-" + b.Id, rows[1].name);
            Assert.AreEqual("notification-row-" + a.Id, rows[2].name);
            Assert.IsTrue(rows[0].ClassListContains(NotificationDrawerController.UnreadRowClass));
            Assert.IsTrue(rows[1].ClassListContains(NotificationDrawerController.UnreadRowClass));
            Assert.IsFalse(rows[2].ClassListContains(NotificationDrawerController.UnreadRowClass), "the read one has no mark");
            Assert.AreEqual(FontStyle.Bold, rows[0].Q<Label>(className: "notification-row__title").resolvedStyle.unityFontStyleAndWeight, "bold while unread");
            Assert.AreEqual(Visibility.Visible, rows[0].Q(className: "notification-row__dot").resolvedStyle.visibility, "with a dot");
            Assert.AreEqual(Visibility.Hidden, rows[2].Q(className: "notification-row__dot").resolvedStyle.visibility);
            Assert.IsTrue(rows[0].Q(className: "notification-row__icon").ClassListContains("hud-icon--urgent"));
            Assert.AreEqual("Day 1, 02:30", rows[0].Q<Label>(className: "notification-row__time").text);
            var drawer = Drawer.Drawer.worldBound;
            var scale = HudRoot.worldBound.width / HudRoot.layout.width;
            Assert.GreaterOrEqual(drawer.width / scale, NotificationDrawerController.MinWidth - 0.5f);
            Assert.LessOrEqual(drawer.width / scale, NotificationDrawerController.MaxWidth + 0.5f);
        }

        [UnityTest]
        public IEnumerator LongList_Scrolls_WithinHalfTheScreen()
        {
            yield return NewGameWithFeed();
            for (var i = 1; i <= 25; i++)
            {
                _feed.Raise(NotificationSeverity.Info, "Notification " + i, "Info.");
            }

            yield return Settle();
            Click(Drawer.Pill.Handle);
            yield return Settle();
            Assert.AreEqual(25, Drawer.List.itemsSource.Count);
            Assert.LessOrEqual(Drawer.Drawer.worldBound.height, HudRoot.worldBound.height * 0.5f + 1f, "at most half the screen high");
            var scroller = Drawer.List.Q<ScrollView>().verticalScroller;
            Assert.Greater(scroller.highValue, 0f, "the list scrolls to the other rows");
            Drawer.List.ScrollToItem(24);
            yield return Settle();
            Assert.IsTrue(Rows().Exists(r => r.name == "notification-row-" + Hud.Notifications.Entries[24].Notification.Id), "the oldest row can be reached");
        }

        [UnityTest]
        public IEnumerator MarkAllRead_ClearsEveryMark_AndThePillReadsNoNew()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Info, "a", "Info.");
            _feed.Raise(NotificationSeverity.Warning, "b", "Warning.");
            yield return Settle();
            Click(Drawer.Pill.Handle);
            yield return Settle();
            Click(Drawer.MarkAllButton, touch: true);
            yield return Settle();
            Assert.IsFalse(Rows().Exists(r => r.ClassListContains(NotificationDrawerController.UnreadRowClass)));
            Assert.AreEqual("No new notifications", Hud.Pill.Label.text);
        }

        [UnityTest]
        public IEnumerator CloseByHandle_Close_AndTapOutside_CloseTheDrawer()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Info, "a", "Info.");
            yield return Settle();

            Click(Drawer.Pill.Handle);
            yield return Settle();
            Click(Drawer.Pill.Handle);
            yield return Settle();
            Assert.IsFalse(Hud.Notifications.IsOpen, "the handle closes it again");
            Assert.IsFalse(IsShown(Drawer.Drawer));
            Assert.IsTrue(Hud.Pill.Visible, "only the pill remains");

            Click(Drawer.Pill.Handle);
            yield return Settle();
            Click(Drawer.ListCloseButton);
            yield return Settle();
            Assert.IsFalse(Hud.Notifications.IsOpen, "Close closes it");

            Click(Drawer.Pill.Handle);
            yield return Settle();
            Assert.IsTrue(IsShown(Drawer.Dismiss), "the dismiss layer catches world taps while open");
            using (var down = PointerDownEvent.GetPooled())
            {
                down.target = Drawer.Dismiss;
                HudRoot.SendEvent(down);
            }

            yield return Settle();
            Assert.IsFalse(Hud.Notifications.IsOpen, "a tap outside closes it");
            Assert.IsFalse(IsShown(Drawer.Dismiss));
        }

        [UnityTest]
        public IEnumerator Escape_ClosesTheDrawer()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Info, "a", "Info.");
            yield return Settle();
            Click(Drawer.Pill.Handle);
            yield return Settle();
            Send(NavigationCancelEvent.GetPooled(), Focused ?? Drawer.Drawer);
            yield return Settle();
            Assert.IsFalse(Hud.Notifications.IsOpen);
        }

        [UnityTest]
        public IEnumerator Keyboard_SubmitOnTheHandle_OpensTheDrawer()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Info, "a", "Info.");
            yield return Settle();
            Drawer.Pill.Handle.Focus();
            Send(NavigationSubmitEvent.GetPooled(), Drawer.Pill.Handle);
            yield return Settle();
            Assert.IsTrue(Hud.Notifications.IsOpen);
            Assert.IsTrue(Drawer.ShowingList);
        }

        [UnityTest]
        public IEnumerator ResortMenu_ClosesTheDrawerOpenedByTheHandle()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Info, "a", "Info.");
            yield return Settle();
            Click(Drawer.Pill.Handle);
            yield return Settle();
            Click(HudRoot.Q<Button>("resort-pill"));
            yield return Settle();
            Assert.IsFalse(Hud.Notifications.IsOpen, "the drawer closed");
            Assert.IsTrue(GameUi.ResortMenu.IsOpen, "the Resort menu is shown");
        }

        [UnityTest]
        public IEnumerator ListRowsAndHeaderButtons_AreAtLeast44x44()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Info, "a", "Info.");
            yield return Settle();
            Click(Drawer.Pill.Handle);
            yield return Settle();
            foreach (var button in new[] { Rows()[0], Drawer.MarkAllButton, Drawer.ListCloseButton })
            {
                Assert.GreaterOrEqual(button.layout.width, 44f, button.name + " width");
                Assert.GreaterOrEqual(button.layout.height, 44f, button.name + " height");
            }
        }
    }
}
