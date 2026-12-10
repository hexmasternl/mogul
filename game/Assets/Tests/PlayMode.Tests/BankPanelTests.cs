using System;
using System.Collections;
using Mogul.Simulation.Economy.Banking;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using Mogul.UI.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Finance panel's Bank button and Financing rows, and the Bank panel (bank-panel, finance-panel specs; game-play-bank-loans 6.1-6.5).</summary>
    public sealed class BankPanelTests : HudFixture
    {
        private static BankPanel Panel => GameUi.Bank;

        private static FinancePanel Finance => GameUi.Finance;

        private static Mogul.Simulation.Session.GameSession Session => GameUi.Game;

        private static Bank TheBank => Session.Bank;

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        private IEnumerator NewBankGame(int width = 1920, int height = 1080)
        {
            yield return NewGame();
            UseClearedScreenSize(width, height);
            yield return Frames(3);
            Session.Finance.Clear();
        }

        /// <summary>Puts the game on <paramref name="date"/> with fresh finance records on that date.</summary>
        private static void OnDate(DateTime date)
        {
            Session.Calendar.Set(InspectionSystem.ToGameSeconds(date));
            Session.Finance.Clear();
        }

        /// <summary>Books a build of <paramref name="taler"/>, which raises the collateral by as much, then sets the balance.</summary>
        private static void Collateral(long taler, long balance)
        {
            Session.Ledger.Book(taler, FinanceCategory.Construction, new StructureRef(StructureKind.Lift, 999));
            Session.BalanceTaler = balance;
        }

        private static Loan Restore(int id, LoanKind kind, long amount, long? remaining = null, int? left = null, int rateBp = 500, int payments = 12) =>
            RestoreInto(new Loan(id, kind, amount, rateBp, payments, Annuity.Payment(amount, rateBp, payments), Session.Finance.Date, remaining, left));

        private static Loan RestoreInto(Loan loan)
        {
            TheBank.RestoreLoan(loan);
            return loan;
        }

        private static IEnumerator OpenBank()
        {
            Panel.Open();
            yield return Frames(3);
            Assert.IsTrue(Panel.IsOpen);
        }

        // --- 6.1 the Finance panel -------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator OpenTheBank_FromTheFinancePanel([Values(false, true)] bool touch)
        {
            yield return NewBankGame();
            Finance.Open();
            yield return Frames(3);
            Assert.GreaterOrEqual(Finance.BankButton.worldBound.width, 44f);
            Assert.GreaterOrEqual(Finance.BankButton.worldBound.height, 44f);
            Assert.IsFalse(Finance.BankMarked);
            Click(Finance.BankButton, touch);
            yield return Frames(3);
            Assert.IsFalse(Finance.IsOpen, "the Finance panel closed");
            Assert.IsTrue(Panel.IsOpen, "the Bank panel opened");
        }

        [UnityTest]
        public IEnumerator BankButton_MarkedWhileOverdrawn()
        {
            yield return NewBankGame();
            Session.BalanceTaler = -5_000;
            Finance.Open();
            yield return Frames(2);
            Assert.IsTrue(Finance.BankMarked);
        }

        [UnityTest]
        public IEnumerator AMonthWithALoan_ShowsTheFinancingGroup_OutsideTheResult()
        {
            yield return NewBankGame();
            OnDate(new DateTime(2027, 1, 20, 10, 0, 0));
            Finance.Open();
            yield return Frames(2);
            Assert.IsNull(Finance.FinancingGroup, "no financing: no group");
            Finance.Close();
            Session.Ledger.ReceiveFinancing(1_200_000);
            Session.Ledger.PayFinancing(97_729);
            Finance.Open();
            Finance.SelectPeriod(FinancePeriod.ThisMonth);
            yield return Frames(2);
            Assert.IsNotNull(Finance.FinancingGroup);
            Assert.AreEqual("Tl 1,200,000", Finance.AmountText(FinanceCategory.LoanReceived));
            Assert.AreEqual("Tl 97,729", Finance.AmountText(FinanceCategory.LoanRepaid));
            Assert.AreEqual("Income Tl 0", Finance.IncomeLabel.text);
            Assert.AreEqual("Expenses Tl 0", Finance.ExpensesLabel.text);
            Assert.IsNotNull(Finance.FinancingGroup.Q<Label>("finance-financing-caption"));
        }

        // --- 6.2 opening, summary, status and list -----------------------------------------------------------------------

        [UnityTest]
        public IEnumerator FromANotification_TheDrawerCloses_AndTheBankOpens([Values(false, true)] bool touch)
        {
            yield return NewBankGame();
            Hud.Notifications.Add(new Notification(9_100_001, NotificationSeverity.Warning, Bank.NegativeTitle, Bank.NegativeMessage, 0, null,
                Bank.OpenBankLabel, NotificationActions.OpenBank));
            yield return new WaitForSecondsRealtime(0.5f);
            Click(Hud.Drawer.Pill.TitleButton, touch);
            yield return Frames(3);
            Assert.IsTrue(Hud.Drawer.Queue.IsOpen);
            Assert.AreEqual(Bank.OpenBankLabel, Hud.Drawer.ActionButton.text);
            Click(Hud.Drawer.ActionButton, touch);
            yield return Frames(3);
            Assert.IsFalse(Hud.Drawer.Queue.IsOpen, "the drawer closed");
            Assert.IsTrue(Panel.IsOpen, "the Bank panel opened");
        }

        [UnityTest]
        public IEnumerator SummaryWithOneLoan()
        {
            yield return NewBankGame();
            OnDate(new DateTime(2027, 1, 20, 10, 0, 0));
            Collateral(2_000_000, 300_000);
            Assert.IsTrue(TheBank.TakeLoan(1_200_000, 1).IsOk);
            yield return OpenBank();
            Assert.AreEqual("Available credit Tl 300,000", Panel.CreditLabel.text);
            Assert.AreEqual("Next payment 1 Feb · Tl 102,729", Panel.NextPaymentLabel.text);
            Assert.AreEqual("Owed Tl 1,200,000", Panel.OwedLabel.text);
            Assert.AreEqual("Collateral value Tl 2,000,000", Panel.CollateralLabel.text);
            Assert.AreEqual(BankPanel.HealthyText, Panel.StatusTitle.text);
        }

        [UnityTest]
        public IEnumerator Overdrawn_ShowsTheWarningIcon_TheCount_AndTheBlock()
        {
            yield return NewBankGame();
            Session.BalanceTaler = -10_000;
            TheBank.NegativeDays = 8;
            yield return OpenBank();
            Assert.IsTrue(Panel.StatusIcon.ClassListContains(BankPanel.WarningIconClass));
            Assert.AreEqual(BankPanel.OverdrawnText, Panel.StatusTitle.text);
            Assert.AreEqual("Days below zero: 8 of 30", Panel.StatusDetail.text);
            Assert.IsTrue(IsShown(Panel.StatusBlocked), "building is blocked");
        }

        [UnityTest]
        public IEnumerator BankruptcyWarning_ShowsTheCriticalIcon_AndTheDaysLeft()
        {
            yield return NewBankGame();
            Session.BalanceTaler = -900_000;
            TheBank.WarningDaysLeft = 12;
            yield return OpenBank();
            Assert.IsTrue(Panel.StatusIcon.ClassListContains(BankPanel.CriticalIconClass));
            Assert.AreEqual(BankPanel.BankruptcyText, Panel.StatusTitle.text);
            Assert.AreEqual("12 days left to get above zero", Panel.StatusDetail.text);
            Assert.IsTrue(IsShown(Panel.StatusBlocked));
        }

        [UnityTest]
        public IEnumerator TwoLoans_AreListed_WithKindRatePaymentRemainingAndPaymentsLeft()
        {
            yield return NewBankGame();
            yield return OpenBank();
            Assert.IsNotNull(Panel.LoanList.Q<Label>("bank-no-loans"), "No loans");
            Panel.Close();
            Restore(1, LoanKind.Voluntary, 1_200_000, 1_102_271, 11);
            Restore(2, LoanKind.Rescue, 440_000, rateBp: 1150, payments: 24);
            yield return OpenBank();
            Assert.AreEqual(2, Panel.Rows.Count);
            Assert.AreEqual("Loan · Tl 1,200,000 at 5 %", Panel.Row(1).Title.text);
            Assert.AreEqual("Tl 102,729 a month · Tl 1,102,271 remaining · 11 of 12 payments left", Panel.Row(1).Figures.text);
            StringAssert.StartsWith("Rescue loan · Tl 440,000 at 11.5 %", Panel.Row(2).Title.text);
            StringAssert.Contains("24 of 24 payments left", Panel.Row(2).Figures.text);
        }

        // --- 6.3 the New loan form ---------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Preview_ShowsRatePaymentAndTotalInterest()
        {
            yield return NewBankGame();
            Collateral(2_000_000, 100_000);
            yield return OpenBank();
            Panel.SetAmount(1_200_000);
            Click(Panel.TermButton(5), true);
            Click(Panel.TermButton(1), true);
            yield return Frames(2);
            Assert.AreEqual("Tl 1,200,000", Panel.AmountLabel.text);
            Assert.AreEqual("Rate 5 % a year", Panel.RateLabel.text);
            Assert.AreEqual("Monthly payment Tl 102,729", Panel.PaymentLabel.text);
            Assert.AreEqual("Total interest Tl 32,747", Panel.InterestLabel.text);
            Assert.IsTrue(Panel.TermButton(1).text.StartsWith("✓"), "the chosen term is marked by more than colour");
            Assert.IsFalse(Panel.TermButton(5).text.StartsWith("✓"));
        }

        [UnityTest]
        public IEnumerator LimitsOfTheStepper()
        {
            yield return NewBankGame();
            Restore(1, LoanKind.Voluntary, 200_000);
            Assert.AreEqual(300_000, TheBank.CreditLimitTaler);
            yield return OpenBank();
            Panel.SetAmount(300_000);
            yield return Frames(1);
            Assert.IsFalse(Panel.PlusButton.enabledSelf, "+ stops at the available credit");
            Assert.IsTrue(Panel.MinusButton.enabledSelf);
            Panel.SetAmount(50_000);
            yield return Frames(1);
            Assert.IsFalse(Panel.MinusButton.enabledSelf, "− stops at one step");
        }

        [UnityTest]
        public IEnumerator Cancel_KeepsTheForm_AndConfirm_TakesTheLoan([Values(false, true)] bool touch)
        {
            yield return NewBankGame();
            Session.BalanceTaler = 100_000;
            yield return OpenBank();
            Panel.SetAmount(150_000);
            Click(Panel.TakeButton, touch);
            yield return Frames(2);
            Assert.IsTrue(Panel.ConfirmingTake);
            StringAssert.Contains("Tl 150,000", Panel.TakeConfirmText.text);
            Click(Panel.TakeCancelButton, touch);
            yield return Frames(2);
            Assert.IsFalse(Panel.ConfirmingTake);
            Assert.AreEqual(0, TheBank.Loans.Count);
            Assert.AreEqual(150_000, Panel.Amount, "the form keeps its values");
            Click(Panel.TakeButton, touch);
            yield return Frames(2);
            Click(Panel.TakeConfirmButton, touch);
            yield return Frames(2);
            Assert.AreEqual(1, TheBank.Loans.Count);
            Assert.AreEqual(250_000, Session.BalanceTaler);
            Assert.AreEqual(1, Panel.Rows.Count);
        }

        [UnityTest]
        public IEnumerator DisabledWithAReason_WhenThreeLoansRun()
        {
            yield return NewBankGame();
            for (var i = 1; i <= 3; i++)
            {
                Restore(i, LoanKind.Voluntary, 50_000);
            }

            yield return OpenBank();
            Assert.IsFalse(Panel.TakeButton.enabledSelf);
            Assert.AreEqual("At most 3 loans can run at a time.", Panel.ReasonLabel.text);
            Assert.IsTrue(IsShown(Panel.ReasonLabel));
        }

        [UnityTest]
        public IEnumerator NoNewLoans_DuringAdministration()
        {
            yield return NewBankGame();
            Restore(1, LoanKind.Administration, 1_300_000, rateBp: 1500, payments: 60);
            yield return OpenBank();
            Assert.IsFalse(Panel.TakeButton.enabledSelf);
            Assert.AreEqual(Bank.AdministrationReason, Panel.ReasonLabel.text);
            Assert.AreEqual(BankPanel.AdministrationText, Panel.StatusTitle.text);
        }

        // --- 6.4 repaying from the list ----------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator RepayALoan_WithConfirm([Values(false, true)] bool touch)
        {
            yield return NewBankGame();
            Session.BalanceTaler = 1_500_000;
            Restore(1, LoanKind.Voluntary, 1_200_000, 1_102_271, 11);
            yield return OpenBank();
            Assert.AreEqual("Repay Tl 1,102,271", Panel.Row(1).RepayButton.text);
            Click(Panel.Row(1).RepayButton, touch);
            yield return Frames(2);
            Assert.AreEqual(1, Panel.ConfirmingRepay);
            Assert.IsNotNull(Panel.Row(1).ConfirmButton);
            Click(Panel.Row(1).ConfirmButton, touch);
            yield return Frames(2);
            Assert.AreEqual(0, TheBank.Loans.Count);
            Assert.AreEqual(397_729, Session.BalanceTaler);
            Assert.IsNotNull(Panel.LoanList.Q<Label>("bank-no-loans"));
        }

        [UnityTest]
        public IEnumerator Repay_NotEnoughMoney_IsDisabledWithTheAmountNeeded()
        {
            yield return NewBankGame();
            Session.BalanceTaler = 500_000;
            Restore(1, LoanKind.Voluntary, 1_200_000, 1_102_271, 11);
            yield return OpenBank();
            Assert.IsFalse(Panel.Row(1).RepayButton.enabledSelf);
            Assert.AreEqual("Tl 1,102,271 is needed.", Panel.Row(1).Needed.text);
            Assert.IsTrue(IsShown(Panel.Row(1).Needed));
        }

        // --- 6.5 layout, input and live updates ---------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator At1280x720_AndTheLargestScale_EverythingIsReachable_ClearOfTheHud()
        {
            yield return NewBankGame(1280, 720);
            var scales = GameSettings.AllowedUiScales;
            App.Settings.Set(App.Settings.Current.WithUiScale(scales[scales.Count - 1]));
            yield return Frames(4);
            Restore(1, LoanKind.Voluntary, 300_000);
            Restore(2, LoanKind.Rescue, 200_000, rateBp: 1150, payments: 24);
            yield return OpenBank();
            yield return Frames(3);
            var frame = Panel.Frame.worldBound;
            AssertInside(HudRoot.worldBound, frame, "the panel stays on screen");
            foreach (var name in new[] { "hud-top-area", "main-menu", "build", "camera-controls-strip", "debug-stack" })
            {
                var e = HudRoot.Q(name);
                if (e != null && IsShown(e) && e.worldBound.width > 0f)
                {
                    AssertNoOverlap(frame, e.worldBound, name);
                }
            }

            foreach (var b in new[] { Panel.CloseButton, Panel.MinusButton, Panel.PlusButton, Panel.TermButton(1), Panel.TermButton(5), Panel.TakeButton,
                         Panel.Row(1).RepayButton })
            {
                Assert.GreaterOrEqual(b.worldBound.width, 44f, b.name);
                Assert.GreaterOrEqual(b.worldBound.height, 44f, b.name);
            }

            Panel.Body.scrollOffset = new Vector2(0f, 100000f);
            yield return Frames(3);
            Assert.LessOrEqual(Panel.TakeButton.worldBound.yMax, Panel.Body.contentViewport.worldBound.yMax + 1f, "Take loan can be scrolled into view");
            App.Settings.Set(App.Settings.Current.WithUiScale(100));
        }

        [UnityTest]
        public IEnumerator Keyboard_SubmitOnPlus_RaisesTheAmount()
        {
            yield return NewBankGame();
            yield return OpenBank();
            Assert.AreEqual(50_000, Panel.Amount);
            Panel.PlusButton.Focus();
            Send(NavigationSubmitEvent.GetPooled(), Panel.PlusButton);
            yield return Frames(2);
            Assert.AreEqual(100_000, Panel.Amount);
        }

        [UnityTest]
        public IEnumerator CloseButton_TapOutside_AndEscape_CloseThePanel()
        {
            yield return NewBankGame();
            yield return OpenBank();
            Click(Panel.CloseButton, touch: true);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "Close button");
            yield return OpenBank();
            Click(Panel.Container, touch: true);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "tap outside");
            yield return OpenBank();
            Send(NavigationCancelEvent.GetPooled(), Panel.Panel);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "Escape");
        }

        [UnityTest]
        public IEnumerator PaymentWhileOpen_UpdatesTheRowWithinASecond()
        {
            yield return NewBankGame();
            OnDate(new DateTime(2027, 1, 31, 10, 0, 0));
            Collateral(2_000_000, 2_000_000); // credit limit Tl 1,500,000
            Assert.IsTrue(TheBank.TakeLoan(1_200_000, 1).IsOk);
            var id = TheBank.Loans[0].Id;
            yield return OpenBank();
            StringAssert.Contains("12 of 12 payments left", Panel.Row(id).Figures.text);
            var first = new DateTime(2027, 2, 1);
            var closing = Session.BalanceTaler;
            Session.Finance.OnDayChanged(first, closing, _ => 0);
            TheBank.OnDayChanged(first, closing);
            yield return new WaitForSecondsRealtime(1.4f);
            StringAssert.Contains("Tl 1,102,271 remaining · 11 of 12 payments left", Panel.Row(id).Figures.text);
        }
    }
}
