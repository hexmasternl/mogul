using System;
using System.Globalization;
using Mogul.Simulation.Economy.Finance;

namespace Mogul.Simulation.Economy.Banking
{
    /// <summary>Why the bank says no (the UI shows <see cref="BankResult.Reason"/>, the same text the simulation uses).</summary>
    public enum BankRefusal
    {
        None,
        InAdministration,
        BankruptcyWarning,
        TooManyLoans,
        UnknownTerm,
        NotAStep,
        NoCredit,
        AboveLimit,
        NotEnoughMoney,
        NoSuchLoan,

        /// <summary>A Sandbox game: loans are not needed.</summary>
        Sandbox,
    }

    /// <summary>The outcome of a bank command, like <see cref="Affordability"/> for builds.</summary>
    public readonly struct BankResult
    {
        public BankResult(BankRefusal refusal, string reason, Loan loan = null)
        {
            Refusal = refusal;
            Reason = reason ?? string.Empty;
            Loan = loan;
        }

        public BankRefusal Refusal { get; }

        /// <summary>The reason as the player reads it; empty when the command can run.</summary>
        public string Reason { get; }

        /// <summary>The loan taken or repaid.</summary>
        public Loan Loan { get; }

        public bool IsOk => Refusal == BankRefusal.None;

        public static BankResult Ok(Loan loan = null) => new BankResult(BankRefusal.None, string.Empty, loan);

        public override string ToString() => IsOk ? "Ok" : $"{Refusal}: {Reason}";
    }

    public sealed partial class Bank
    {
        /// <summary>"Tl 1,102,271" as the simulation writes money in reasons and notifications.</summary>
        public static string Taler(long taler) =>
            (taler < 0 ? "−Tl " : "Tl ") + Math.Abs(taler).ToString("N0", CultureInfo.GetCultureInfo("en-GB"));

        public static string TooManyLoansReason(int max) => $"At most {max} loans can run at a time.";

        public const string AdministrationReason = "No loans are possible during administration.";

        public const string BankruptcyWarningReason = "No loans are possible during a bankruptcy warning.";

        public const string NoCreditReason = "No credit is available.";

        /// <summary>The Bank panel's note and the loan refusal in a Sandbox game (sandbox-mode "No debt in Sandbox").</summary>
        public const string SandboxReason = "Loans are not needed in Sandbox: money is unlimited.";

        /// <summary>Whether any voluntary loan can be taken now (the New loan form's Take loan), with the reason when not.</summary>
        public BankResult CanBorrow()
        {
            if (Disabled)
            {
                return new BankResult(BankRefusal.Sandbox, SandboxReason);
            }

            if (InAdministration)
            {
                return new BankResult(BankRefusal.InAdministration, AdministrationReason);
            }

            if (WarningDaysLeft > 0)
            {
                return new BankResult(BankRefusal.BankruptcyWarning, BankruptcyWarningReason);
            }

            if (VoluntaryLoanCount >= Tuning.MaxVoluntaryLoans)
            {
                return new BankResult(BankRefusal.TooManyLoans, TooManyLoansReason(Tuning.MaxVoluntaryLoans));
            }

            return CreditLimitTaler < Tuning.AmountStepTaler ? new BankResult(BankRefusal.NoCredit, NoCreditReason) : BankResult.Ok();
        }

        /// <summary>Whether a voluntary loan of <paramref name="amountTaler"/> over <paramref name="termSeasons"/> can be taken.</summary>
        public BankResult CanTakeLoan(long amountTaler, int termSeasons)
        {
            var any = CanBorrow();
            if (!any.IsOk)
            {
                return any;
            }

            if (!Tuning.TryGetRate(termSeasons, out _))
            {
                return new BankResult(BankRefusal.UnknownTerm, $"No loan over {termSeasons} seasons is offered.");
            }

            var step = Tuning.AmountStepTaler;
            if (amountTaler < step || amountTaler % step != 0)
            {
                return new BankResult(BankRefusal.NotAStep, $"Choose a multiple of {Taler(step)}.");
            }

            var limit = CreditLimitTaler;
            return amountTaler > limit
                ? new BankResult(BankRefusal.AboveLimit, $"The amount is above the available credit of {Taler(limit)}.")
                : BankResult.Ok();
        }

        /// <summary>
        /// Takes a voluntary loan (bank-loans "Taking a voluntary loan"): the amount is paid out at once as Loan received
        /// and the loan is listed. Changes nothing when <see cref="CanTakeLoan"/> refuses.
        /// </summary>
        public BankResult TakeLoan(long amountTaler, int termSeasons)
        {
            var check = CanTakeLoan(amountTaler, termSeasons);
            if (!check.IsOk)
            {
                return check;
            }

            Tuning.TryGetRate(termSeasons, out var rate);
            return BankResult.Ok(PayOut(LoanKind.Voluntary, amountTaler, rate, termSeasons, _records.Date));
        }

        private Loan PayOut(LoanKind kind, long amountTaler, int rateBp, int termSeasons, DateTime date)
        {
            var payments = termSeasons * Annuity.PaymentsPerSeason;
            var loan = new Loan(NextLoanId++, kind, amountTaler, rateBp, payments, Annuity.Payment(amountTaler, rateBp, payments), date);
            _loans.Add(loan);
            _ledger.ReceiveFinancing(amountTaler);
            NotifyChanged();
            return loan;
        }
    }
}
