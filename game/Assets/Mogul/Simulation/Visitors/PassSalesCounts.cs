using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// How many passes of each type sold today and this season (game-play-lift-pass-types-periods design §5), keyed by
    /// pass id. A stay guest's 7-day + 3-day combination counts one of each; the season pass sale counts every pass sold.
    /// Today's counts reset when the game day changes, both when the season changes.
    /// </summary>
    public sealed class PassSalesCounts
    {
        private readonly SortedDictionary<string, int> _today = new SortedDictionary<string, int>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, int> _season = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>The game day today's counts belong to (-1 before the first sale or day change).</summary>
        public long Day { get; private set; } = -1;

        /// <summary>The season (<see cref="SeasonDemand.SeasonYearOf"/>) the season counts belong to (-1 before the first).</summary>
        public int SeasonYear { get; private set; } = -1;

        public IReadOnlyDictionary<string, int> TodayById => _today;

        public IReadOnlyDictionary<string, int> SeasonById => _season;

        public int Today(string passId) => passId != null && _today.TryGetValue(passId, out var n) ? n : 0;

        public int Season(string passId) => passId != null && _season.TryGetValue(passId, out var n) ? n : 0;

        /// <summary>Moves to <paramref name="day"/> of season <paramref name="seasonYear"/>: a new day zeroes today, a new season both.</summary>
        public void StartDay(long day, int seasonYear)
        {
            if (seasonYear != SeasonYear)
            {
                if (SeasonYear >= 0)
                {
                    _season.Clear();
                }

                SeasonYear = seasonYear;
            }

            if (day != Day)
            {
                _today.Clear();
                Day = day;
            }
        }

        /// <summary>Counts <paramref name="count"/> passes of <paramref name="passId"/>, today and this season.</summary>
        public void Add(string passId, int count = 1)
        {
            if (passId == null || count <= 0)
            {
                return;
            }

            _today[passId] = Today(passId) + count;
            _season[passId] = Season(passId) + count;
        }

        /// <summary>The id of the day pass that covers <paramref name="days"/> days (1 → pass-1d …), or null.</summary>
        public static string DayPassId(int days)
        {
            foreach (var type in Economy.PassPrices.DayPassTypes)
            {
                if (type.Days == days)
                {
                    return type.Id;
                }
            }

            return null;
        }

        /// <summary>Counts every pass of a bought combination (days of each pass).</summary>
        public void AddCombination(int[] passes)
        {
            if (passes == null)
            {
                return;
            }

            foreach (var days in passes)
            {
                Add(DayPassId(days));
            }
        }

        public void Clear()
        {
            _today.Clear();
            _season.Clear();
            Day = -1;
            SeasonYear = -1;
        }

        /// <summary>Restores saved counts (saving).</summary>
        public void Restore(long day, int seasonYear, IReadOnlyDictionary<string, int> today, IReadOnlyDictionary<string, int> season)
        {
            Clear();
            Day = day;
            SeasonYear = seasonYear;
            if (today != null)
            {
                foreach (var pair in today)
                {
                    _today[pair.Key] = pair.Value;
                }
            }

            if (season != null)
            {
                foreach (var pair in season)
                {
                    _season[pair.Key] = pair.Value;
                }
            }
        }
    }
}
