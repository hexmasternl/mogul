using System;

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

    /// <summary>What an expense was for (game-play-research-panel design §3); bookings without one are <see cref="Other"/>.</summary>
    public enum ExpenseCategory
    {
        Other = 0,

        /// <summary>A research budget instalment.</summary>
        Research = 1,
    }

    /// <summary>
    /// The resort's money (game-play-economy design §3): the only code that changes the balance. Builds go through
    /// <see cref="CanAfford"/> and <see cref="Charge"/>; running costs through <see cref="Book"/>, which may overdraw.
    /// Later expenses (wages, maintenance) and income book through <see cref="Book"/> and <see cref="Receive"/>.
    /// </summary>
    public sealed class Ledger
    {
        public Ledger(long balanceTaler) => BalanceTaler = balanceTaler;

        /// <summary>The balance in whole Taler; may be negative after bookings.</summary>
        public long BalanceTaler { get; private set; }

        /// <summary>Raised after the balance changed, with the new balance.</summary>
        public event Action<long> BalanceChanged;

        /// <summary>Whether <paramref name="quote"/> can be paid: price ≤ balance and balance ≥ 0.</summary>
        public Affordability CanAfford(Quote quote)
        {
            if (quote == null)
            {
                throw new ArgumentNullException(nameof(quote));
            }

            if (BalanceTaler < 0)
            {
                return new Affordability(AffordabilityKind.NegativeBalance, quote.TotalTaler, BalanceTaler);
            }

            return quote.TotalTaler > BalanceTaler
                ? new Affordability(AffordabilityKind.TooExpensive, quote.TotalTaler, BalanceTaler)
                : new Affordability(AffordabilityKind.Ok, quote.TotalTaler, BalanceTaler);
        }

        /// <summary>Takes exactly the quote's total when it is affordable; changes nothing otherwise.</summary>
        public Affordability Charge(Quote quote)
        {
            var check = CanAfford(quote);
            if (check.IsOk && quote.TotalTaler != 0)
            {
                Set(BalanceTaler - quote.TotalTaler);
            }

            return check;
        }

        /// <summary>Raised after an expense was booked through <see cref="Book"/>, with its category and amount (reports, research totals).</summary>
        public event Action<ExpenseCategory, long> Booked;

        /// <summary>Books an expense (running costs, later wages) in <paramref name="category"/>; may take the balance below zero.</summary>
        public void Book(long expenseTaler, ExpenseCategory category = ExpenseCategory.Other)
        {
            if (expenseTaler != 0)
            {
                Set(BalanceTaler - expenseTaler);
                Booked?.Invoke(category, expenseTaler);
            }
        }

        /// <summary>Books income (later ticket sales); a negative amount is an expense.</summary>
        public void Receive(long incomeTaler)
        {
            if (incomeTaler != 0)
            {
                Set(BalanceTaler + incomeTaler);
            }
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
