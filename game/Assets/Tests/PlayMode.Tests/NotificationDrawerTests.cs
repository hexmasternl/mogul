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
        public IEnumerator QuietStart_NothingAtTheTopCentre_AndClicksReachTheWorld()
        {
            yield return NewGameWithFeed();
            Assert.IsNull(Hud.Notifications.Latest);
            Assert.IsFalse(IsShown(Drawer.Line), "no line");
            Assert.IsFalse(IsShown(Drawer.Drawer), "no drawer");

            var top = Hud.TopCentre.worldBound;
            var point = new Vector2(top.center.x, top.yMin + 20f);
            Assert.IsFalse(GameUi.PointerQuery.IsOverUiAt(point), "the camera gets presses at the top centre");
            var picked = HudRoot.panel.Pick(point);
            Assert.IsTrue(picked == null || picked.pickingMode == PickingMode.Ignore || !(picked is Button),
                $"nothing at the top centre takes the click (picked {picked?.name})");
        }

        [UnityTest]
        public IEnumerator RaisedNotification_AppearsWithin0_3s_OnOneLine()
        {
            yield return NewGameWithFeed();
            var start = Time.realtimeSinceStartup;
            _feed.Raise(NotificationSeverity.Warning, "Queue at Dorfbahn: 16 min", "The queue is long.");
            while (!(Drawer.LineVisible && Drawer.Line.resolvedStyle.opacity > 0.99f) && Time.realtimeSinceStartup - start < 1f)
            {
                yield return null;
            }

            Assert.Less(Time.realtimeSinceStartup - start, 0.3f, "shown within 0.3 s");
            Assert.AreEqual("Queue at Dorfbahn: 16 min", Drawer.LineTitle.text);
            Assert.IsTrue(Drawer.LineIcon.ClassListContains("hud-icon--warning"));
            var top = Hud.TopCentre.worldBound;
            Assert.AreEqual(top.center.x, Drawer.Line.worldBound.center.x, 1f, "centred in the top centre");
            Assert.LessOrEqual(Drawer.Line.worldBound.height, 52f, "one line");
        }

        [UnityTest]
        public IEnumerator LongTitle_IsCutWithAnEllipsis_NotWrapped()
        {
            yield return NewGameWithFeed();
            var title = "Queue at Dorfbahn valley station is now 16 minutes long and keeps growing while the lift runs at half speed after the storm";
            _feed.Raise(NotificationSeverity.Warning, title, "Details.");
            yield return Settle();

            var label = Drawer.LineTitle;
            Assert.AreEqual(title, label.text, "the full title is kept; only the drawing is cut");
            var full = label.MeasureTextSize(title, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            Assert.Greater(full.x, label.layout.width, "the title is wider than the line");
            Assert.AreEqual(full.y, label.layout.height, 1f, "and still one line high");
            Assert.AreEqual(TextOverflow.Ellipsis, label.resolvedStyle.textOverflow);
            Assert.AreEqual(WhiteSpace.NoWrap, label.resolvedStyle.whiteSpace);
            Assert.LessOrEqual(Drawer.Line.worldBound.width, 640f + 0.5f, "the line keeps its maximum width");
        }

        [UnityTest]
        public IEnumerator ClickingTheLine_OpensTheFullMessage_WithSeverityTimeAndClose([Values(false, true)] bool touch)
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Urgent, "Skier injured on Talabfahrt", "A skier fell near the second turn. Rescue is on the way.", 2 * 86400 + 14 * 3600 + 5 * 60);
            yield return Settle();

            Click(Drawer.LineButton, touch);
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
            Click(Drawer.LineButton);
            yield return Settle();

            var screen = HudRoot.worldBound.height;
            Capture(App.Ui.Panel.targetTexture, "hud-notification-long");
            Assert.LessOrEqual(Drawer.Scroll.worldBound.height, screen * 0.5f + 1f, "capped at half the screen");
            Assert.Greater(Drawer.Message.layout.height, Drawer.Scroll.contentViewport.layout.height, "the message is taller and scrolls");
            Assert.Greater(Drawer.Scroll.verticalScroller.highValue, 0f, "the scroller has somewhere to go");
            AssertInside(HudRoot.worldBound, Drawer.CloseButton.worldBound, "Close stays on screen");
        }

        [UnityTest]
        public IEnumerator Close_MarksRead_AndShowsTheNext_ThenHides()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Info, "Dorfbahn reopened", "Info.");
            _feed.Raise(NotificationSeverity.Warning, "Queue at Dorfbahn: 16 min", "Warning.");
            _feed.Raise(NotificationSeverity.Urgent, "Skier injured", "Urgent.");
            yield return Settle();
            Assert.AreEqual("Skier injured", Drawer.LineTitle.text);
            Assert.AreEqual("+2", Drawer.More.text);
            Assert.IsTrue(IsShown(Drawer.More));

            Click(Drawer.LineButton);
            yield return Settle();
            Click(Drawer.CloseButton, touch: true);
            yield return Settle();
            Assert.AreEqual(2, Hud.Notifications.UnreadCount, "read");
            Assert.IsTrue(Drawer.LineVisible);
            Assert.IsFalse(IsShown(Drawer.Drawer));
            Assert.AreEqual("Queue at Dorfbahn: 16 min", Drawer.LineTitle.text);
            Assert.AreEqual("+1", Drawer.More.text);

            Click(Drawer.DismissButton, touch: true);
            yield return Settle();
            Assert.AreEqual("Dorfbahn reopened", Drawer.LineTitle.text, "Dismiss shows the next");
            Assert.IsFalse(IsShown(Drawer.More), "no chip with nothing more");

            Click(Drawer.LineButton);
            yield return Settle();
            Click(Drawer.CloseButton);
            yield return Settle();
            Assert.IsFalse(IsShown(Drawer.Line), "hidden when nothing is left");
            Assert.IsFalse(IsShown(Drawer.Drawer));
        }

        [UnityTest]
        public IEnumerator Urgent_ShowsNoDismiss_WarningAndInfoDo()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Urgent, "Skier injured", "Urgent.");
            yield return Settle();
            Assert.IsFalse(IsShown(Drawer.DismissButton), "no Dismiss on Urgent");

            Click(Drawer.LineButton);
            yield return Settle();
            Click(Drawer.CloseButton);
            _feed.Raise(NotificationSeverity.Warning, "Queue", "Warning.");
            yield return Settle();
            Assert.IsTrue(IsShown(Drawer.DismissButton), "Dismiss on Warning");
        }

        [UnityTest]
        public IEnumerator InfoFades_After8Seconds()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Info, "Dorfbahn reopened", "Info.");
            yield return Settle();
            Assert.IsTrue(Drawer.LineVisible);
            yield return new WaitForSecondsRealtime(7f);
            Assert.IsTrue(Drawer.LineVisible, "still shown before 8 s");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsFalse(IsShown(Drawer.Line), "gone after 8 s");
            Assert.AreEqual(0, Hud.Notifications.UnreadCount);
        }

        [UnityTest]
        public IEnumerator LineDismissAndClose_AreEachAtLeast44x44()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Warning, "Queue", "Warning.");
            yield return Settle();
            foreach (var button in new VisualElement[] { Drawer.LineButton, Drawer.DismissButton })
            {
                Assert.GreaterOrEqual(button.layout.width, 44f, button.name + " width");
                Assert.GreaterOrEqual(button.layout.height, 44f, button.name + " height");
            }

            Click(Drawer.LineButton);
            yield return Settle();
            Assert.GreaterOrEqual(Drawer.CloseButton.layout.width, 44f);
            Assert.GreaterOrEqual(Drawer.CloseButton.layout.height, 44f);
        }
    }
}
