using Mogul.Simulation.Economy.Finance;

namespace Mogul.Simulation.Economy.Banking
{
    public sealed partial class Bank
    {
        /// <summary>The early-repayment fee on <paramref name="loan"/>: the fee share of its remaining principal, rounded.</summary>
        public long RepaymentFeeTaler(Loan loan) =>
            (long)System.Math.Round(loan.RemainingTaler * (decimal)Tuning.EarlyRepaymentFeeBp / 10_000m, System.MidpointRounding.AwayFromZero);

        /// <summary>What repaying <paramref name="loan"/> in full costs now: remaining principal plus the fee.</summary>
        public long RepaymentCostTaler(Loan loan) => loan.RemainingTaler + RepaymentFeeTaler(loan);

        public static string NeededReason(long taler) => $"{Taler(taler)} is needed.";

        /// <summary>Whether loan <paramref name="loanId"/> can be repaid now: the balance covers principal plus fee.</summary>
        public BankResult CanRepay(int loanId)
        {
            var loan = Find(loanId);
            if (loan == null)
            {
                return new BankResult(BankRefusal.NoSuchLoan, "There is no such loan.");
            }

            var cost = RepaymentCostTaler(loan);
            return _ledger.BalanceTaler < cost ? new BankResult(BankRefusal.NotEnoughMoney, NeededReason(cost), loan) : BankResult.Ok(loan);
        }

        /// <summary>
        /// Repays a loan in full (bank-loans "Early repayment"): the principal as Loan repaid, the fee as Loans; no
        /// interest for the rest of the term. Changes nothing when <see cref="CanRepay"/> refuses.
        /// </summary>
        public BankResult Repay(int loanId)
        {
            var check = CanRepay(loanId);
            if (!check.IsOk)
            {
                return check;
            }

            var loan = check.Loan;
            _ledger.PayFinancing(loan.RemainingTaler);
            _ledger.Book(RepaymentFeeTaler(loan), FinanceCategory.Loans);
            loan.RemainingTaler = 0;
            loan.PaymentsLeft = 0;
            Close(loan);
            NotifyChanged();
            return check;
        }
    }
}
