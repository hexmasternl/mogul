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

        // ---------- game-ui-notification-pill 3.2: the details view ----------

        [UnityTest]
        public IEnumerator ReadANotification_FromARow_ShowsTheDetailsWithBack_AndMarksItRead([Values(false, true)] bool touch)
        {
            yield return NewGameWithFeed();
            var n = _feed.Raise(NotificationSeverity.Warning, "Queue at Dorfbahn: 16 min", "The queue at the valley station is long.", 86400 + 10 * 3600);
            Hud.Notifications.EndTakeover();
            yield return Settle();
            Click(Drawer.Pill.Handle);
            yield return Settle();

            Click(Rows()[0], touch);
            yield return Settle();
            Assert.IsFalse(Drawer.ShowingList);
            Assert.AreSame(n, Drawer.Shown);
            Assert.IsTrue(Hud.Notifications.IsRead(n), "opening the details marks it read");
            Assert.AreEqual("Queue at Dorfbahn: 16 min", Drawer.DrawerTitle.text);
            Assert.AreEqual("The queue at the valley station is long.", Drawer.Message.text);
            Assert.AreEqual("Warning", Drawer.DrawerSeverity.text);
            Assert.AreEqual("Day 2, 10:00", Drawer.Time.text);
            Assert.IsTrue(IsShown(Drawer.BackButton));
            Assert.IsFalse(IsShown(Drawer.ListPage), "the list is replaced by the details");
            Assert.GreaterOrEqual(Drawer.BackButton.layout.width, 44f);
            Assert.GreaterOrEqual(Drawer.BackButton.layout.height, 44f);
        }

        [UnityTest]
        public IEnumerator BackToTheList_KeepsTheScrollPosition()
        {
            yield return NewGameWithFeed();
            for (var i = 1; i <= 25; i++)
            {
                _feed.Raise(NotificationSeverity.Info, "Notification " + i, "Info.");
            }

            yield return Settle();
            Click(Drawer.Pill.Handle);
            yield return Settle();
            var scroll = Drawer.List.Q<ScrollView>();
            Drawer.List.ScrollToItem(20);
            yield return Settle();
            var offset = scroll.scrollOffset.y;
            Assert.Greater(offset, 0f, "scrolled down");

            var row = Rows().Find(r => r.worldBound.Overlaps(scroll.contentViewport.worldBound) && r.resolvedStyle.display == DisplayStyle.Flex);
            Click(row);
            yield return Settle();
            Assert.IsFalse(Drawer.ShowingList);
            Click(Drawer.BackButton, touch: true);
            yield return Settle();
            Assert.IsTrue(Drawer.ShowingList, "Back shows the list again");
            Assert.AreEqual(offset, scroll.scrollOffset.y, 1f, "at the same scroll position");
        }

        [UnityTest]
        public IEnumerator TapTheTitle_OpensTheTakeoversDetails_AndMarksItRead()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Info, "Dorfbahn reopened", "Info.");
            var n = _feed.Raise(NotificationSeverity.Warning, "Queue", "Warning.");
            yield return Settle();
            Click(Drawer.Pill.TitleButton, touch: true);
            yield return Settle();
            Assert.AreSame(n, Drawer.Shown, "the takeover's details");
            Assert.IsTrue(Hud.Notifications.IsRead(n));
            Assert.IsFalse(Hud.Pill.IsTakeover, "opening ends the takeover");
        }

        [UnityTest]
        public IEnumerator UrgentNotification_IconOnPillRowAndDetails_WithTheLabel()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Urgent, "Skier injured", "Urgent.");
            yield return Settle();
            Assert.IsTrue(Hud.Pill.Icon.ClassListContains("hud-icon--urgent"), "Urgent icon on the pill");
            Click(Drawer.Pill.Handle);
            yield return Settle();
            Assert.IsTrue(Rows()[0].Q(className: "notification-row__icon").ClassListContains("hud-icon--urgent"), "and on its row");
            Click(Rows()[0]);
            yield return Settle();
            Assert.IsTrue(Drawer.DrawerIcon.ClassListContains("hud-icon--urgent"));
            Assert.AreEqual("Urgent", Drawer.DrawerSeverity.text, "the details label it");
        }

        [UnityTest]
        public IEnumerator NoLocationAndNoAction_ShowNeitherButton()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Info, "Dorfbahn reopened", "Info.");
            yield return Settle();
            Click(Drawer.Pill.TitleButton);
            yield return Settle();
            Assert.IsFalse(IsShown(Drawer.ShowMeButton), "no Show me without a place");
            Assert.IsFalse(IsShown(Drawer.ActionButton), "no action button without an action");
        }

        [UnityTest]
        public IEnumerator Keyboard_SubmitOnTheAction_RunsIt()
        {
            yield return NewGameWithFeed();
            var ran = 0;
            Drawer.ActionFor = _ => () => ran++;
            Hud.Notifications.Add(new Notification(9_100_001, NotificationSeverity.Info, "Triple chairlift invented", "Info.", 0,
                null, "Show in build menu", NotificationActions.ShowInBuildMenu));
            yield return Settle();
            Click(Drawer.Pill.TitleButton);
            yield return Settle();
            Assert.IsTrue(IsShown(Drawer.ActionButton));
            Drawer.ActionButton.Focus();
            Send(NavigationSubmitEvent.GetPooled(), Drawer.ActionButton);
            yield return Settle();
            Assert.AreEqual(1, ran, "the action ran");
            Assert.IsFalse(Hud.Notifications.IsOpen, "and the drawer closed");
            Drawer.ActionFor = NotificationDrawerController.DefaultAction;
        }
    }
}
