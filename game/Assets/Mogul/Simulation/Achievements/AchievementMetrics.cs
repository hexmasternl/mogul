using System;
using System.Linq;
using Mogul.Simulation.Session;

namespace Mogul.Simulation.Achievements
{
    /// <summary>
    /// What the season that just ended gives the season-end checks (game-play-achievements design §2): the lifts that
    /// operated in it, the breakdowns in it, its profit and the profit of the season before (null when there was none).
    /// </summary>
    public readonly struct SeasonEndFacts
    {
        public SeasonEndFacts(int liftsOperated, int breakdowns, long profit, long? previousProfit)
        {
            LiftsOperated = liftsOperated;
            Breakdowns = breakdowns;
            Profit = profit;
            PreviousProfit = previousProfit;
        }

        /// <summary>Lifts with operating minutes in the ended season.</summary>
        public int LiftsOperated { get; }

        public int Breakdowns { get; }

        /// <summary>Income minus expenses of the ended season year (Taler).</summary>
        public long Profit { get; }

        /// <summary>The profit of the season before the ended one; null when the game had none.</summary>
        public long? PreviousProfit { get; }

        /// <summary>The fewest lifts that must have operated for "no breakdowns" to count.</summary>
        public const int MinLiftsForNoBreakdowns = 3;
    }

    /// <summary>
    /// The per-game counts no other system keeps (design §2): breakdowns in the current season, loans fully repaid and
    /// injured visitors treated by the ski patrol. Saved with the game's achievement state.
    /// </summary>
    public sealed class AchievementCounters
    {
        /// <summary>Lift breakdowns since the current season year started (reset at each season end).</summary>
        public int SeasonBreakdowns { get; set; }

        /// <summary>Bank loans fully repaid in this game.</summary>
        public int LoansRepaid { get; set; }

        /// <summary>Injured visitors treated by the ski patrol in this game (valley rescues do not count).</summary>
        public int Rescues { get; set; }
    }

    /// <summary>
    /// Read-only access to what the metrics measure (design §2), like <c>MilestoneContext</c>. <see cref="Of"/> reads a
    /// session; tests set their own values. Every reader defaults to 0.
    /// </summary>
    public sealed class AchievementContext
    {
        public Func<AchievementLiftKind, int> Lifts { get; set; } = _ => 0;

        public Func<bool> TopStationInSummitBand { get; set; } = () => false;

        public Func<int> Slopes { get; set; } = () => 0;

        public Func<int> BlackSlopes { get; set; } = () => 0;

        public Func<int> DailyVisitors { get; set; } = () => 0;

        public Func<int> SeasonVisitors { get; set; } = () => 0;

        public Func<int> ResortValueStars { get; set; } = () => 0;

        public Func<double> Reputation { get; set; } = () => 0d;

        public Func<long> Balance { get; set; } = () => 0L;

        public Func<int> LoansRepaid { get; set; } = () => 0;

        public Func<bool> AllAreasUnlocked { get; set; } = () => false;

        public Func<bool> AllResearchCompleted { get; set; } = () => false;

        public Func<int> SeasonsCompleted { get; set; } = () => 0;

        public Func<int> Hotels { get; set; } = () => 0;

        public Func<int> Rescues { get; set; } = () => 0;

        /// <summary>A context over a game session: its lifts, slopes, statistics, resort value, bank, areas, research and counters.</summary>
        public static AchievementContext Of(GameSession session) => new AchievementContext
        {
            Lifts = kind => LiftsOf(session, kind),
            TopStationInSummitBand = () => session.ReachesSummit,
            Slopes = () => session.SlopeNetwork.Slopes.Count,
            BlackSlopes = () => session.SlopeNetwork.Slopes.Count(s => s.Colour == Mogul.Simulation.Economy.ResortValue.PisteColour.Black),
            DailyVisitors = () => session.Visitors.DailyVisitors.LastDayCount,
            SeasonVisitors = () => SeasonVisitorsOf(session.Statistics),
            // The last computed value, never a new computation: the build events evaluate mid-build (and while paused),
            // and computing then would leave a stale result the resort value only replaces at the next step.
            ResortValueStars = () => session.ResortValue.LastResult?.Stars ?? 0,
            Reputation = () => session.ResortValue.Reputation.Value,
            Balance = () => session.Ledger.BalanceTaler,
            LoansRepaid = () => session.AchievementCounters.LoansRepaid,
            AllAreasUnlocked = () => session.PlayArea != null && session.PlayArea.Definition.Areas.All(a => session.PlayArea.IsRevealed(a.Id)),
            AllResearchCompleted = () => session.Research.Catalogue.Count > 0 && session.Research.Catalogue.All(p => session.Research.IsInvented(p.Id)),
            SeasonsCompleted = () => session.Finance.History.Count,
            Hotels = () => session.Hotels.Count,
            Rescues = () => session.AchievementCounters.Rescues,
        };

        /// <summary>Built lifts of <paramref name="kind"/> (every lift for <see cref="AchievementLiftKind.Any"/>).</summary>
        public static int LiftsOf(GameSession session, AchievementLiftKind kind) => kind switch
        {
            AchievementLiftKind.TowLift => session.Lifts.TowLifts.Count,
            AchievementLiftKind.FixedGripChairlift => session.Lifts.ChairLifts.Count,
            AchievementLiftKind.DetachableChairlift => session.Lifts.DetachableLifts.Count,
            AchievementLiftKind.Gondola => session.Lifts.GondolaLifts.Count,
            AchievementLiftKind.CableCar => session.Lifts.CableCars.Count,
            _ => session.Lifts.Count,
        };

        /// <summary>Visitor arrivals in the current season year: today so far plus the closed days of the season year.</summary>
        public static int SeasonVisitorsOf(Mogul.Simulation.Statistics.ResortStatistics statistics)
        {
            var season = Mogul.Simulation.Statistics.ResortStatistics.SeasonYearOf(statistics.Today.Date);
            var total = statistics.Today.Arrivals;
            foreach (var day in statistics.Days)
            {
                if (Mogul.Simulation.Statistics.ResortStatistics.SeasonYearOf(day.Date) == season)
                {
                    total += day.Arrivals;
                }
            }

            return total;
        }
    }

    /// <summary>Measures a definition's metric (design §2).</summary>
    public static class AchievementMetrics
    {
        /// <summary>
        /// The metric's value now. Season-end checks read <paramref name="ended"/> and measure 0 without it (they are
        /// evaluated only at the season end); a check that holds measures 1.
        /// </summary>
        public static long Measure(AchievementDefinition definition, AchievementContext context, SeasonEndFacts? ended = null)
        {
            switch (definition.Metric)
            {
                case AchievementMetric.Lifts: return context.Lifts(definition.LiftKind);
                case AchievementMetric.TopStationInSummitBand: return context.TopStationInSummitBand() ? 1 : 0;
                case AchievementMetric.Slopes: return context.Slopes();
                case AchievementMetric.BlackSlopes: return context.BlackSlopes();
                case AchievementMetric.DailyVisitors: return context.DailyVisitors();
                case AchievementMetric.SeasonVisitors: return context.SeasonVisitors();
                case AchievementMetric.ResortValueStars: return context.ResortValueStars();
                case AchievementMetric.Reputation: return (long)Math.Floor(context.Reputation());
                case AchievementMetric.Balance: return context.Balance();
                case AchievementMetric.LoansRepaid: return context.LoansRepaid();
                case AchievementMetric.AllAreasUnlocked: return context.AllAreasUnlocked() ? 1 : 0;
                case AchievementMetric.AllResearchCompleted: return context.AllResearchCompleted() ? 1 : 0;
                case AchievementMetric.SeasonsCompleted: return context.SeasonsCompleted();
                case AchievementMetric.Hotels: return context.Hotels();
                case AchievementMetric.Rescues: return context.Rescues();
                case AchievementMetric.SeasonNoBreakdowns:
                    return ended.HasValue && ended.Value.LiftsOperated >= SeasonEndFacts.MinLiftsForNoBreakdowns && ended.Value.Breakdowns == 0 ? 1 : 0;
                case AchievementMetric.SeasonProfitable:
                    return ended.HasValue && ended.Value.Profit > 0 ? 1 : 0;
                case AchievementMetric.SeasonComeback:
                    return ended.HasValue && ended.Value.Profit > 0 && ended.Value.PreviousProfit is long previous && previous < 0 ? 1 : 0;
                default:
                    throw new ArgumentOutOfRangeException(nameof(definition), definition.Metric, "Unknown achievement metric.");
            }
        }
    }
}
