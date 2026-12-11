using System.Collections;
using Mogul.Simulation.Economy;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Lift passes panel from the Resort menu (lift-pass-pricing spec; game-play-economy task 6.4, play-mode part).</summary>
    public sealed class LiftPassesPanelTests : HudFixture
    {
        private static ResortMenuController Menu => GameUi.ResortMenu;

        private static LiftPassesPanel Panel => GameUi.LiftPasses;

        private static PassPrices Prices => GameUi.Game.PassPrices;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private IEnumerator OpenByTouch(System.Action setUp = null, int width = 1920, int height = 1080)
        {
            yield return NewGame();
            setUp?.Invoke();
            UseClearedScreenSize(width, height);
            yield return Frames(3);
            Click(Menu.Pill, touch: true);
            yield return Settle();
            Assert.IsTrue(Menu.IsOpen, "the menu opened");
            Click(Menu.EntryButton(LiftPassesPanel.EntryId), touch: true);
            yield return Settle();
            Assert.IsTrue(Panel.IsOpen, "the panel opened");
        }

        [UnityTest]
        public IEnumerator Entry_SitsBelowSettings_WithAnIconAndItsLabel()
        {
            yield return NewGame();
            var entries = Menu.Entries;
            var settings = -1;
            var passes = -1;
            for (var i = 0; i < entries.Count; i++)
            {
                settings = entries[i].Id == ResortMenuController.SettingsId ? i : settings;
                passes = entries[i].Id == LiftPassesPanel.EntryId ? i : passes;
            }

            Assert.Greater(passes, settings, "Lift passes comes below Settings (after Save, which the save spec puts right after Settings)");
            Assert.AreEqual("Lift passes", entries[passes].Label);
            Assert.AreEqual(LiftPassesPanel.IconClass, entries[passes].IconClass);
        }

        [UnityTest]
        public IEnumerator Open_ListsTheFivePasses_With44PxControls_AndPricePerDay()
        {
            yield return OpenByTouch();
            Assert.AreEqual("Lift passes", HudRoot.Q<Label>("lift-passes-title").text);
            foreach (var type in PassPrices.Types)
            {
                Assert.AreEqual(type.DefaultPriceTaler, Panel.Draft(type.Id), type.Id);
                Assert.AreEqual(type.DefaultPriceTaler.ToString(), Panel.PriceField(type.Id).value);
                foreach (var button in new[] { Panel.MinusButton(type.Id), Panel.PlusButton(type.Id) })
                {
                    Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(44f), button.name);
                    Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(44f), button.name);
                }
            }

            Assert.AreEqual("Tl 38 / day", Panel.PerDayLabel(PassPrices.FiveDayId).text);
            foreach (var button in new[] { Panel.ApplyButton, Panel.CancelButton })
            {
                Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(44f));
                Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(44f));
            }
        }

        [UnityTest]
        public IEnumerator ThreeTapsOnPlus_AndApply_SetTheOneDayPrice()
        {
            yield return OpenByTouch();
            for (var i = 0; i < 3; i++)
            {
                Click(Panel.PlusButton(PassPrices.OneDayId), touch: true);
            }

            Assert.AreEqual(48, Panel.Draft(PassPrices.OneDayId));
            Assert.AreEqual(45, Prices.Get(PassPrices.OneDayId), "nothing changes before Apply");
            Click(Panel.ApplyButton, touch: true);
            yield return Settle();
            Assert.IsFalse(Panel.IsOpen);
            Assert.AreEqual(48, Prices.Get(PassPrices.OneDayId));
        }

        [UnityTest]
        public IEnumerator Cancel_DropsTheEdits()
        {
            yield return OpenByTouch();
            Click(Panel.MinusButton(PassPrices.SevenDayId), touch: true);
            Panel.PriceField(PassPrices.ThreeDayId).value = "99";
            Click(Panel.CancelButton, touch: true);
            yield return Settle();
            Assert.IsFalse(Panel.IsOpen);
            Assert.AreEqual(250, Prices.Get(PassPrices.SevenDayId));
            Assert.AreEqual(120, Prices.Get(PassPrices.ThreeDayId));

            Click(Menu.Pill, touch: true);
            yield return Settle();
            Click(Menu.EntryButton(LiftPassesPanel.EntryId), touch: true);
            yield return Settle();
            Assert.AreEqual("250", Panel.PriceField(PassPrices.SevenDayId).value, "reopening shows the saved prices");
        }

        [UnityTest]
        public IEnumerator TypingAboveTheLimit_ShowsAndApplies999()
        {
            yield return OpenByTouch();
            Panel.PriceField(PassPrices.OneDayId).value = "1500";
            Assert.AreEqual("999", Panel.PriceField(PassPrices.OneDayId).value);
            Assert.AreEqual(999, Panel.Draft(PassPrices.OneDayId));
            Assert.AreEqual("Tl 999 / day", Panel.PerDayLabel(PassPrices.OneDayId).text);
            Click(Panel.ApplyButton);
            yield return Settle();
            Assert.AreEqual(999, Prices.Get(PassPrices.OneDayId));
        }

        [UnityTest]
        public IEnumerator FocusedPriceField_SuspendsGameShortcuts()
        {
            yield return OpenByTouch();
            var field = Panel.PriceField(PassPrices.ThreeDayId);
            field.Focus();
            yield return Frames(2);
            Assert.IsTrue(App.Ui.IsTextInputFocused, "typing into a price field suspends game keyboard shortcuts");
            Assert.IsTrue(Mogul.Simulation.Viewing.TextInputFocus.Active);
            Click(Panel.CancelButton);
            yield return Settle();
            Assert.IsFalse(App.Ui.IsTextInputFocused, "closing the panel ends it");
        }

        // --- game-play-lift-pass-types-periods 5.1: five passes, the season row, today's price and the sales ---------

        /// <summary>Moves the game to noon of a date (winter: local time is standard time).</summary>
        private static void SetDate(int year, int month, int day) =>
            GameUi.Game.Calendar.Set((long)(new System.DateTime(year, month, day, 12, 0, 0) - Mogul.Simulation.Time.GameClockSettings.Epoch).TotalSeconds);

        [UnityTest]
        public IEnumerator SeasonRow_ShowsItsWorthInDayPasses()
        {
            yield return OpenByTouch();
            Assert.AreEqual(5, PassPrices.Types.Count);
            Assert.AreEqual(450, Panel.Draft(PassPrices.SeasonId));
            Assert.AreEqual("= 10.0 day passes", Panel.PerDayLabel(PassPrices.SeasonId).text);
            Assert.AreEqual("Tl 45 / day", Panel.PerDayLabel(PassPrices.OneDayId).text);
            Click(Panel.PlusButton(PassPrices.OneDayId), touch: true);
            Assert.AreEqual("= 9.8 day passes", Panel.PerDayLabel(PassPrices.SeasonId).text, "follows the 1-day draft");
        }

        [UnityTest]
        public IEnumerator OnAPeakDay_TheOneDayRowShowsTodaysPrice()
        {
            yield return OpenByTouch(() =>
            {
                SetDate(2026, 12, 28);
                Prices.SetPercent(PricePeriod.Peak, 120);
            });
            Assert.AreEqual("Today Tl 54", Panel.TodayPriceLabel(PassPrices.OneDayId).text);
            Assert.AreEqual(DisplayStyle.Flex, Panel.TodayPriceLabel(PassPrices.OneDayId).resolvedStyle.display);
            Assert.AreEqual(string.Empty, Panel.TodayPriceLabel(PassPrices.SeasonId).text, "the season pass ignores periods");
            Prices.SetPercent(PricePeriod.Peak, 100);
        }

        [UnityTest]
        public IEnumerator AtTheBasePrice_NoTodaysPriceIsShown()
        {
            yield return OpenByTouch(() => SetDate(2026, 12, 28));
            Assert.AreEqual(string.Empty, Panel.TodayPriceLabel(PassPrices.OneDayId).text);
            Assert.AreEqual(DisplayStyle.None, Panel.TodayPriceLabel(PassPrices.OneDayId).resolvedStyle.display);
        }

        [UnityTest]
        public IEnumerator SalesCounts_ShowTodayAndThisSeason()
        {
            yield return OpenByTouch(() =>
            {
                var session = GameUi.Game;
                var counts = session.Visitors.PassCounts;
                counts.StartDay(Mogul.Simulation.Visitors.VisitorSystem.DayOf(session.Calendar.GameSeconds),
                    Mogul.Simulation.Visitors.SeasonDemand.SeasonYearOf(session.Calendar.LocalDateTime));
                counts.Add(PassPrices.OneDayId, 120);
                counts.Add(PassPrices.SeasonId, 30);
            });
            Assert.AreEqual("Sold: 120 today \u00b7 120 this season", Panel.SoldLabel(PassPrices.OneDayId).text);
            Assert.AreEqual("Sold: 30 today \u00b7 30 this season", Panel.SoldLabel(PassPrices.SeasonId).text);
            Assert.AreEqual("Sold: 0 today \u00b7 0 this season", Panel.SoldLabel(PassPrices.SevenDayId).text);
        }

        // --- game-play-lift-pass-types-periods 5.2: the Price periods section --------------------------------------

        [UnityTest]
        public IEnumerator FourTapsOnPeakPlus_AndApply_Give120Percent()
        {
            yield return OpenByTouch();
            Assert.AreEqual("100", Panel.PercentField(PricePeriod.Peak).value);
            for (var i = 0; i < 4; i++)
            {
                Click(Panel.PercentPlusButton(PricePeriod.Peak), touch: true);
            }

            Assert.AreEqual(120, Panel.DraftPercent(PricePeriod.Peak));
            Assert.AreEqual(100, Prices.GetPercent(PricePeriod.Peak), "nothing changes before Apply");
            Click(Panel.ApplyButton, touch: true);
            yield return Settle();
            Assert.AreEqual(120, Prices.GetPercent(PricePeriod.Peak));
            Prices.SetPercent(PricePeriod.Peak, 100);
        }

        [UnityTest]
        public IEnumerator Cancel_RestoresEveryPriceAndPercentage()
        {
            yield return OpenByTouch();
            Click(Panel.PercentMinusButton(PricePeriod.Low), touch: true);
            Click(Panel.PercentPlusButton(PricePeriod.Standard), touch: true);
            Panel.PercentField(PricePeriod.Peak).value = "150";
            Click(Panel.PlusButton(PassPrices.SeasonId), touch: true);
            Click(Panel.MinusButton(PassPrices.OneDayId), touch: true);
            Click(Panel.CancelButton, touch: true);
            yield return Settle();
            foreach (var period in PricePeriods.PanelOrder)
            {
                Assert.AreEqual(100, Prices.GetPercent(period), period.ToString());
            }

            Assert.AreEqual(450, Prices.Get(PassPrices.SeasonId));
            Assert.AreEqual(45, Prices.Get(PassPrices.OneDayId));
            Click(Menu.Pill, touch: true);
            yield return Settle();
            Click(Menu.EntryButton(LiftPassesPanel.EntryId), touch: true);
            yield return Settle();
            Assert.AreEqual("100", Panel.PercentField(PricePeriod.Peak).value, "reopening shows the applied values");
            Assert.AreEqual(450, Panel.Draft(PassPrices.SeasonId));
        }

        [UnityTest]
        public IEnumerator On12January_TheLowPeriodRunsUntil31January()
        {
            yield return OpenByTouch(() => SetDate(2027, 1, 12));
            Assert.AreEqual("Today: Low period, until 31 January", Panel.TodayLabel.text);
        }

        [UnityTest]
        public IEnumerator PeriodRows_ShowRangesAndDemandAsText_And44PxButtons()
        {
            yield return OpenByTouch();
            StringAssert.Contains("20 Dec", Panel.PeriodRangesLabel(PricePeriod.Peak).text);
            StringAssert.Contains("80–100 %", Panel.PeriodDemandLabel(PricePeriod.Peak).text, "demand without hover");
            StringAssert.Contains("60 %", Panel.PeriodDemandLabel(PricePeriod.Standard).text);
            foreach (var button in Panel.Buttons)
            {
                Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(44f), button.name);
                Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(44f), button.name);
            }
        }

        [UnityTest]
        public IEnumerator TypingAPercentage_LimitsIt_AndSuspendsGameShortcuts()
        {
            yield return OpenByTouch();
            var field = Panel.PercentField(PricePeriod.Peak);
            field.Focus();
            yield return Frames(2);
            Assert.IsTrue(App.Ui.IsTextInputFocused, "typing a percentage suspends game keyboard shortcuts (the camera keys)");
            Assert.IsTrue(Mogul.Simulation.Viewing.TextInputFocus.Active);
            field.value = "250";
            Assert.AreEqual(200, Panel.DraftPercent(PricePeriod.Peak));
            Assert.AreEqual("200", field.value);
            field.value = "117";
            Assert.AreEqual(115, Panel.DraftPercent(PricePeriod.Peak));
            Click(Panel.CancelButton);
            yield return Settle();
            Assert.IsFalse(App.Ui.IsTextInputFocused);
        }

        // --- game-play-lift-pass-types-periods 5.3: the panel at small screens and the largest UI scale --------------

        private static void AssertInside(Rect outer, Rect inner, string what) =>
            Assert.IsTrue(inner.xMin >= outer.xMin - 1f && inner.xMax <= outer.xMax + 1f && inner.yMin >= outer.yMin - 1f && inner.yMax <= outer.yMax + 1f,
                $"{what}: {inner} is not inside {outer}");

        [UnityTest]
        public IEnumerator AtTheLargestScale_TheBodyScrolls_TheFooterStaysVisible_ClearOfTheHud(
            [Values(1280, 1440)] int width)
        {
            var height = width == 1280 ? 720 : 1080;
            var scales = Mogul.UI.Settings.GameSettings.AllowedUiScales;
            RenderTexture texture = null;
            yield return OpenByTouch(() => App.Settings.Set(App.Settings.Current.WithUiScale(scales[scales.Count - 1])), width, height);
            texture = App.Ui.Panel.targetTexture;
            yield return Frames(4);
            var screen = HudRoot.worldBound;
            var frame = HudRoot.Q("lift-passes-frame").worldBound;
            AssertInside(screen, frame, "the panel stays on screen");
            foreach (var button in new[] { Panel.ApplyButton, Panel.CancelButton })
            {
                AssertInside(frame, button.worldBound, button.name + " inside the panel");
                Assert.GreaterOrEqual(button.worldBound.yMin, Panel.Scroll.worldBound.yMax - 1f, button.name + " sits below the scrolling body");
                Assert.GreaterOrEqual(button.worldBound.height, 43f, button.name);
            }

            foreach (var name in new[] { "hud-top-area", "main-menu", "build", "camera-controls-strip" })
            {
                var e = HudRoot.Q(name);
                if (e != null && e.resolvedStyle.display != DisplayStyle.None && e.worldBound.width > 0f)
                {
                    AssertNoOverlap(frame, e.worldBound, name);
                }
            }

            Capture(texture, $"lift-passes-{width}x{height}-scale{scales[scales.Count - 1]}");
            var viewport = Panel.Scroll.contentViewport.worldBound;
            var content = Panel.Scroll.contentContainer.worldBound;
            if (content.height > viewport.height + 1f)
            {
                Assert.AreEqual(ScrollView.TouchScrollBehavior.Clamped, Panel.Scroll.touchScrollBehavior, "drag and swipe scroll the body");
                var before = Panel.Scroll.scrollOffset.y;
                var wheel = new Event { type = EventType.ScrollWheel, delta = new Vector2(0f, 10f), mousePosition = viewport.center };
                using (var e = WheelEvent.GetPooled(wheel))
                {
                    e.target = Panel.Scroll;
                    Panel.Scroll.SendEvent(e);
                }

                yield return Frames(3);
                Assert.Greater(Panel.Scroll.scrollOffset.y, before, "the mouse wheel scrolls the body");
                Panel.Scroll.scrollOffset = new Vector2(0f, 100000f);
                yield return Frames(3);
                var last = Panel.ParkingPlusButton.worldBound; // the Parking section is last (game-play-parking-lot-upgrade)
                Assert.LessOrEqual(last.yMax, Panel.Scroll.contentViewport.worldBound.yMax + 1f, "the last row scrolls into view");
                Capture(texture, $"lift-passes-{width}x{height}-scale{scales[scales.Count - 1]}-scrolled");
            }
            else
            {
                Assert.AreNotEqual(1280, width, "at 1280 × 720 and the largest scale the body is taller than the room");
            }

            App.Settings.Set(App.Settings.Current.WithUiScale(100));
        }
    }
}
