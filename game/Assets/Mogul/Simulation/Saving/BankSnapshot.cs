using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Economy.Banking;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// The bank (format 34, game-play-bank-loans design §7): the loans, the debt state, the notifications of the current
    /// episode already raised and the collateral register. Older saves have none and migrate on restore: no loans, a count
    /// of 0, a normal status and a register priced from the current price list (see <see cref="BankSaving"/>).
    /// </summary>
    public sealed class BankSnapshot
    {
        public List<LoanSnapshot> Loans = new List<LoanSnapshot>();
        public int NextLoanId = 1;
        public int NegativeDays;
        public int WarningDaysLeft;
        public int CompleteMonths;

        /// <summary>The <see cref="BankWarnings"/> flags of the current episode.</summary>
        public int RaisedWarnings;

        public long NextNotificationId = Bank.FirstNotificationId;

        /// <summary>Everything paid for land and permits.</summary>
        public long LandTaler;

        /// <summary>The build cost per standing structure.</summary>
        public List<CollateralSnapshot> Collateral = new List<CollateralSnapshot>();
    }

    public sealed class LoanSnapshot
    {
        public int Id;

        /// <summary>The <see cref="LoanKind"/> as its number.</summary>
        public int Kind;

        public long AmountTaler;
        public int RateBp;
        public int PaymentsTotal;
        public int PaymentsLeft;
        public long MonthlyPaymentTaler;
        public long RemainingTaler;

        /// <summary>The game date it was paid out, yyyy-MM-dd.</summary>
        public string Taken = "";
    }

    public sealed class CollateralSnapshot
    {
        public int Kind;
        public int Id;
        public long Taler;
    }

    /// <summary>Captures and restores the <see cref="Bank"/>.</summary>
    public static class BankSaving
    {
        private const string DateFormat = "yyyy-MM-dd";

        public static BankSnapshot Capture(Bank bank)
        {
            var s = new BankSnapshot
            {
                NextLoanId = bank.NextLoanId,
                NegativeDays = bank.NegativeDays,
                WarningDaysLeft = bank.WarningDaysLeft,
                CompleteMonths = bank.CompleteMonths,
                RaisedWarnings = (int)bank.RaisedWarnings,
                NextNotificationId = bank.NextNotificationId,
                LandTaler = bank.Collateral.LandTaler,
            };
            foreach (var loan in bank.Loans)
            {
                s.Loans.Add(new LoanSnapshot
                {
                    Id = loan.Id, Kind = (int)loan.Kind, AmountTaler = loan.AmountTaler, RateBp = loan.RateBp, PaymentsTotal = loan.PaymentsTotal,
                    PaymentsLeft = loan.PaymentsLeft, MonthlyPaymentTaler = loan.MonthlyPaymentTaler, RemainingTaler = loan.RemainingTaler,
                    Taken = loan.Taken.ToString(DateFormat, CultureInfo.InvariantCulture),
                });
            }

            foreach (var pair in bank.Collateral.Structures)
            {
                s.Collateral.Add(new CollateralSnapshot { Kind = (int)pair.Key.Kind, Id = pair.Key.Id, Taler = pair.Value });
            }

            return s;
        }

        /// <summary>Restores <paramref name="s"/> into <paramref name="bank"/>; false when there is none (an older save to migrate).</summary>
        public static bool Restore(Bank bank, BankSnapshot s, DateTime fallbackDate)
        {
            bank.Clear();
            if (s == null)
            {
                return false;
            }

            foreach (var l in s.Loans)
            {
                var taken = DateTime.TryParseExact(l.Taken, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : fallbackDate;
                bank.RestoreLoan(new Loan(l.Id, (LoanKind)l.Kind, l.AmountTaler, l.RateBp, l.PaymentsTotal, l.MonthlyPaymentTaler, taken,
                    l.RemainingTaler, l.PaymentsLeft));
            }

            bank.NextLoanId = Math.Max(bank.NextLoanId, s.NextLoanId);
            bank.NegativeDays = s.NegativeDays;
            bank.WarningDaysLeft = s.WarningDaysLeft;
            bank.CompleteMonths = s.CompleteMonths;
            bank.RaisedWarnings = (BankWarnings)s.RaisedWarnings;
            bank.NextNotificationId = Math.Max(Bank.FirstNotificationId, s.NextNotificationId);
            bank.Collateral.AddLand(s.LandTaler);
            foreach (var c in s.Collateral)
            {
                bank.Collateral.Add(new StructureRef((StructureKind)c.Kind, c.Id), c.Taler);
            }

            return true;
        }
    }
}
