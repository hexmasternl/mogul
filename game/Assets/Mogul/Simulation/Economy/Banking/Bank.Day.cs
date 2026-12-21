using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.Finance;

namespace Mogul.Simulation.Economy.Banking
{
    public sealed partial class Bank
    {
        /// <summary>
        /// Runs at the game day change right after the finance records rolled (design §2), with the closing balance of
        /// the ended day: the debt rules for that day, then, on the 1st, every loan's payment (loans taken before this
        /// day change only). All bookings fall into the new day.
        /// </summary>
        public void OnDayChanged(DateTime newDate, long closingBalance)
        {
            newDate = newDate.Date;
            var changed = ApplyDebtRules(closingBalance, newDate);
            if (newDate.Day == 1)
            {
                CompleteMonths++;
                changed |= TakePayments(newDate);
            }

            if (changed)
            {
                NotifyChanged();
            }
        }

        /// <summary>One payment of every loan taken before <paramref name="newDate"/>: interest as Loans, principal as Loan repaid.</summary>
        private bool TakePayments(DateTime newDate)
        {
            var any = false;
            foreach (var loan in new List<Loan>(_loans))
            {
                if (loan.Taken >= newDate || loan.PaymentsLeft <= 0)
                {
                    continue;
                }

                var (interest, principal) = Annuity.Split(loan.RemainingTaler, loan.MonthlyPaymentTaler, loan.RateBp, loan.PaymentsLeft == 1);
                _ledger.Book(interest, FinanceCategory.Loans);
                _ledger.PayFinancing(principal);
                loan.RemainingTaler -= principal;
                loan.PaymentsLeft--;
                any = true;
                if (loan.RemainingTaler <= 0 || loan.PaymentsLeft <= 0)
                {
                    Close(loan);
                }
            }

            return any;
        }

        /// <summary>Raised when a loan is paid off in full, by its last payment or an early repayment (game-play-achievements).</summary>
        public event Action<Loan> LoanRepaid;

        /// <summary>Takes a loan off the list; repaying the administration loan ends administration.</summary>
        private void Close(Loan loan)
        {
            _loans.Remove(loan);
            LoanRepaid?.Invoke(loan);
            if (loan.Kind == LoanKind.Administration && !InAdministration)
            {
                OnAdministrationEnded();
            }
        }
    }
}
