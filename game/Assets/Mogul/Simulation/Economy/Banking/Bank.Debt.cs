using System;
using System.Globalization;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Views;

namespace Mogul.Simulation.Economy.Banking
{
    /// <summary>
    /// The debt rules (debt-rules spec): daily overdraft interest, the count of days below zero with its warnings, the
    /// forced rescue loan, the bankruptcy warning and administration. Judged on the closing balance of the ended day.
    /// </summary>
    public sealed partial class Bank
    {
        public const string OpenBankLabel = "Open Bank";

        public const string NegativeTitle = "Balance below zero";

        public const string NegativeMessage =
            "The balance is negative. Overdraft interest is charged every day and nothing can be built until the balance is above zero again.";

        public const string RescueTitle = "The bank forced a rescue loan";

        public const string BankruptcyTitle = "Bankruptcy warning";

        public const string RecoveredTitle = "Bankruptcy warning lifted";

        public const string AdministrationTitle = "The resort is in administration";

        public const string FreeTitle = "Free of the bank's administration";

        public static string ForcedLoanSoonTitle(int days) => $"The bank will force a loan in {days} days";

        public static string Percent(int rateBp) => (rateBp / 100.0).ToString("0.##", CultureInfo.InvariantCulture) + " %";

        /// <summary>The overdraft interest of one day closed at <paramref name="closingBalance"/>; 0 at zero or above.</summary>
        public long OverdraftInterestTaler(long closingBalance) =>
            closingBalance >= 0 ? 0 : (long)Math.Round(-closingBalance * (decimal)Tuning.OverdraftRateBp / 10_000m / 365m, MidpointRounding.AwayFromZero);

        /// <summary>The rescue loan for the current balance: shortfall plus top-up, rounded up to <see cref="BankTuning.CreditRoundingTaler"/>.</summary>
        public long RescueAmountTaler()
        {
            var need = Math.Max(0, -_ledger.BalanceTaler) + Tuning.RescueTopUpTaler;
            var step = Tuning.CreditRoundingTaler;
            return (need + step - 1) / step * step;
        }

        private bool ApplyDebtRules(long closingBalance, DateTime newDate)
        {
            if (closingBalance >= 0)
            {
                var changed = NegativeDays != 0 || WarningDaysLeft != 0;
                NegativeDays = 0;
                RaisedWarnings = BankWarnings.None;
                if (WarningDaysLeft > 0)
                {
                    WarningDaysLeft = 0;
                    Raise(NotificationSeverity.Info, RecoveredTitle, "The balance is above zero again: the bankruptcy warning has ended.");
                }

                return changed;
            }

            _ledger.Book(OverdraftInterestTaler(closingBalance), FinanceCategory.Loans);
            NegativeDays++;
            if (NegativeDays == 1)
            {
                RaiseOnce(BankWarnings.FirstNegativeDay, NotificationSeverity.Warning, NegativeTitle, NegativeMessage);
            }

            if (WarningDaysLeft > 0)
            {
                WarningDaysLeft--;
                if (WarningDaysLeft == Tuning.FinalWarningDaysLeft)
                {
                    RaiseOnce(BankWarnings.FinalBankruptcyWarning, NotificationSeverity.Urgent, $"{BankruptcyTitle}: {WarningDaysLeft} days left",
                        $"Get the balance above zero within {WarningDaysLeft} days, or the bank takes the resort into administration.");
                }

                if (WarningDaysLeft == 0)
                {
                    EnterAdministration(newDate);
                }

                return true;
            }

            if (NegativeDays == Tuning.SecondWarningDay)
            {
                var left = Tuning.ForcedLoanDay - Tuning.SecondWarningDay;
                RaiseOnce(BankWarnings.ForcedLoanSoon, NotificationSeverity.Warning, ForcedLoanSoonTitle(left),
                    $"The balance has been below zero for {NegativeDays} days. If it is still negative in {left} days, the bank will force a rescue loan.");
            }

            if (NegativeDays == Tuning.ForcedLoanDay)
            {
                RescueOrWarn(newDate);
            }

            return true;
        }

        /// <summary>The forced rescue loan when the bank ceiling allows it, otherwise the bankruptcy warning.</summary>
        private void RescueOrWarn(DateTime newDate)
        {
            var amount = RescueAmountTaler();
            if (OwedTaler + amount <= CeilingTaler)
            {
                var loan = PayOut(LoanKind.Rescue, amount, Tuning.RescueRateBp, Tuning.RescueTermSeasons, newDate);
                NegativeDays = 0;
                RaisedWarnings = BankWarnings.None;
                Raise(NotificationSeverity.Urgent, RescueTitle,
                    $"After {Tuning.ForcedLoanDay} days below zero the bank paid out a rescue loan of {Taler(loan.AmountTaler)} at {Percent(loan.RateBp)} over {loan.TermSeasons} seasons.");
                return;
            }

            WarningDaysLeft = Tuning.BankruptcyWarningDays;
            Raise(NotificationSeverity.Urgent, $"{BankruptcyTitle}: {WarningDaysLeft} days left",
                $"The bank will not lend more. Get the balance above zero within {WarningDaysLeft} days, or the bank takes the resort into administration. No new loans can be taken meanwhile.");
        }

        /// <summary>All remaining principal plus the shortfall becomes one administration loan; the balance becomes 0.</summary>
        private void EnterAdministration(DateTime newDate)
        {
            var owed = OwedTaler;
            var shortfall = Math.Max(0, -_ledger.BalanceTaler);
            _ledger.PayFinancing(owed); // the old loans close: their principal moves into the administration loan
            _loans.Clear();
            var loan = PayOut(LoanKind.Administration, owed + shortfall, Tuning.AdministrationRateBp, Tuning.AdministrationTermSeasons, newDate);
            NegativeDays = 0;
            WarningDaysLeft = 0;
            RaisedWarnings = BankWarnings.None;
            Raise(NotificationSeverity.Urgent, AdministrationTitle,
                $"The bankruptcy warning ran out. All debt, {Taler(loan.AmountTaler)}, is now one administration loan at {Percent(loan.RateBp)} over {loan.TermSeasons} seasons, and the balance is Tl 0. The game goes on; no new loans can be taken until it is repaid.");
        }

        private void OnAdministrationEnded() =>
            Raise(NotificationSeverity.Info, FreeTitle, "The administration loan is repaid: the resort is free of the bank's administration.");

        private void RaiseOnce(BankWarnings flag, NotificationSeverity severity, string title, string message)
        {
            if ((RaisedWarnings & flag) != 0)
            {
                return;
            }

            RaisedWarnings |= flag;
            Raise(severity, title, message);
        }

        private void Raise(NotificationSeverity severity, string title, string message) =>
            Raise(new Notification(NextNotificationId++, severity, title, message, NotificationTime, null, OpenBankLabel, NotificationActions.OpenBank));
    }
}
