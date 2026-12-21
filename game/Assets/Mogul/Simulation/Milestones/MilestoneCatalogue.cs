using System;
using System.Collections.Generic;
using System.Linq;

namespace Mogul.Simulation.Milestones
{
    /// <summary>
    /// The milestones of the game (game-play-milestones design §1, §8): a code-side table like <c>HotelCatalogue</c>.
    /// A new milestone of a known metric is one row. The order is the fixed evaluation order.
    /// </summary>
    public static class MilestoneCatalogue
    {
        public const string FirstLiftId = "first-lift";
        public const string FirstSlopeId = "first-slope";
        public const string Visitors100Id = "visitors-100";
        public const string Lifts3Id = "lifts-3";
        public const string Stars3Id = "stars-3";
        public const string Visitors1000Id = "visitors-1000";
        public const string Chairlift2200Id = "chairlift-2200";
        public const string Stars4Id = "stars-4";

        /// <summary>The starting set (design §8). Reward amounts are starting values to tune.</summary>
        public static readonly IReadOnlyList<MilestoneDefinition> All = new[]
        {
            new MilestoneDefinition(FirstLiftId, "Open your first lift", MilestoneMetric.Lifts, 1, new TalerGrant(25_000)),
            new MilestoneDefinition(FirstSlopeId, "Build your first slope", MilestoneMetric.Slopes, 1, new TalerGrant(25_000)),
            new MilestoneDefinition(Visitors100Id, "Reach 100 daily visitors", MilestoneMetric.DailyVisitors, 100, new TalerGrant(50_000), FirstLiftId),
            new MilestoneDefinition(Lifts3Id, "Build 3 lifts", MilestoneMetric.Lifts, 3, new TalerGrant(100_000), FirstLiftId),
            new MilestoneDefinition(Stars3Id, "Earn 3 stars", MilestoneMetric.ResortValueStars, 3, new ReputationBoost(3), FirstSlopeId),
            new MilestoneDefinition(Visitors1000Id, "Reach 1,000 daily visitors", MilestoneMetric.DailyVisitors, 1000, new TalerGrant(250_000), Visitors100Id),
            new MilestoneDefinition(Chairlift2200Id, "Build a chairlift to 2,200 m", MilestoneMetric.HighestTopStation, 2200, new TalerGrant(250_000), Lifts3Id,
                MilestoneLiftKind.Chairlift),
            new MilestoneDefinition(Stars4Id, "Earn 4 stars", MilestoneMetric.ResortValueStars, 4, new ReputationBoost(5), Stars3Id),
        };

        /// <summary>
        /// The milestones of a game on the map with <paramref name="profile"/> (game-play-map-selection 6.1): the chairlift
        /// milestone asks for a top station 1,000 m above the valley floor, at most the summit band (2,200 m on the base map,
        /// as in <see cref="All"/>), so it can be reached on the low range and is no easier on the glacier range. Its id stays <see cref="Chairlift2200Id"/>, which
        /// saves store.
        /// </summary>
        public static IReadOnlyList<MilestoneDefinition> For(Mogul.Simulation.Terrain.MapProfile profile)
        {
            if (profile == null)
            {
                return All;
            }

            var target = (long)Math.Round(Math.Min(profile.ValleyFloor + ChairliftRise, profile.SummitBand));
            return All.Select(m => m.Id != Chairlift2200Id || m.Target == target ? m
                : new MilestoneDefinition(m.Id, ChairliftTitle(target), m.Metric, target, m.Reward, m.PrerequisiteId, m.LiftKind)).ToArray();
        }

        /// <summary>How far above the valley floor the chairlift milestone's top station stands (2,200 − 1,200 m on the base map).</summary>
        public const float ChairliftRise = 1000f;

        /// <summary>"Build a chairlift to 2,200 m".</summary>
        public static string ChairliftTitle(long altitude) =>
            "Build a chairlift to " + altitude.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " m";

        /// <summary>The milestone with <paramref name="id"/>, or null.</summary>
        public static MilestoneDefinition Find(string id) => All.FirstOrDefault(m => m.Id == id);

        /// <summary>
        /// The problems of a catalogue (resort-milestones "Catalogue is checked"): duplicate ids, prerequisites that do not
        /// exist and prerequisite cycles, each naming the offending ids. Empty when the catalogue is sound.
        /// </summary>
        public static IReadOnlyList<string> Check(IEnumerable<MilestoneDefinition> catalogue)
        {
            var list = catalogue.ToList();
            var problems = new List<string>();
            foreach (var group in list.GroupBy(m => m.Id).Where(g => g.Count() > 1))
            {
                problems.Add($"Duplicate milestone id: {group.Key}");
            }

            var byId = list.GroupBy(m => m.Id).ToDictionary(g => g.Key, g => g.First());
            foreach (var m in list.Where(m => m.PrerequisiteId != null && !byId.ContainsKey(m.PrerequisiteId)))
            {
                problems.Add($"Milestone {m.Id} has an unknown prerequisite: {m.PrerequisiteId}");
            }

            var reported = new HashSet<string>();
            foreach (var start in byId.Values)
            {
                var path = new List<string>();
                var current = start;
                while (current != null && !path.Contains(current.Id))
                {
                    path.Add(current.Id);
                    current = current.PrerequisiteId != null && byId.TryGetValue(current.PrerequisiteId, out var next) ? next : null;
                }

                if (current == null)
                {
                    continue;
                }

                var loop = path.Skip(path.IndexOf(current.Id)).OrderBy(id => id, System.StringComparer.Ordinal).ToList();
                if (reported.Add(string.Join(",", loop)))
                {
                    problems.Add($"Prerequisite cycle: {string.Join(" -> ", loop)}");
                }
            }

            return problems;
        }
    }
}
