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
    }
}
