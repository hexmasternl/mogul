using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Mogul.Simulation.Achievements
{
    /// <summary>
    /// The achievements of the game (game-play-achievements design §1, §3): a code-side table like
    /// <c>MilestoneCatalogue</c>. The order is the fixed evaluation order and the order of the Achievements panel. Names,
    /// targets and the list are starting values to tune after playtests; an id is never renamed once shipped.
    /// </summary>
    public static class AchievementCatalogue
    {
        public const string FirstLiftId = "first-lift";
        public const string FirstChairliftId = "first-chairlift";
        public const string FirstDetachableId = "first-detachable";
        public const string FirstGondolaId = "first-gondola";
        public const string FirstCableCarId = "first-cable-car";
        public const string Lifts10Id = "lifts-10";
        public const string SummitId = "summit";
        public const string Slopes20Id = "slopes-20";
        public const string FirstBlackId = "first-black";
        public const string Daily1000Id = "daily-1000";
        public const string Season10000Id = "season-10000";
        public const string Stars5Id = "stars-5";
        public const string Reputation90Id = "reputation-90";
        public const string NoBreakdownsId = "no-breakdowns";
        public const string ProfitableSeasonId = "profitable-season";
        public const string Balance10MId = "balance-10m";
        public const string LoanRepaidId = "loan-repaid";
        public const string FirstHotelId = "first-hotel";
        public const string Rescues100Id = "rescues-100";
        public const string AllAreasId = "all-areas";
        public const string ResearchAllId = "research-all";
        public const string Seasons5Id = "seasons-5";
        public const string ComebackId = "comeback";
        public const string Lifts25Id = "lifts-25";

        /// <summary>The icon id of the badge a locked hidden achievement shows.</summary>
        public const string HiddenIconId = "hidden";

        /// <summary>The launch set (design §3): 24 achievements, two hidden.</summary>
        public static readonly IReadOnlyList<AchievementDefinition> All = new[]
        {
            new AchievementDefinition(FirstLiftId, "Grand opening", "Build your first lift.", AchievementMetric.Lifts, 1),
            new AchievementDefinition(FirstChairliftId, "Off the ground", "Build a fixed-grip chairlift.", AchievementMetric.Lifts, 1,
                liftKind: AchievementLiftKind.FixedGripChairlift),
            new AchievementDefinition(FirstDetachableId, "Detached", "Build a detachable chairlift.", AchievementMetric.Lifts, 1,
                liftKind: AchievementLiftKind.DetachableChairlift),
            new AchievementDefinition(FirstGondolaId, "Cabin fever", "Build a gondola.", AchievementMetric.Lifts, 1, liftKind: AchievementLiftKind.Gondola),
            new AchievementDefinition(FirstCableCarId, "Up in the air", "Build a cable car.", AchievementMetric.Lifts, 1, liftKind: AchievementLiftKind.CableCar),
            new AchievementDefinition(Lifts10Id, "Lift network", "Run 10 lifts in one resort.", AchievementMetric.Lifts, 10),
            new AchievementDefinition(SummitId, "Top of the world", "Build a lift whose top station stands on the summit.", AchievementMetric.TopStationInSummitBand, 1),
            new AchievementDefinition(Slopes20Id, "Piste planner", "Build 20 slopes in one resort.", AchievementMetric.Slopes, 20),
            new AchievementDefinition(FirstBlackId, "Black diamond", "Build a black slope.", AchievementMetric.BlackSlopes, 1),
            new AchievementDefinition(Daily1000Id, "Busy day", "Welcome 1,000 visitors in one day.", AchievementMetric.DailyVisitors, 1000),
            new AchievementDefinition(Season10000Id, "Crowd puller", "Welcome 10,000 visitors in one season.", AchievementMetric.SeasonVisitors, 10_000),
            new AchievementDefinition(Stars5Id, "Five-star resort", "Earn a resort value of 5 stars.", AchievementMetric.ResortValueStars, 5),
            new AchievementDefinition(Reputation90Id, "Household name", "Reach a reputation of 90.", AchievementMetric.Reputation, 90),
            new AchievementDefinition(NoBreakdownsId, "Clockwork", "Run at least 3 lifts for a whole season without a breakdown.",
                AchievementMetric.SeasonNoBreakdowns, 1),
            new AchievementDefinition(ProfitableSeasonId, "In the black", "End a season with a profit.", AchievementMetric.SeasonProfitable, 1),
            new AchievementDefinition(Balance10MId, "Taler tycoon", "Hold Tl 10,000,000 in the bank.", AchievementMetric.Balance, 10_000_000),
            new AchievementDefinition(LoanRepaidId, "Debt free", "Repay a bank loan in full.", AchievementMetric.LoansRepaid, 1),
            new AchievementDefinition(FirstHotelId, "Room with a view", "Build your first hotel.", AchievementMetric.Hotels, 1),
            new AchievementDefinition(Rescues100Id, "Safe hands", "Let the ski patrol treat 100 injured visitors in one resort.", AchievementMetric.Rescues, 100),
            new AchievementDefinition(AllAreasId, "The whole mountain", "Unlock every area of the map.", AchievementMetric.AllAreasUnlocked, 1),
            new AchievementDefinition(ResearchAllId, "Know-how", "Complete every research project.", AchievementMetric.AllResearchCompleted, 1),
            new AchievementDefinition(Seasons5Id, "Old hand", "Run one resort for 5 seasons.", AchievementMetric.SeasonsCompleted, 5),
            new AchievementDefinition(ComebackId, "Comeback", "End a season with a profit after a season with a loss.", AchievementMetric.SeasonComeback, 1,
                hidden: true),
            new AchievementDefinition(Lifts25Id, "Lift empire", "Run 25 lifts in one resort.", AchievementMetric.Lifts, 25, hidden: true),
        };

        /// <summary>The achievement with <paramref name="id"/>, or null.</summary>
        public static AchievementDefinition Find(string id) => All.FirstOrDefault(a => a.Id == id);

        private static readonly Regex KebabCase = new Regex("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant);

        /// <summary>Whether <paramref name="id"/> is lower-case kebab-case ("first-lift", "balance-10m").</summary>
        public static bool IsKebabCase(string id) => id != null && KebabCase.IsMatch(id);

        /// <summary>
        /// The problems of a catalogue (achievements "Catalogue is checked"): duplicate ids, ids that are not kebab-case,
        /// unknown metrics and targets below 1, each naming the offending id. Empty when the catalogue is sound.
        /// </summary>
        public static IReadOnlyList<string> Check(IEnumerable<AchievementDefinition> catalogue)
        {
            var list = catalogue.ToList();
            var problems = new List<string>();
            foreach (var group in list.GroupBy(a => a.Id).Where(g => g.Count() > 1))
            {
                problems.Add($"Duplicate achievement id: {group.Key}");
            }

            foreach (var a in list)
            {
                if (!IsKebabCase(a.Id))
                {
                    problems.Add($"Achievement id is not kebab-case: {a.Id}");
                }

                if (!Enum.IsDefined(typeof(AchievementMetric), a.Metric))
                {
                    problems.Add($"Achievement {a.Id} uses an unknown metric: {(int)a.Metric}");
                }

                if (a.Target < 1)
                {
                    problems.Add($"Achievement {a.Id} has a target below 1: {a.Target}");
                }

                if (!Enum.IsDefined(typeof(AchievementLiftKind), a.LiftKind))
                {
                    problems.Add($"Achievement {a.Id} uses an unknown lift kind: {(int)a.LiftKind}");
                }
            }

            return problems;
        }
    }
}
