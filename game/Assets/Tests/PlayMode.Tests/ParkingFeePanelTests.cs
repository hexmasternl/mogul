using System.Collections;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Parking section of the Lift passes panel (parking-fees spec; game-play-parking-lot-upgrade 5.1).</summary>
    public sealed class ParkingFeePanelTests : HudFixture
    {
        private static ResortMenuController Menu => GameUi.ResortMenu;

        private static LiftPassesPanel Panel => GameUi.LiftPasses;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private IEnumerator OpenByTouch(System.Action setUp = null, int width = 1920, int height = 1080)
        {
            yield return NewGame();
            setUp?.Invoke();
            UseClearedScreenSize(width, height);
            yield return Frames(3);
            Click(Menu.Pill, touch: true);
            yield return Settle();
            Click(Menu.EntryButton(LiftPassesPanel.EntryId), touch: true);
            yield return Settle();
            Assert.IsTrue(Panel.IsOpen, "the panel opened");
        }

        [UnityTest]
        public IEnumerator TouchOnly_ThreeTapsOnPlus_AndApply_SetTheFee()
        {
            yield return OpenByTouch();
            Assert.AreEqual("Parking", HudRoot.Q<Label>("lift-passes-parking-heading").text);
            Assert.AreEqual(2, Panel.ParkingFeeDraft, "the default fee");
            foreach (var button in new[] { Panel.ParkingMinusButton, Panel.ParkingPlusButton })
            {
                Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(44f), button.name);
                Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(44f), button.name);
            }

            CollectionAssert.Contains(Panel.ParkingSection.Query<Label>().ToList().ConvertAll(l => l.text), LiftPassesPanel.ParkingFeeLabel);
            Panel.Scroll.ScrollTo(Panel.ParkingSection);
            yield return Frames(3);
            for (var i = 0; i < 3; i++)
            {
                Click(Panel.ParkingPlusButton, touch: true);
                yield return null;
            }

            Assert.AreEqual(5, Panel.ParkingFeeDraft);
            Assert.AreEqual(2, GameUi.Game.ParkingFees.FeeTaler, "nothing changes before Apply");
            Click(Panel.ApplyButton, touch: true);
            yield return Settle();
            Assert.IsFalse(Panel.IsOpen);
            Assert.AreEqual(5, GameUi.Game.ParkingFees.FeeTaler);
        }

        [UnityTest]
        public IEnumerator HintFollowsTheLifts()
        {
            yield return OpenByTouch();
            var game = GameUi.Game;
            var expected = (int)System.Math.Round(game.ParkingFees.BaseWillingnessTaler(game.Lifts.Count), System.MidpointRounding.AwayFromZero);
            Assert.AreEqual(LiftPassesPanel.ParkingHintText(expected), Panel.ParkingHintLabel.text);
            Assert.AreEqual("Visitors pay up to about Tl 6", LiftPassesPanel.ParkingHintText((int)System.Math.Round(game.ParkingFees.BaseWillingnessTaler(11))),
                "at 11 lifts");
        }

        [UnityTest]
        public IEnumerator Cancel_KeepsTheFee()
        {
            yield return OpenByTouch();
            Click(Panel.ParkingPlusButton, touch: true);
            yield return null;
            Click(Panel.ParkingPlusButton, touch: true);
            yield return null;
            Assert.AreEqual(4, Panel.ParkingFeeDraft);
            Click(Panel.CancelButton, touch: true);
            yield return Settle();
            Assert.IsFalse(Panel.IsOpen, "the panel closes");
            Assert.AreEqual(2, GameUi.Game.ParkingFees.FeeTaler, "the fee is as it was");
        }

        [UnityTest]
        public IEnumerator Typing80_ShowsAndApplies50_AndSuspendsShortcuts()
        {
            yield return OpenByTouch();
            var field = Panel.ParkingFeeField;
            field.Focus();
            yield return Frames(2);
            Assert.IsTrue(App.Ui.IsTextInputFocused, "typing into the fee field suspends game keyboard shortcuts");
            field.value = "80";
            yield return null;
            Assert.AreEqual("50", field.value);
            Assert.AreEqual(50, Panel.ParkingFeeDraft);
            Click(Panel.ApplyButton);
            yield return Settle();
            Assert.AreEqual(50, GameUi.Game.ParkingFees.FeeTaler);
            Assert.IsFalse(App.Ui.IsTextInputFocused);
        }

        [UnityTest]
        public IEnumerator OpenAtParking_HasTheSectionInView([Values(1280, 1920)] int width)
        {
            var height = width == 1280 ? 720 : 1080;
            var scales = Mogul.UI.Settings.GameSettings.AllowedUiScales;
            yield return NewGame();
            App.Settings.Set(App.Settings.Current.WithUiScale(scales[scales.Count - 1]));
            UseClearedScreenSize(width, height);
            yield return Frames(3);
            ResearchLinks.OpenParkingFee();
            yield return Settle();
            yield return Frames(3);
            Assert.IsTrue(Panel.IsOpen);
            Assert.IsTrue(Panel.ParkingInView, "the Parking section is in view");
            var frame = HudRoot.Q("lift-passes-frame").worldBound;
            Assert.LessOrEqual(frame.yMax, HudRoot.worldBound.yMax + 1f, "the panel still fits at the largest UI scale");
            Assert.GreaterOrEqual(frame.yMin, HudRoot.worldBound.yMin - 1f);
            Click(Panel.CancelButton);
            yield return Settle();
            App.Settings.Set(App.Settings.Current.WithUiScale(100));
        }

        [UnityTest]
        public IEnumerator ParkingFeeButton_InTheLotDetails_OpensTheParkingSection()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            yield return Frames(3);
            var details = new Mogul.UI.Details.ParkingLotDetailsContent(() => GameUi.Game, 1);
            HudRoot.Add(details.Root);
            yield return Frames(2);
            Assert.That(details.ParkingFeeButton.worldBound.height, Is.GreaterThanOrEqualTo(44f));
            Assert.That(details.ParkingFeeButton.worldBound.width, Is.GreaterThanOrEqualTo(44f));
            Click(details.ParkingFeeButton, touch: true);
            yield return Settle();
            yield return Frames(3);
            details.Root.RemoveFromHierarchy();
            Assert.IsTrue(Panel.IsOpen, "the Lift passes panel opens");
            Assert.IsTrue(Panel.ParkingInView, "with the Parking section in view");
            Click(Panel.CancelButton);
            yield return Settle();
        }

        [UnityTest]
        public IEnumerator FinancePanel_ShowsTheParkingRow_WhenFeesWereBooked()
        {
            yield return NewGame();
            var game = GameUi.Game;
            game.Ledger.Receive(90, Mogul.Simulation.Economy.Finance.FinanceCategory.Parking,
                new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.ParkingLot, 1));
            GameUi.Finance.Open();
            yield return Settle();
            Assert.IsNotNull(GameUi.Finance.AmountText(Mogul.Simulation.Economy.Finance.FinanceCategory.Parking), "a Parking row");
            CollectionAssert.Contains(GameUi.Finance.VisibleCategories, Mogul.Simulation.Economy.Finance.FinanceCategory.Parking);
            GameUi.Finance.Close();
            yield return Settle();
        }
    }
}
