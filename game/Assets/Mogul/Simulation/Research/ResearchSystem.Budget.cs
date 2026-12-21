using System;
using Mogul.Simulation.Economy;

namespace Mogul.Simulation.Research
{
    /// <summary>The daily instalment and the spending totals (game-play-research-panel design §2, spec research-budget).</summary>
    public sealed partial class ResearchSystem
    {
        /// <summary>The month (year × 12 + month − 1) <see cref="SpentMonthTalerRaw"/> belongs to.</summary>
        private int _spentMonthKey = -1;

        /// <summary>The season year (from 1 November) <see cref="SpentSeasonTalerRaw"/> belongs to.</summary>
        private int _spentSeasonKey = -1;

        /// <summary>Raised once when research becomes paused for lack of money (not again until it has resumed).</summary>
        public event Action ShortOfMoney;

        /// <summary>Money paid in the month of the last instalment (see <see cref="SpentThisMonthTaler"/>).</summary>
        private long SpentMonthTalerRaw { get; set; }

        private long SpentSeasonTalerRaw { get; set; }

        /// <summary>Research money paid in the calendar month of <paramref name="today"/>.</summary>
        public long SpentThisMonthTaler(DateTime today) => MonthKey(today) == _spentMonthKey ? SpentMonthTalerRaw : 0;

        /// <summary>Research money paid in the season year of <paramref name="today"/> (from the most recent 1 November).</summary>
        public long SpentThisSeasonTaler(DateTime today) => SeasonKey(today) == _spentSeasonKey ? SpentSeasonTalerRaw : 0;

        /// <summary>The instalment the current budget pays at the end of <paramref name="date"/>.</summary>
        public long InstalmentTaler(DateTime date) => ResearchBudgetPresets.DailyInstalmentTaler(Budget, date);

        /// <summary>
        /// The day change at the end of <paramref name="date"/> (design §2): pays the instalment from
        /// <paramref name="ledger"/> as a Research expense and turns it into points, or, when the balance can't cover
        /// it, pays nothing and pauses (raising <see cref="ShortOfMoney"/> on the first short day only). At budget None
        /// nothing is paid and no pause is reported. Returns the Taler paid.
        /// </summary>
        public long OnDayEnded(DateTime date, Ledger ledger)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }

            var instalment = InstalmentTaler(date);
            if (instalment <= 0)
            {
                if (PausedForMoney)
                {
                    PausedForMoney = false;
                    Changed?.Invoke();
                }

                Distribute(0); // held points reach projects switched on since (game-play-research-parallel-projects design §2)
                return 0;
            }

            if (ledger.SpendableTaler < instalment)
            {
                if (!PausedForMoney)
                {
                    PausedForMoney = true;
                    ShortOfMoney?.Invoke();
                    RaiseShortOfMoney(instalment);
                    Changed?.Invoke();
                }

                Distribute(0);
                return 0;
            }

            PausedForMoney = false;
            ledger.Book(instalment, Mogul.Simulation.Economy.Finance.FinanceCategory.Research);
            AddSpending(date, instalment);
            Distribute(ResearchBudgetPresets.PointsFor(instalment)); // raises Changed
            return instalment;
        }

        private void AddSpending(DateTime date, long taler)
        {
            var month = MonthKey(date);
            if (month != _spentMonthKey)
            {
                _spentMonthKey = month;
                SpentMonthTalerRaw = 0;
            }

            var season = SeasonKey(date);
            if (season != _spentSeasonKey)
            {
                _spentSeasonKey = season;
                SpentSeasonTalerRaw = 0;
            }

            SpentMonthTalerRaw += taler;
            SpentSeasonTalerRaw += taler;
        }

        private static int MonthKey(DateTime date) => date.Year * 12 + date.Month - 1;

        /// <summary>The year of the most recent 1 November on or before <paramref name="date"/>.</summary>
        private static int SeasonKey(DateTime date) => date.Month >= 11 ? date.Year : date.Year - 1;
    }
}
