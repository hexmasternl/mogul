using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Economy
{
    /// <summary>Why a build can or cannot be paid for (build-costs spec "Cannot build without the money").</summary>
    public enum AffordabilityKind
    {
        Ok,

        /// <summary>The price is more than the balance.</summary>
        TooExpensive,

        /// <summary>The balance is below zero: nothing can be built.</summary>
        NegativeBalance,

        /// <summary>The price shown is no longer the price of the build (the ground or the trees changed): quote again.</summary>
        PriceChanged,

        /// <summary>The item needs a research project that is not invented yet (research-locks): nothing is charged.</summary>
        Locked,
    }

    /// <summary>
    /// The affordability of a quote (design §3): what tools show after placement validity. Text is the UI's job;
    /// this carries the figures it needs.
    /// </summary>
    public readonly struct Affordability
    {
        public Affordability(AffordabilityKind kind, long priceTaler, long balanceTaler)
        {
            Kind = kind;
            PriceTaler = priceTaler;
            BalanceTaler = balanceTaler;
        }

        public AffordabilityKind Kind { get; }

        /// <summary>The price needed.</summary>
        public long PriceTaler { get; }

        /// <summary>The balance at the time of the check.</summary>
        public long BalanceTaler { get; }

        public bool IsOk => Kind == AffordabilityKind.Ok;

        public override string ToString() => $"{Kind} (price {PriceTaler}, balance {BalanceTaler})";
    }

    /// <summary>
    /// The resort's money (game-play-economy design §3): the only code that changes the balance. Builds go through
    /// <see cref="CanAfford"/> and <see cref="Charge"/>; running costs through <see cref="Book"/>, which may overdraw.
    /// Every booking carries a finance category and optionally a structure (game-play-finance-panel).
    /// </summary>
    public sealed class Ledger
    {
        public Ledger(long balanceTaler) => BalanceTaler = balanceTaler;

        /// <summary>The balance in whole Taler; may be negative after bookings.</summary>
        public long BalanceTaler { get; private set; }

        /// <summary>
        /// Sandbox money (sandbox-mode "Money is never charged", game-play-new-game-setup design §5): every booking is
        /// still recorded (<see cref="Booked"/>), but the balance does not move and every quote is affordable.
        /// </summary>
        public bool Unlimited { get; set; }

        /// <summary>What purchases may spend: the balance, or <see cref="long.MaxValue"/> with <see cref="Unlimited"/> money.</summary>
        public long SpendableTaler => Unlimited ? long.MaxValue : BalanceTaler;

        /// <summary>Raised after the balance changed, with the new balance.</summary>
        public event Action<long> BalanceChanged;

        /// <summary>Whether <paramref name="quote"/> can be paid: price ≤ balance and balance ≥ 0.</summary>
        public Affordability CanAfford(Quote quote)
        {
            if (quote == null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            if (Unlimited)
            {
                return new Affordability(AffordabilityKind.Ok, quote.TotalTaler, BalanceTaler);
            }

            if (BalanceTaler < 0)
            {
                return new Affordability(AffordabilityKind.NegativeBalance, quote.TotalTaler, BalanceTaler);
            }

            return quote.TotalTaler > BalanceTaler
                ? new Affordability(AffordabilityKind.TooExpensive, quote.TotalTaler, BalanceTaler)
                : new Affordability(AffordabilityKind.Ok, quote.TotalTaler, BalanceTaler);
        }

        /// <summary>
        /// Takes exactly the quote's total when it is affordable, booked in <paramref name="category"/> (a build:
        /// Construction); changes nothing otherwise.
        /// </summary>
        public Affordability Charge(Quote quote, FinanceCategory category = FinanceCategory.Construction, StructureRef? structure = null)
        {
            var check = CanAfford(quote);
            if (check.IsOk && quote.TotalTaler != 0)
            {
                Apply(FinanceBooking.Expense(quote.TotalTaler, category, structure));
            }

            return check;
        }

        /// <summary>Raised after every booking, with its signed amount, category and structure (finance records, reports).</summary>
        public event Action<FinanceBooking> Booked;

        /// <summary>Books an expense in <paramref name="category"/>; may take the balance below zero.</summary>
        public void Book(long expenseTaler, FinanceCategory category, StructureRef? structure = null)
        {
            if (expenseTaler != 0)
            {
                Apply(FinanceBooking.Expense(expenseTaler, category, structure));
            }
        }

        /// <summary>
        /// Books income in <paramref name="category"/>; with an expense category it is a refund and lowers that expense.
        /// </summary>
        public void Receive(long incomeTaler, FinanceCategory category, StructureRef? structure = null)
        {
            if (incomeTaler != 0)
            {
                Apply(new FinanceBooking(incomeTaler, category, structure));
            }
        }

        /// <summary>A loan paid out (game-play-bank-loans design §5): the balance rises, booked as Loan received, never income.</summary>
        public void ReceiveFinancing(long principalTaler)
        {
            if (principalTaler != 0)
            {
                Apply(new FinanceBooking(principalTaler, FinanceCategory.LoanReceived));
            }
        }

        /// <summary>Loan principal paid back: the balance drops (may go below zero), booked as Loan repaid, never an expense.</summary>
        public void PayFinancing(long principalTaler)
        {
            if (principalTaler != 0)
            {
                Apply(FinanceBooking.Expense(principalTaler, FinanceCategory.LoanRepaid));
            }
        }

        /// <summary>
        /// Books several parts as one change of the balance: <see cref="BalanceChanged"/> is raised once and
        /// <see cref="Booked"/> once per part (running costs: one part per structure).
        /// </summary>
        public void BookMany(IReadOnlyList<FinanceBooking> parts)
        {
            long sum = 0;
            for (var i = 0; i < parts.Count; i++)
            {
                sum += parts[i].Amount;
            }

            if (Unlimited)
            {
                sum = 0; // Sandbox: recorded below, the balance stays
            }

            if (sum != 0)
            {
                BalanceTaler += sum;
            }

            for (var i = 0; i < parts.Count; i++)
            {
                if (parts[i].Amount != 0)
                {
                    Booked?.Invoke(parts[i]);
                }
            }

            if (sum != 0)
            {
                BalanceChanged?.Invoke(BalanceTaler);
            }
        }

        private void Apply(FinanceBooking booking)
        {
            if (!Unlimited)
            {
                Set(BalanceTaler + booking.Amount);
            }

            Booked?.Invoke(booking);
        }

        /// <summary>Sets the balance outright: a restored save, or a test.</summary>
        public void Set(long balanceTaler)
        {
            if (balanceTaler == BalanceTaler)
            {
                return;
            }

            BalanceTaler = balanceTaler;
            BalanceChanged?.Invoke(balanceTaler);
        }
    }
}
