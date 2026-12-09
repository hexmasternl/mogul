using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// Something with a running cost the session does not know by itself (a later staff room, a maintenance building):
    /// registered with <c>GameSession.AddRunningCostSource</c> and asked every step what it costs per game hour right now.
    /// Implementations must not allocate (they run every simulation step). Its cost is booked resort-wide.
    /// </summary>
    public interface IRunningCostSource
    {
        /// <summary>The cost per game hour of what runs now, in Taler (fractions allowed).</summary>
        double RunningCostPerHourTaler(PriceList prices);
    }

    /// <summary>The running cost per game hour of one structure (or, with no structure, of the whole resort) in one finance category.</summary>
    public readonly struct RunningCostRate
    {
        public RunningCostRate(StructureRef? structure, FinanceCategory category, double perHourTaler)
        {
            Structure = structure;
            Category = category;
            PerHourTaler = perHourTaler;
        }

        public StructureRef? Structure { get; }

        public FinanceCategory Category { get; }

        public double PerHourTaler { get; }
    }

    /// <summary>The accrued remainder of one booking part, as saved.</summary>
    public readonly struct RunningCostRemainder
    {
        public RunningCostRemainder(StructureRef? structure, FinanceCategory category, double accruedTaler)
        {
            Structure = structure;
            Category = category;
            AccruedTaler = accruedTaler;
        }

        public StructureRef? Structure { get; }

        public FinanceCategory Category { get; }

        public double AccruedTaler { get; }
    }

    /// <summary>
    /// Hourly running-cost accrual (running-costs spec, game-play-economy design §4, game-play-finance-panel design §3).
    /// Each step adds the step's share of every current hourly rate to that rate's own accrual (one per structure and
    /// category); each time a full game hour has passed, every accrual is booked in whole Taler as one part of one
    /// ledger change and its rounding remainder carries into the next hour, so nothing is lost. A step that crosses
    /// one or more hour boundaries is split at each, so every booking holds exactly its hour.
    /// </summary>
    public sealed class RunningCosts
    {
        public const long SecondsPerHour = 3_600;

        private sealed class Part
        {
            public int Kind;
            public int Id;
            public FinanceCategory Category;
            public double Accrued;

            public int CompareTo(int kind, int id, FinanceCategory category)
            {
                var c = Kind.CompareTo(kind);
                if (c != 0)
                {
                    return c;
                }

                c = Id.CompareTo(id);
                return c != 0 ? c : Category.CompareTo(category);
            }
        }

        private readonly List<Part> _parts = new List<Part>();
        [Mogul.Simulation.Saving.NotSaved("Scratch list for the hourly booking; refilled each hour.")]
        private readonly List<FinanceBooking> _booking = new List<FinanceBooking>();
        [Mogul.Simulation.Saving.NotSaved("Scratch list for the single-rate overload; refilled on each call.")]
        private readonly List<RunningCostRate> _single = new List<RunningCostRate>(1);

        /// <summary>Taler accrued since the last booking, including the carried rounding remainders.</summary>
        public double AccruedTaler
        {
            get
            {
                double sum = 0;
                for (var i = 0; i < _parts.Count; i++)
                {
                    sum += _parts[i].Accrued;
                }

                return sum;
            }
        }

        /// <summary>Game seconds since the last hour boundary (0 to 3,599).</summary>
        public long SecondsIntoHour { get; private set; }

        /// <summary>The amount of the last booking (0 before the first).</summary>
        [Mogul.Simulation.Saving.NotSaved("Information about the last booking only; the next booking replaces it.")]
        public long LastBookedTaler { get; private set; }

        /// <summary>Raised after a booking with the whole Taler booked (the sum of its parts).</summary>
        public event Action<long> Booked;

        /// <summary>The accrual of every part, in a stable order (for saving).</summary>
        public List<RunningCostRemainder> Remainders()
        {
            var list = new List<RunningCostRemainder>(_parts.Count);
            for (var i = 0; i < _parts.Count; i++)
            {
                var p = _parts[i];
                if (p.Accrued != 0)
                {
                    list.Add(new RunningCostRemainder(p.Kind < 0 ? (StructureRef?)null : new StructureRef((StructureKind)p.Kind, p.Id), p.Category, p.Accrued));
                }
            }

            return list;
        }

        /// <summary>
        /// Accrues <paramref name="gameSeconds"/> of game time at <paramref name="ratePerHourTaler"/> (one resort-wide
        /// part) and books every hour completed on the way from <paramref name="ledger"/> (which may go below zero).
        /// </summary>
        public void Accrue(long gameSeconds, double ratePerHourTaler, Ledger ledger)
        {
            _single.Clear();
            _single.Add(new RunningCostRate(null, FinanceCategory.RunningCosts, ratePerHourTaler));
            Accrue(gameSeconds, _single, ledger);
        }

        /// <summary>Accrues <paramref name="gameSeconds"/> at the given per-structure <paramref name="rates"/> and books each completed hour.</summary>
        public void Accrue(long gameSeconds, IReadOnlyList<RunningCostRate> rates, Ledger ledger)
        {
            if (gameSeconds <= 0)
            {
                return;
            }

            var remaining = gameSeconds;
            while (SecondsIntoHour + remaining >= SecondsPerHour)
            {
                var part = SecondsPerHour - SecondsIntoHour;
                AccrueSeconds(rates, part);
                remaining -= part;
                SecondsIntoHour = 0;
                BookHour(ledger);
            }

            AccrueSeconds(rates, remaining);
            SecondsIntoHour += remaining;
        }

        /// <summary>Sets the state from an older save: one remainder, resort-wide.</summary>
        public void Restore(double accruedTaler, long secondsIntoHour)
        {
            _parts.Clear();
            if (accruedTaler != 0)
            {
                Find(-1, 0, FinanceCategory.RunningCosts).Accrued = accruedTaler;
            }

            SecondsIntoHour = Wrap(secondsIntoHour);
        }

        /// <summary>Sets the state from a save: the remainder of every part and the position in the hour.</summary>
        public void Restore(IEnumerable<RunningCostRemainder> remainders, long secondsIntoHour)
        {
            _parts.Clear();
            foreach (var r in remainders)
            {
                Find(r.Structure.HasValue ? (int)r.Structure.Value.Kind : -1, r.Structure?.Id ?? 0, r.Category).Accrued += r.AccruedTaler;
            }

            SecondsIntoHour = Wrap(secondsIntoHour);
        }

        private static long Wrap(long seconds) => ((seconds % SecondsPerHour) + SecondsPerHour) % SecondsPerHour;

        private void AccrueSeconds(IReadOnlyList<RunningCostRate> rates, long seconds)
        {
            if (seconds <= 0)
            {
                return;
            }

            for (var i = 0; i < rates.Count; i++)
            {
                var r = rates[i];
                var p = Find(r.Structure.HasValue ? (int)r.Structure.Value.Kind : -1, r.Structure?.Id ?? 0, r.Category);
                p.Accrued += r.PerHourTaler / SecondsPerHour * seconds;
            }
        }

        private Part Find(int kind, int id, FinanceCategory category)
        {
            int lo = 0, hi = _parts.Count - 1;
            while (lo <= hi)
            {
                var mid = (lo + hi) >> 1;
                var c = _parts[mid].CompareTo(kind, id, category);
                if (c == 0)
                {
                    return _parts[mid];
                }

                if (c < 0)
                {
                    lo = mid + 1;
                }
                else
                {
                    hi = mid - 1;
                }
            }

            var added = new Part { Kind = kind, Id = id, Category = category };
            _parts.Insert(lo, added);
            return added;
        }

        private void BookHour(Ledger ledger)
        {
            _booking.Clear();
            long total = 0;
            for (var i = 0; i < _parts.Count; i++)
            {
                var p = _parts[i];
                var amount = (long)Math.Round(p.Accrued, MidpointRounding.AwayFromZero);
                p.Accrued -= amount;
                if (amount != 0)
                {
                    total += amount;
                    _booking.Add(FinanceBooking.Expense(amount, p.Category, p.Kind < 0 ? (StructureRef?)null : new StructureRef((StructureKind)p.Kind, p.Id)));
                }
            }

            LastBookedTaler = total;
            ledger.BookMany(_booking);
            Booked?.Invoke(total);
        }
    }
}
