using System;

namespace Mogul.Simulation.Economy.Banking
{
    /// <summary>Why a loan exists (game-play-bank-loans design §1). Saved as its number: only append.</summary>
    public enum LoanKind
    {
        /// <summary>Taken by the player in the Bank panel.</summary>
        Voluntary = 0,

        /// <summary>Forced by the bank after 30 days below zero.</summary>
        Rescue = 1,

        /// <summary>All debt in one loan when a bankruptcy warning ran out.</summary>
        Administration = 2,
    }

    /// <summary>The resort's standing with the bank. Saved as its number: only append.</summary>
    public enum DebtStatus
    {
        Normal = 0,
        BankruptcyWarning = 1,
        Administration = 2,
    }

    /// <summary>
    /// One active loan (bank-loans "Taking a voluntary loan"): a fixed monthly annuity payment computed once at payout,
    /// with every amount a stored whole number so a saved and loaded loan takes identical payments.
    /// </summary>
    public sealed class Loan
    {
        /// <param name="remainingTaler">The principal still owed; the amount when null (a new loan).</param>
        /// <param name="paymentsLeft">The payments still to take; all when null (a new loan).</param>
        public Loan(int id, LoanKind kind, long amountTaler, int rateBp, int paymentsTotal, long monthlyPaymentTaler, DateTime taken,
            long? remainingTaler = null, int? paymentsLeft = null)
        {
            Id = id;
            Kind = kind;
            AmountTaler = amountTaler;
            RateBp = rateBp;
            PaymentsTotal = paymentsTotal;
            PaymentsLeft = paymentsLeft ?? paymentsTotal;
            MonthlyPaymentTaler = monthlyPaymentTaler;
            RemainingTaler = remainingTaler ?? amountTaler;
            Taken = taken.Date;
        }

        public int Id { get; }

        public LoanKind Kind { get; }

        /// <summary>The amount paid out.</summary>
        public long AmountTaler { get; }

        /// <summary>The yearly rate in basis points (500 = 5 %).</summary>
        public int RateBp { get; }

        /// <summary>The number of monthly payments of the whole term (12 per season).</summary>
        public int PaymentsTotal { get; }

        public int PaymentsLeft { get; internal set; }

        public long MonthlyPaymentTaler { get; }

        /// <summary>The principal still owed.</summary>
        public long RemainingTaler { get; internal set; }

        /// <summary>The game date the loan was paid out.</summary>
        public DateTime Taken { get; }

        /// <summary>The term in seasons.</summary>
        public int TermSeasons => PaymentsTotal / 12;

        public override string ToString() => $"{Kind} #{Id} {AmountTaler} @{RateBp}bp, {RemainingTaler} left, {PaymentsLeft}/{PaymentsTotal}";
    }
}
