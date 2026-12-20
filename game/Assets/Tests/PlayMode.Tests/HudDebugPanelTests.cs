using System.Collections;
using Mogul.Simulation.Views;
using Mogul.UI.Game;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The development HUD controls in the Game scene (game-player-hud task 6.1).</summary>
    public sealed class HudDebugPanelTests : HudFixture
    {
        private static Button Button(string name) => HudRoot.Q<Button>(name);

        [UnityTest]
        public IEnumerator Toggle_ShowsPreviewData_AndOpensThePanel([Values(false, true)] bool touch)
        {
            yield return NewGame();
            var texture = UseClearedScreenSize(1920, 1080);
            yield return Frames(2);

            var preview = HudRoot.Q<Label>(HudDebugPanel.PreviewName);
            Assert.AreEqual("Preview data", preview.text);
            Assert.IsTrue(IsShown(preview), "the placeholder figures are labelled without opening anything");
            Assert.IsFalse(IsShown(HudRoot.Q(HudDebugPanel.PanelName)));

            var toggle = Button(HudDebugPanel.ToggleName);
            Assert.GreaterOrEqual(toggle.layout.height, 44f);
            Click(toggle, touch);
            yield return Frames(2);
            Assert.IsTrue(GameUi.HudDebug.IsOpen);
            foreach (var name in new[] { HudDebugPanel.InfoName, HudDebugPanel.WarningName, HudDebugPanel.UrgentName, HudDebugPanel.MoneyUpName, HudDebugPanel.MoneyDownName })
            {
                var button = Button(name);
                Assert.IsTrue(IsShown(button), name);
                Assert.GreaterOrEqual(button.layout.width, 44f, name);
                Assert.GreaterOrEqual(button.layout.height, 44f, name);
            }

            Capture(texture, "hud-debug-panel");
        }

        [UnityTest]
        public IEnumerator AdvanceNight_RunsTheNightlyUpdate_AndChangesReputation([Values(false, true)] bool touch)
        {
            // game-resort-value task 5.3: a new resort without lifts is worth almost nothing, so its reputation falls.
            yield return NewGame();
            yield return Frames(2);
            GameUi.HudDebug.IsOpen = true;
            yield return Frames(2);
            var service = GameUi.Game.ResortValue;
            var before = service.Reputation.Value;
            var nights = service.NightsRun;
            var button = Button(HudDebugPanel.AdvanceNightName);
            Assert.IsTrue(IsShown(button));
            Assert.GreaterOrEqual(button.layout.height, 44f);
            Click(button, touch);
            yield return null;
            Assert.AreEqual(nights + 1, service.NightsRun);
            Assert.AreNotEqual(before, service.Reputation.Value);
            Assert.Less(service.Reputation.Value, before);
        }

        [UnityTest]
        public IEnumerator RaiseButtons_RaiseEachSeverity_InTheDrawer()
        {
            yield return NewGame();
            yield return Frames(2);
            GameUi.HudDebug.IsOpen = true;
            yield return Frames(2);

            Click(Button(HudDebugPanel.InfoName));
            yield return null;
            Click(Button(HudDebugPanel.WarningName), touch: true);
            yield return null;
            Click(Button(HudDebugPanel.UrgentName));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(3, Hud.Notifications.UnreadCount);
            Assert.AreEqual(NotificationSeverity.Urgent, Hud.Notifications.Latest.Severity, "the latest wins");
            Assert.AreSame(Hud.Notifications.Latest, Hud.Notifications.Takeover, "and takes over the pill");
        }

        [UnityTest]
        public IEnumerator Nudges_MoveTheBalance_AndAnIncreaseFlashes()
        {
            yield return NewGame();
            yield return new WaitForSecondsRealtime(1.1f);
            GameUi.HudDebug.IsOpen = true;
            yield return Frames(2);
            var flashes = Hud.Money.Flashes;
            var start = Hud.Money.Balance;

            // game-ui-debug-money-nudge task 2.1: the labels follow the step, and the spec's label is guarded literally.
            Assert.AreEqual("+" + HudFormat.Taler(HudDebugPanel.Nudge), Button(HudDebugPanel.MoneyUpName).text);
            Assert.AreEqual(HudFormat.Minus + HudFormat.Taler(HudDebugPanel.Nudge), Button(HudDebugPanel.MoneyDownName).text);
            Assert.AreEqual("+Tl 500,000", Button(HudDebugPanel.MoneyUpName).text);
            Assert.AreEqual("\u2212Tl 500,000", Button(HudDebugPanel.MoneyDownName).text);

            Click(Button(HudDebugPanel.MoneyDownName));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(HudFormat.Taler(start - HudDebugPanel.Nudge), Hud.Money.Value.Text);
            Assert.AreEqual(flashes, Hud.Money.Flashes, "spending does not flash");

            yield return new WaitForSecondsRealtime(0.8f);
            Click(Button(HudDebugPanel.MoneyUpName), touch: true);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(HudFormat.Taler(start), Hud.Money.Value.Text);
            Assert.AreEqual(flashes + 1, Hud.Money.Flashes, "income flashes");
        }

        [UnityTest]
        public IEnumerator MoneyButtons_FitThePanel_AtDesktopAndMobileScale([Values(1920, 1280)] int width)
        {
            // game-ui-debug-money-nudge task 2.2: the longer labels keep 44×44 targets, show in full and stay inside the panel.
            yield return NewGame();
            var texture = UseClearedScreenSize(width, width == 1920 ? 1080 : 720);
            yield return Frames(2);
            GameUi.HudDebug.IsOpen = true;
            yield return Frames(3);

            var panel = HudRoot.Q(HudDebugPanel.PanelName).worldBound;
            foreach (var name in new[] { HudDebugPanel.MoneyUpName, HudDebugPanel.MoneyDownName })
            {
                var button = Button(name);
                Assert.IsTrue(IsShown(button), name);
                Assert.GreaterOrEqual(button.layout.width, 44f, name);
                Assert.GreaterOrEqual(button.layout.height, 44f, name);
                var bounds = button.worldBound;
                Assert.IsTrue(bounds.xMin >= panel.xMin - 0.5f && bounds.xMax <= panel.xMax + 0.5f
                    && bounds.yMin >= panel.yMin - 0.5f && bounds.yMax <= panel.yMax + 0.5f,
                    $"{name} {bounds} lies inside the panel {panel}");
                var text = button.MeasureTextSize(button.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                Assert.LessOrEqual(text.x, button.contentRect.width + 0.5f, $"{name}: the label '{button.text}' is not clipped");
            }

            Capture(texture, $"hud-debug-panel-{width}");
        }

        [UnityTest]
        public IEnumerator MinusNudge_BelowTheStep_GoesIntoOverdraft()
        {
            // game-ui-debug-money-nudge task 2.3: Into overdraft.
            yield return NewGame();
            yield return new WaitForSecondsRealtime(1.1f);
            GameUi.HudDebug.IsOpen = true;
            yield return Frames(2);
            var start = Hud.Money.Balance;
            var down = Button(HudDebugPanel.MoneyDownName);
            // The pill refreshes on its own beat, so tap a known number of times and then wait for it.
            var taps = (int)(start / HudDebugPanel.Nudge);
            for (var i = 0; i < taps; i++)
            {
                Click(down);
                yield return Frames(2);
            }

            yield return new WaitForSecondsRealtime(1.1f);
            var below = Hud.Money.Balance;
            Assert.Less(below, HudDebugPanel.Nudge, "the balance is below one step");
            Assert.AreEqual(start - taps * HudDebugPanel.Nudge, below);
            Click(down, touch: true);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.Less(Hud.Money.Balance, 0);
            Assert.AreEqual(HudFormat.Taler(below - HudDebugPanel.Nudge), Hud.Money.Value.Text);
            StringAssert.StartsWith(HudFormat.Minus, Hud.Money.Value.Text, "the pill shows the overdraft as negative");
            Assert.IsTrue(Hud.MoneyPill.ClassListContains(MoneyPillController.NegativeClass), "and marks the pill negative");
        }
    }
}
