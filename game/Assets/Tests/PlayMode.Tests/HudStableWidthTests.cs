using System.Collections;
using Mogul.Simulation.Views;
using Mogul.Simulation.Weather;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// HUD pills keep their width while their figures change (game-ui-hud-stable-widths 3.1–3.3; specs game-hud,
    /// milestones-panel, player-notifications). Laid out at 1920×1080, where no short-row step applies.
    /// </summary>
    public sealed class HudStableWidthTests : HudFixture
    {
        private const float Tolerance = 0.01f;

        private static readonly string M = HudFormat.Minus;

        private FakeStatusSource _source;

        private IEnumerator NewGameWithFakeSource()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            _source = new FakeStatusSource { Current = Status() };
            Hud.UseStatus(_source);
            yield return Polled();
        }

        private static ResortStatus Status(long balance = 9_980, float temperature = -1f, float snowTop = 98f, float snowValley = 40f,
            int resort = 9, int slopes = 7, float wind = 9f) =>
            new(balance, temperature, snowTop, snowValley, resort, slopes, SkyCondition.Sun, wind);

        /// <summary>Waits for the HUD poll (every 0.25 s of real time) and a layout pass.</summary>
        private static IEnumerator Polled()
        {
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Frames(3);
        }

        private IEnumerator Show(ResortStatus status)
        {
            _source.Current = status;
            yield return Polled();
        }

        private static float Width(VisualElement e) => e.resolvedStyle.width;

        // ---------- 3.1: HUD figures keep their width; the money pill reserves its warning icon ----------

        [UnityTest]
        public IEnumerator VisitorsPill_KeepsItsWidth_From9To10To1000()
        {
            yield return NewGameWithFakeSource();
            Assert.AreEqual("9", Hud.Visitors.Resort.Text);
            var width = Width(Hud.VisitorsPill);
            Assert.Greater(width, 0f);

            yield return Show(Status(resort: 10));
            Assert.AreEqual("10", Hud.Visitors.Resort.Text);
            Assert.AreEqual(width, Width(Hud.VisitorsPill), Tolerance, "9 → 10");

            yield return Show(Status(resort: 1_000));
            Assert.AreEqual("1,000", Hud.Visitors.Resort.Text);
            Assert.AreEqual(width, Width(Hud.VisitorsPill), Tolerance, "10 → 1,000");
        }

        [UnityTest]
        public IEnumerator WeatherPill_KeepsItsWidth_AsTemperatureWindAndSnowChange()
        {
            yield return NewGameWithFakeSource();
            Assert.AreEqual(M + "1 °C", Hud.Weather.Temperature.Text);
            Assert.IsFalse(Hud.Weather.Compact, "the wind shows at 1920×1080");
            var width = Width(Hud.WeatherPill);

            yield return Show(Status(temperature: -12f));
            Assert.AreEqual(M + "12 °C", Hud.Weather.Temperature.Text);
            Assert.AreEqual(width, Width(Hud.WeatherPill), Tolerance, "−1 °C → −12 °C");

            yield return Show(Status(temperature: -12f, wind: 12f));
            Assert.AreEqual("12 km/h", Hud.Weather.Wind.Text);
            Assert.AreEqual(width, Width(Hud.WeatherPill), Tolerance, "9 → 12 km/h");

            yield return Show(Status(temperature: -12f, wind: 12f, snowTop: 102f));
            Assert.AreEqual("102 cm", Hud.Weather.SnowTop.Text);
            Assert.AreEqual(width, Width(Hud.WeatherPill), Tolerance, "98 → 102 cm");
        }

        [UnityTest]
        public IEnumerator MoneyPill_KeepsItsWidth_AsTheBalanceGainsDigits_AndCrossesZero()
        {
            yield return NewGameWithFakeSource();
            Assert.AreEqual("Tl 9,980", Hud.Money.Value.Text);
            var width = Width(Hud.MoneyPill);

            var steps = new (long Balance, string Text, bool Warning)[]
            {
                (10_020, "Tl 10,020", false),
                (2_000_000, "Tl 2,000,000", false),
                (1_200, "Tl 1,200", false),
                (-3_200, M + "Tl 3,200", true),
                (800, "Tl 800", false),
            };
            foreach (var (balance, text, warning) in steps)
            {
                yield return Show(Status(balance: balance));
                Assert.AreEqual(text, Hud.Money.Value.Text);
                Assert.AreEqual(warning, Hud.Money.ShowsWarning, text + ": the warning icon");
                Assert.AreEqual(warning ? Visibility.Visible : Visibility.Hidden, Hud.Money.Warning.resolvedStyle.visibility, text);
                Assert.AreEqual(width, Width(Hud.MoneyPill), Tolerance, text);
            }
        }

        // ---------- 3.2: outgrown slots grow once; figures align right ----------

        [UnityTest]
        public IEnumerator OutgrownSlot_GrowsOnce_AndNeverShrinks()
        {
            yield return NewGameWithFakeSource();
            yield return Show(Status(resort: 99_999));
            Assert.AreEqual("99,999", Hud.Visitors.Resort.Text);
            var before = Width(Hud.VisitorsPill);

            yield return Show(Status(resort: 100_000));
            Assert.AreEqual("100,000", Hud.Visitors.Resort.Text);
            var grown = Width(Hud.VisitorsPill);
            Assert.Greater(grown, before, "100,000 is wider than the 00,000 template: the slot grows");
            Assert.Greater(Hud.Visitors.Resort.Reserved.GrownWidth, 0f);

            yield return Show(Status(resort: 900));
            Assert.AreEqual("900", Hud.Visitors.Resort.Text);
            Assert.AreEqual(grown, Width(Hud.VisitorsPill), Tolerance, "the slot keeps its grown width");

            yield return Show(Status(resort: 100_001));
            Assert.AreEqual(grown, Width(Hud.VisitorsPill), Tolerance, "an equally wide value grows nothing more");
        }

        [UnityTest]
        public IEnumerator ShortFigure_SitsAtTheRightEndOfItsSlot_AndTheTimeStaysLeft()
        {
            yield return NewGameWithFakeSource();
            Assert.AreEqual("7", Hud.Visitors.Slopes.Text);
            var label = Hud.Visitors.Slopes.Label;
            Assert.AreEqual(TextAnchor.MiddleRight, label.resolvedStyle.unityTextAlign, "reserved figures align right");
            var text = label.MeasureTextSize("7", 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
            Assert.Greater(label.layout.width, text * 2f, "the slot is reserved for 00,000, far wider than a 7");

            foreach (var figure in new[] { Hud.Money.Value, Hud.Weather.Temperature, Hud.Weather.SnowTop, Hud.Visitors.Resort })
            {
                Assert.AreEqual(TextAnchor.MiddleRight, figure.Label.resolvedStyle.unityTextAlign, figure.Label.name);
            }

            Assert.AreEqual(TextAnchor.MiddleLeft, Hud.Time.Text.Label.resolvedStyle.unityTextAlign, "the time read-out stays left");
        }

        // ---------- 3.3: Goals badge, notification count ----------

        [UnityTest]
        public IEnumerator GoalsBadge_KeepsTheGoalsPillWidth_From9To10_AndReads99PlusAbove99()
        {
            yield return NewGameWithFakeSource();
            Hud.Goals.ShowCount(9);
            yield return Frames(3);
            Assert.AreEqual("9", Hud.Goals.Badge.text);
            var width = Width(Hud.GoalsPill);

            Hud.Goals.ShowCount(10);
            yield return Frames(3);
            Assert.AreEqual("10", Hud.Goals.Badge.text);
            Assert.AreEqual(width, Width(Hud.GoalsPill), Tolerance, "9 → 10");

            Hud.Goals.ShowCount(120);
            yield return Frames(3);
            Assert.AreEqual("99+", Hud.Goals.Badge.text);
            Assert.AreEqual("99+", GoalsPillController.BadgeText(100));
            Assert.AreEqual("99", GoalsPillController.BadgeText(99));
        }

        [UnityTest]
        public IEnumerator NotificationCount_KeepsThePillWidth_FromNoneTo1To12()
        {
            yield return NewGameWithFakeSource();
            var feed = new PlaceholderNotificationFeed();
            Hud.UseNotifications(feed);
            var history = Hud.Notifications;

            feed.Raise(NotificationSeverity.Info, "First", "Info.");
            history.Acknowledge();
            yield return new WaitForSecondsRealtime(0.5f); // the entry transition
            yield return Frames(3);
            Assert.AreEqual("No new notifications", Hud.Pill.Label.text);
            var width = Width(Hud.NotificationPill);
            Assert.Greater(width, 0f);

            feed.Raise(NotificationSeverity.Info, "Second", "Info.");
            history.EndTakeover();
            yield return Frames(3);
            Assert.AreEqual("1 Unread notification", Hud.Pill.Label.text);
            Assert.AreEqual(width, Width(Hud.NotificationPill), Tolerance, "No new → 1 Unread");

            for (var i = 0; i < 11; i++)
            {
                feed.Raise(NotificationSeverity.Info, "More " + i, "Info.");
            }

            history.EndTakeover();
            yield return Frames(3);
            Assert.AreEqual("12 Unread notifications", Hud.Pill.Label.text);
            Assert.AreEqual(width, Width(Hud.NotificationPill), Tolerance, "1 → 12 Unread");
        }

        [UnityTest]
        public IEnumerator LongTakeoverTitle_EndsInAnEllipsis_AndMovesNoOtherPill()
        {
            yield return NewGameWithFakeSource();
            var feed = new PlaceholderNotificationFeed();
            Hud.UseNotifications(feed);
            feed.Raise(NotificationSeverity.Info, "First", "Info.");
            Hud.Notifications.Acknowledge();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Frames(3);

            var others = new[] { Hud.MoneyPill, Hud.GoalsPill, HudRoot.Q("resort-pill"), Hud.TimePill, Hud.WeatherPill, Hud.VisitorsPill };
            var before = System.Array.ConvertAll(others, e => e.worldBound);

            const string title = "Queue at Dorfbahn valley station is now 16 minutes long and still growing while the lift runs at half speed and nobody knows why";
            feed.Raise(NotificationSeverity.Warning, title, "Details.");
            yield return Frames(4);
            Assert.IsTrue(Hud.Pill.IsTakeover);
            Assert.IsFalse(Hud.Pill.Reserved.Enabled, "the count reservation is suspended in the takeover");
            var label = Hud.Pill.Label;
            var full = label.MeasureTextSize(title, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
            Assert.Less(label.layout.width, full, "the title is cut off (with an ellipsis) instead of widening the bar");
            Assert.AreEqual(TextOverflow.Ellipsis, label.resolvedStyle.textOverflow);
            for (var i = 0; i < others.Length; i++)
            {
                Assert.AreEqual(before[i], others[i].worldBound, others[i].name + " stays where it was");
            }

            Hud.Notifications.Acknowledge();
            yield return Frames(3);
            Assert.IsTrue(Hud.Pill.Reserved.Enabled, "the count reservation is back");
        }
    }
}
