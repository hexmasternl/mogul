using System.Collections;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The notification pill in the running game (spec player-notifications, game-ui-notification-pill 2.1, 2.2).</summary>
    public sealed class NotificationPillTests : HudFixture
    {
        private PlaceholderNotificationFeed _feed;

        private NotificationPillController Pill => Hud.Pill;

        private IEnumerator NewGameWithFeed()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            _feed = new PlaceholderNotificationFeed();
            Hud.UseNotifications(_feed);
            yield return Frames(2);
        }

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.5f); }

        [UnityTest]
        public IEnumerator QuietStart_NothingBetweenTheMoneyAndResortPills_AndClicksReachTheWorld()
        {
            yield return NewGameWithFeed();
            Assert.IsFalse(Pill.Visible);
            Assert.AreEqual(DisplayStyle.None, Hud.NotificationPill.resolvedStyle.display, "display: none before the first notification");

            var top = Hud.TopCentre.worldBound;
            var point = new Vector2(top.center.x, top.yMin + 20f);
            Assert.IsFalse(GameUi.PointerQuery.IsOverUiAt(point), "the camera gets presses at the top centre");
        }

        [UnityTest]
        public IEnumerator Pill_SitsBetweenTheGoalsAndResortPills_WithSpace4Gaps()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Info, "Dorfbahn reopened", "Info.");
            yield return Settle();

            var pill = Hud.NotificationPill.worldBound;
            var left = Hud.GoalsPill.worldBound; // the end of the top-left group, right of the money pill
            var resort = HudRoot.Q("resort-pill").worldBound;
            var scale = HudRoot.worldBound.width / HudRoot.layout.width;
            Assert.AreEqual(16f, (pill.xMin - left.xMax) / scale, 1f, "space-4 after the money and Goals pills");
            Assert.AreEqual(16f, (resort.xMin - pill.xMax) / scale, 1f, "space-4 before the Resort pill");
            Assert.AreEqual(resort.yMin, pill.yMin, 2f, "on the same row");
            Assert.AreEqual(Hud.MoneyPill.worldBound.yMin, pill.yMin, 2f, "same top inset as the money pill");
        }

        [UnityTest]
        public IEnumerator NotificationArrives_TakesOverWithin0_3s_SnowAndBrand_WithIconTitleAndOk()
        {
            yield return NewGameWithFeed();
            var start = Time.realtimeSinceStartup;
            _feed.Raise(NotificationSeverity.Warning, "Queue at Dorfbahn: 16 min", "The queue is long.");
            while (!Pill.IsTakeover && Time.realtimeSinceStartup - start < 1f)
            {
                yield return null;
            }

            Assert.Less(Time.realtimeSinceStartup - start, 0.3f, "takes over within 0.3 s");
            yield return Settle();
            Assert.AreEqual("Queue at Dorfbahn: 16 min", Pill.Label.text);
            Assert.IsTrue(Pill.Icon.ClassListContains("hud-icon--warning"));
            Assert.IsTrue(IsShown(Pill.Icon));
            Assert.IsTrue(IsShown(Pill.OkButton));
            Assert.AreEqual(Color.white, Pill.Body.resolvedStyle.backgroundColor, "snow fill");
            Assert.AreEqual(Hex("#1f5fa8"), Pill.Label.resolvedStyle.color, "brand text");
        }

        [UnityTest]
        public IEnumerator LongTitle_IsCutWithAnEllipsis_IconHandleAndOkStayVisible()
        {
            yield return NewGameWithFeed();
            var title = "Queue at Dorfbahn valley station is now 16 minutes long and keeps growing while the lift runs at half speed after the storm";
            _feed.Raise(NotificationSeverity.Warning, title, "Details.");
            yield return Settle();

            var label = Pill.Label;
            Assert.AreEqual(title, label.text, "the full title is kept; only the drawing is cut");
            var full = label.MeasureTextSize(title, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            Assert.Greater(full.x, label.layout.width, "the title is wider than its half");
            Assert.AreEqual(full.y, label.layout.height, 1f, "and still one line high");
            Assert.AreEqual(TextOverflow.Ellipsis, label.resolvedStyle.textOverflow);
            Assert.AreEqual(WhiteSpace.NoWrap, label.resolvedStyle.whiteSpace);
            Assert.LessOrEqual(label.worldBound.xMax, Pill.Handle.worldBound.xMin + 0.5f, "the title ends before the handle");

            var pill = Hud.NotificationPill.worldBound;
            foreach (var part in new[] { Pill.Icon, Pill.Handle, Pill.OkButton })
            {
                AssertInside(pill, part.worldBound, part.name + " stays on the pill");
            }

            Assert.AreEqual(pill.center.x, Pill.Handle.worldBound.center.x, 1f, "the handle is at the pill's centre");
        }

        [UnityTest]
        public IEnumerator CountText_NoneOneAndMany_AfterTheTakeover()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Info, "Dorfbahn reopened", "Info.");
            yield return Settle();
            Hud.Notifications.EndTakeover();
            yield return null;
            Assert.IsFalse(Pill.IsTakeover);
            Assert.AreEqual("1 Unread notification", Pill.Label.text);
            Assert.IsFalse(IsShown(Pill.OkButton), "no OK in the normal state");

            _feed.Raise(NotificationSeverity.Warning, "Queue", "Warning.");
            Hud.Notifications.EndTakeover();
            yield return null;
            Assert.AreEqual("2 Unread notifications", Pill.Label.text);
            Assert.AreEqual(Hud.NotificationPill.worldBound.center.x, Pill.Handle.worldBound.center.x, 1f, "handle at the centre");

            Hud.Notifications.MarkAllRead();
            yield return null;
            Assert.AreEqual("No new notifications", Pill.Label.text);
            Assert.IsTrue(Pill.Visible, "the pill stays once it has appeared");
        }

        [UnityTest]
        public IEnumerator Ok_MarksRead_AndShowsTheCount([Values(false, true)] bool touch)
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Info, "Dorfbahn reopened", "Info.");
            _feed.Raise(NotificationSeverity.Warning, "Queue", "Warning.");
            yield return Settle();
            Click(Pill.OkButton, touch);
            yield return null;
            Assert.IsFalse(Pill.IsTakeover);
            Assert.AreEqual("1 Unread notification", Pill.Label.text);
        }

        [UnityTest]
        public IEnumerator TouchSize_HandleOkAndTitleAreAtLeast44x44()
        {
            yield return NewGameWithFeed();
            _feed.Raise(NotificationSeverity.Warning, "Queue", "Warning.");
            yield return Settle();
            foreach (var button in new VisualElement[] { Pill.Handle, Pill.OkButton, Pill.TitleButton })
            {
                Assert.GreaterOrEqual(button.layout.width, 44f, button.name + " width");
                Assert.GreaterOrEqual(button.layout.height, 44f, button.name + " height");
            }
        }

        [UnityTest]
        public IEnumerator FirstNotification_PillEntersWithin0_5s()
        {
            yield return NewGameWithFeed();
            Assert.AreEqual(DisplayStyle.None, Hud.NotificationPill.resolvedStyle.display, "display: none before");

            var start = Time.realtimeSinceStartup;
            _feed.Raise(NotificationSeverity.Info, "Dorfbahn reopened", "Info.");
            yield return null;
            Assert.AreEqual(DisplayStyle.Flex, Hud.NotificationPill.resolvedStyle.display, "laid out straight away");
            var root = Hud.NotificationPill;
            while (Time.realtimeSinceStartup - start < 1f
                   && !(root.resolvedStyle.opacity > 0.999f && Mathf.Abs(root.resolvedStyle.scale.value.x - 1f) < 0.001f
                        && Mathf.Abs(root.resolvedStyle.translate.y) < 0.01f))
            {
                yield return null;
            }

            Assert.Less(Time.realtimeSinceStartup - start, 0.5f, "in place within 0.5 s");
            Assert.IsFalse(Pill.Entering);
        }

        [UnityTest]
        public IEnumerator Takeover_EndsAfter10RealSeconds_WhileThePauseHoldsGameTime()
        {
            yield return NewGameWithFeed();
            Mogul.Simulation.Session.CurrentGame.Session.Speed.Select(Mogul.Simulation.Session.GameSpeed.Paused);
            _feed.Raise(NotificationSeverity.Info, "Dorfbahn reopened", "Info.");
            yield return new WaitForSecondsRealtime(9f);
            Assert.IsTrue(Pill.IsTakeover, "still taking over at 9 s");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsFalse(Pill.IsTakeover, "back to the normal state after 10 s of real time");
            Assert.AreEqual("1 Unread notification", Pill.Label.text, "a timeout is not reading");
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
    }
}
