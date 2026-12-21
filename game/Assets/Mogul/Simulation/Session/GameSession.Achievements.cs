using System.Linq;
using Mogul.Simulation.Achievements;
using Mogul.Simulation.Statistics;
using Mogul.Simulation.Time;

namespace Mogul.Simulation.Session
{
    /// <summary>The achievement metrics, counters and season ends of a game (game-play-achievements design §2, §4).</summary>
    public sealed partial class GameSession
    {
        /// <summary>Breakdowns this season, loans repaid and ski-patrol treatments: the counts no other system keeps.</summary>
        public AchievementCounters AchievementCounters { get; } = new AchievementCounters();

        /// <summary>The facts of the last season end this session stepped over; null until one. Read by the season-end checks.</summary>
        [Mogul.Simulation.Saving.NotSaved("Only read at the season end it was made at.")]
        public SeasonEndFacts? LastSeasonEnd { get; private set; }

        /// <summary>The metrics of this game (design §2).</summary>
        [Mogul.Simulation.Saving.NotSaved("Reads the session; rebuilt with it.")]
        private AchievementContext _achievementContext;

        public AchievementContext AchievementContext => _achievementContext ??= AchievementContext.Of(this);

        /// <summary>A lift broke down: one more breakdown this season (wired in <c>CreateMaintenance</c>).</summary>
        private void CountBreakdown(int liftId) => AchievementCounters.SeasonBreakdowns++;

        /// <summary>A rescue ended: a visitor treated by the ski patrol counts, a valley rescue does not (wired in <c>CreateRescue</c>).</summary>
        private void CountRescue(Mogul.Simulation.Rescue.Rescue rescue)
        {
            if (rescue != null && !rescue.Valley)
            {
                AchievementCounters.Rescues++;
            }
        }

        /// <summary>A loan was paid off in full, by its last payment or an early repayment (wired in <c>InitAchievements</c>).</summary>
        private void CountLoanRepaid(Mogul.Simulation.Economy.Banking.Loan loan) => AchievementCounters.LoansRepaid++;

        private void InitAchievements()
        {
            Bank.LoanRepaid += CountLoanRepaid;
        }

        /// <summary>
        /// The facts of the season year that started on 1 November <paramref name="endedStartYear"/> (design §2), read
        /// after the statistics and finance records rolled it over: the lifts that operated in it, its breakdowns, its
        /// profit and the season before's profit. Starts the next season's breakdown count.
        /// </summary>
        private SeasonEndFacts CloseAchievementSeason(int endedStartYear)
        {
            var season = Statistics.Seasons.LastOrDefault(s => s.StartYear == endedStartYear);
            var operated = season == null ? 0 : season.Totals.Lifts.Count(l => l.OperatingMinutes > 0);
            var facts = new SeasonEndFacts(operated, AchievementCounters.SeasonBreakdowns, ProfitOf(endedStartYear) ?? 0L, ProfitOf(endedStartYear - 1));
            AchievementCounters.SeasonBreakdowns = 0;
            return facts;
        }

        /// <summary>Income minus expenses of an earlier season year from the finance history; null when it has none.</summary>
        private long? ProfitOf(int startYear)
        {
            var history = Finance.History.LastOrDefault(h => h.StartYear == startYear);
            return history == null ? (long?)null : history.Income.Sum() - history.Expenses.Sum();
        }

        /// <summary>
        /// The achievement step, after the milestones: at the night that ends a season year (31 October to 1 November)
        /// the season's facts are made for the season-end checks.
        /// </summary>
        private void StepAchievements(long before, long now)
        {
            if (GameCalendar.DayIndexAt(before) == GameCalendar.DayIndexAt(now))
            {
                return;
            }

            var ended = ResortStatistics.SeasonYearOf(GameCalendar.LocalDateTimeAt(before).Date);
            if (ended != ResortStatistics.SeasonYearOf(GameCalendar.LocalDateTimeAt(now).Date))
            {
                LastSeasonEnd = CloseAchievementSeason(ended);
            }
        }
    }
}
