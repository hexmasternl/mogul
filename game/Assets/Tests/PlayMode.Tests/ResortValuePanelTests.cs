using System.Collections;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.UI.Hud;
using Mogul.UI.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Resort value entry and panel (resort-value-panel spec; game-resort-value tasks 6.1–6.3).</summary>
    public sealed class ResortValuePanelTests : HudFixture
    {
        private static ResortMenuController Menu => GameUi.ResortMenu;

        private static ResortValuePanel Panel => GameUi.ResortValue;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        private IEnumerator NewOneLiftGame(int width = 1920, int height = 1080)
        {
            yield return NewGame();
            UseClearedScreenSize(width, height);
            Assert.AreEqual(1, SaveFixture.BuildTowLifts(1), "one tow lift on the base map");
            yield return Frames(3);
        }

        private IEnumerator OpenFromTheMenu(bool touch)
        {
            Click(Menu.Pill, touch);
            yield return Settle();
            Assert.IsTrue(Menu.IsOpen, "the menu opened");
            Click(Menu.EntryButton(ResortValuePanel.EntryId), touch);
            yield return Settle();
        }

        [UnityTest]
        public IEnumerator Entry_BelowSettings_44Tall_ClosesTheMenuAndOpensThePanel([Values(false, true)] bool touch)
        {
            yield return NewOneLiftGame();
            var entries = Menu.Entries;
            int settings = -1, value = -1;
            for (var i = 0; i < entries.Count; i++)
            {
                settings = entries[i].Id == ResortMenuController.SettingsId ? i : settings;
                value = entries[i].Id == ResortValuePanel.EntryId ? i : value;
            }

            Assert.Greater(value, settings, "Resort value comes below Settings");
            Assert.AreEqual("Resort value", entries[value].Label);
            Assert.AreEqual(ResortValuePanel.IconClass, entries[value].IconClass);
            Click(Menu.Pill, touch);
            yield return Settle();
            Assert.GreaterOrEqual(Menu.EntryButton(ResortValuePanel.EntryId).worldBound.height, 44f);
            Click(Menu.EntryButton(ResortValuePanel.EntryId), touch);
            yield return Settle();
            Assert.IsFalse(Menu.IsOpen, "choosing the entry closes the menu");
            Assert.IsTrue(Panel.IsOpen, "and opens the panel");
        }

        [UnityTest]
        public IEnumerator ANewOneLiftResort_ShowsUnknown_LiftService_NotAvailableFactors_AndATerrainReason()
        {
            yield return NewOneLiftGame();
            yield return OpenFromTheMenu(true);
            yield return Frames(2);
            StringAssert.Contains("Unknown", Panel.ReputationLabel.text);
            var lift = Panel.FactorText(ResortFactor.LiftService);
            Assert.IsTrue(int.TryParse(lift, out var score) && score > 0, "Lift service shows a score: " + lift);
            foreach (var f in new[] { ResortFactor.PisteQuality, ResortFactor.SnowConditions })
            {
                Assert.AreEqual(ResortValuePanel.NotAvailableText, Panel.FactorText(f), f + ": no grooming or conditions yet");
            }

            foreach (var f in new[] { ResortFactor.Terrain, ResortFactor.FoodAndDrink, ResortFactor.ValueForMoney })
            {
                Assert.AreEqual("0", Panel.FactorText(f), f + ": buildable, so valued, and nothing built yet");
            }

            Assert.GreaterOrEqual(Panel.ReasonTexts.Count, 1);
            StringAssert.Contains("No suitable pistes", Panel.ReasonTexts[0]);
            var result = GameUi.Game.ResortValueView.Result;
            Assert.AreEqual(Mathf.RoundToInt(result.Value).ToString(), Panel.Score.text);
            Assert.AreEqual(result.Stars, Panel.StarsShown);
            StringAssert.StartsWith(result.Label, Panel.ValueLabel.text);
        }

        [UnityTest]
        public IEnumerator At1280x720_AndTheLargestScale_EverythingIsReachable_ClearOfTheHud_With44PxTargets()
        {
            yield return NewOneLiftGame(1280, 720);
            var scales = GameSettings.AllowedUiScales;
            App.Settings.Set(App.Settings.Current.WithUiScale(scales[scales.Count - 1]));
            yield return Frames(4);
            yield return OpenFromTheMenu(false);
            yield return Frames(3);
            var frame = Panel.Frame.worldBound;
            var screen = HudRoot.worldBound;
            AssertInside(screen, frame, "the panel stays on screen");
            foreach (var name in new[] { "hud-top-area", "main-menu", "build", "camera-controls-strip", "debug-stack" })
            {
                var e = HudRoot.Q(name);
                if (e != null && IsShown(e) && e.worldBound.width > 0f)
                {
                    AssertNoOverlap(frame, e.worldBound, name);
                }
            }

            Assert.GreaterOrEqual(Panel.CloseButton.worldBound.width, 44f);
            Assert.GreaterOrEqual(Panel.CloseButton.worldBound.height, 44f);
            for (var f = 0; f < ResortFactors.Count; f++)
            {
                var row = Panel.FactorButton((ResortFactor)f).worldBound;
                Assert.GreaterOrEqual(row.height, 44f, ((ResortFactor)f).ToString());
                Assert.GreaterOrEqual(row.width, 44f, ((ResortFactor)f).ToString());
            }

            Panel.Body.scrollOffset = new Vector2(0f, 100000f);
            yield return Frames(3);
            var viewport = Panel.Body.contentViewport.worldBound;
            var last = Panel.Reasons.worldBound;
            Assert.LessOrEqual(last.yMax, viewport.yMax + 1f, "the last reason can be scrolled into view");
            Assert.GreaterOrEqual(last.yMin, viewport.yMin - 1f);
            App.Settings.Set(App.Settings.Current.WithUiScale(100));
        }

        [UnityTest]
        public IEnumerator CloseButton_TapOutside_AndEscape_CloseThePanel()
        {
            yield return NewOneLiftGame();
            yield return OpenFromTheMenu(true);
            Click(Panel.CloseButton, touch: true);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "Close button");

            yield return OpenFromTheMenu(false);
            Assert.IsTrue(Panel.IsOpen);
            Click(Panel.Container, touch: true); // the screen centre, right of the left-anchored panel
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "tap outside");

            yield return OpenFromTheMenu(false);
            Assert.IsTrue(Panel.IsOpen);
            Send(NavigationCancelEvent.GetPooled(), Panel.Panel);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "Escape");
        }

        [UnityTest]
        public IEnumerator AFactorRow_ExpandsAndCollapses_OnTap([Values(false, true)] bool touch)
        {
            yield return NewOneLiftGame();
            yield return OpenFromTheMenu(touch);
            var row = Panel.FactorButton(ResortFactor.LiftService);
            Assert.IsFalse(Panel.IsExpanded(ResortFactor.LiftService));
            Click(row, touch);
            yield return Frames(2);
            Assert.IsTrue(Panel.IsExpanded(ResortFactor.LiftService));
            Assert.IsTrue(IsShown(Panel.Explanation(ResortFactor.LiftService)));
            StringAssert.Contains("people per hour", Panel.Explanation(ResortFactor.LiftService).text);
            Click(row, touch);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsExpanded(ResortFactor.LiftService));
            Assert.IsFalse(IsShown(Panel.Explanation(ResortFactor.LiftService)));
        }

        [UnityTest]
        public IEnumerator AdvanceNight_UpdatesTheOpenPanel()
        {
            yield return NewOneLiftGame();
            yield return OpenFromTheMenu(false);
            var before = Panel.ReputationLabel.text;
            var refreshes = Panel.Refreshes;
            GameUi.HudDebug.IsOpen = true;
            yield return Frames(2);
            for (var i = 0; i < 8; i++)
            {
                Click(HudRoot.Q<Button>(Mogul.UI.Game.HudDebugPanel.AdvanceNightName), touch: i % 2 == 0);
            }

            yield return Frames(2);
            Assert.IsTrue(Panel.IsOpen);
            Assert.Greater(Panel.Refreshes, refreshes);
            Assert.AreNotEqual(before, Panel.ReputationLabel.text);
            StringAssert.Contains(ResortValuePanel.TrendText(GameUi.Game.ResortValue.Reputation.Trend), Panel.ReputationLabel.text);
            StringAssert.Contains("falling", Panel.ReputationLabel.text,
                "a one-lift resort without slopes is capped at 15 by the Terrain essential, so eight nights lower the reputation of 20 by more than a point");
        }
    }
}
