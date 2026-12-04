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

        private IEnumerator OpenByTouch()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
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
        public IEnumerator Open_ListsTheFourPasses_With44PxControls_AndPricePerDay()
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
    }
}
