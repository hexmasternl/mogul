using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Views;

namespace Mogul.Simulation.Economy.Banking
{
    /// <summary>
    /// The bank (game-play-bank-loans design §1): the resort's loans, the days below zero and the debt status, and the
    /// collateral the bank lends against. Driven by the game day change after the finance records; every number comes
    /// from <see cref="BankTuning"/>. Dates come from simulated game time only, never from the frame rate or game speed.
    /// </summary>
    public sealed partial class Bank : INotificationFeed
    {
        /// <summary>The first id bank notifications use (milestones start at 5,000,000).</summary>
        public const long FirstNotificationId = 6_000_000;

        [Mogul.Simulation.Saving.NotSaved("The session's ledger, saved as Economy.BalanceTaler.")]
        private readonly Ledger _ledger;

        [Mogul.Simulation.Saving.NotSaved("The session's finance records, saved as Finance.")]
        private readonly FinanceRecords _records;
        private readonly List<Loan> _loans = new List<Loan>();

        public Bank(Ledger ledger, FinanceRecords records, BankTuning tuning)
        {
            _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            _records = records ?? throw new ArgumentNullException(nameof(records));
            Tuning = tuning ?? BankTuning.Default;
            Collateral = new CollateralRegister(ledger);
        }

        /// <summary>The build costs of the standing structures and the land paid: what the bank lends against.</summary>
        public CollateralRegister Collateral { get; }

        /// <summary>The bank's numbers (the balance file's <c>bank</c> section).</summary>
        [Mogul.Simulation.Saving.NotSaved("A rule of the game (balance.json), the same in every game; not player state.")]
        public BankTuning Tuning { get; set; }

        /// <summary>Raised after a loan, the count or the status changed (the Bank panel refreshes).</summary>
        public event Action Changed;

        public event Action<Notification> Raised;

        /// <summary>The active loans in the order they were taken.</summary>
        public IReadOnlyList<Loan> Loans => _loans;

        /// <summary>The id the next loan gets.</summary>
        public int NextLoanId { get; set; } = 1;

        /// <summary>The consecutive game days that closed below zero ("Days below zero").</summary>
        public int NegativeDays { get; set; }

        /// <summary>The days left of a running bankruptcy warning; 0 when none runs.</summary>
        public int WarningDaysLeft { get; set; }

        /// <summary>The complete game months since the game started (the profit term of the credit limit averages up to 3).</summary>
        public int CompleteMonths { get; set; }

        /// <summary>The notifications of the current debt episode already raised (<see cref="BankWarnings"/> flags).</summary>
        public BankWarnings RaisedWarnings { get; set; }

        /// <summary>The next notification id (saved, so ids stay unique after loading).</summary>
        public long NextNotificationId { get; set; } = FirstNotificationId;

        /// <summary>The game time stamped on notifications; the session sets it before each day change.</summary>
        [Mogul.Simulation.Saving.NotSaved("Set from the calendar before each day change.")]
        public double NotificationTime { get; set; }

        /// <summary>Whether an administration loan is active.</summary>
        public bool InAdministration
        {
            get
            {
                foreach (var loan in _loans)
                {
                    if (loan.Kind == LoanKind.Administration)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>A running bankruptcy warning first, then administration, otherwise normal.</summary>
        public DebtStatus Status => WarningDaysLeft > 0 ? DebtStatus.BankruptcyWarning : InAdministration ? DebtStatus.Administration : DebtStatus.Normal;

        /// <summary>The principal still owed on all loans.</summary>
        public long OwedTaler
        {
            get
            {
                long sum = 0;
                foreach (var loan in _loans)
                {
                    sum += loan.RemainingTaler;
                }

                return sum;
            }
        }

        /// <summary>The number of active voluntary loans.</summary>
        public int VoluntaryLoanCount
        {
            get
            {
                var n = 0;
                foreach (var loan in _loans)
                {
                    if (loan.Kind == LoanKind.Voluntary)
                    {
                        n++;
                    }
                }

                return n;
            }
        }

        /// <summary>The loan with <paramref name="id"/>, or null.</summary>
        public Loan Find(int id) => _loans.Find(l => l.Id == id);

        /// <summary>Forgets every loan and the debt state (a new game, or a load without bank state).</summary>
        public void Clear()
        {
            _loans.Clear();
            NextLoanId = 1;
            NegativeDays = 0;
            WarningDaysLeft = 0;
            CompleteMonths = 0;
            RaisedWarnings = BankWarnings.None;
            Collateral.Clear();
            NotifyChanged();
        }

        /// <summary>Puts a saved loan back as it was (a restored save, or a test); its id must be below <see cref="NextLoanId"/>.</summary>
        public void RestoreLoan(Loan loan)
        {
            _loans.Add(loan ?? throw new ArgumentNullException(nameof(loan)));
            NextLoanId = Math.Max(NextLoanId, loan.Id + 1);
        }

        private void NotifyChanged() => Changed?.Invoke();

        private void Raise(Notification notification) => Raised?.Invoke(notification);
    }

    /// <summary>The debt notifications of one episode already raised, so none is raised twice (saved as a number).</summary>
    [Flags]
    public enum BankWarnings
    {
        None = 0,
        FirstNegativeDay = 1,
        ForcedLoanSoon = 2,
        FinalBankruptcyWarning = 4,
    }
}
