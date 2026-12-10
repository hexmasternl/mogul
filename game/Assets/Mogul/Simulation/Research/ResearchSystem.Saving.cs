using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Saving;

namespace Mogul.Simulation.Research
{
    /// <summary>Saving research (game-play-research-panel design §9, research-projects "Research state is saved").</summary>
    public sealed partial class ResearchSystem
    {
        public ResearchSnapshot Capture() => new ResearchSnapshot
        {
            Budget = Budget.ToString(),
            Active = ActiveId ?? string.Empty,
            Queue = new List<string>(_queue),
            Points = _points.Where(p => p.Value > 0).OrderBy(p => p.Key, StringComparer.Ordinal)
                .Select(p => new ResearchPointsSnapshot { Id = p.Key, Points = p.Value }).ToList(),
            Unassigned = UnassignedPoints,
            Invented = new List<string>(_invented),
            PausedForMoney = PausedForMoney,
            SpentMonthKey = _spentMonthKey,
            SpentMonthTaler = SpentMonthTalerRaw,
            SpentSeasonKey = _spentSeasonKey,
            SpentSeasonTaler = SpentSeasonTalerRaw,
            NextNotificationId = NextNotificationId,
        };

        /// <summary>
        /// Replaces the state with <paramref name="snapshot"/> (null: a new game's); raises <see cref="Changed"/>. Ids that are
        /// not a node of the tree (such as the removed <c>research.lifts.tbar</c>) are dropped from the invented, active,
        /// queued and points entries (game-play-tbar-start-lift design §4).
        /// </summary>
        public void Restore(ResearchSnapshot snapshot)
        {
            snapshot ??= ResearchSnapshot.Empty;
            Budget = Enum.TryParse<ResearchBudget>(snapshot.Budget, out var budget) ? budget : ResearchBudget.None;
            _points.Clear();
            foreach (var p in snapshot.Points ?? new List<ResearchPointsSnapshot>())
            {
                if (!string.IsNullOrEmpty(p.Id) && Find(p.Id) != null) // a removed node's points are dropped (game-play-tbar-start-lift design §4)
                {
                    _points[p.Id] = p.Points;
                }
            }

            _invented.Clear();
            foreach (var id in snapshot.Invented ?? new List<string>())
            {
                if (!string.IsNullOrEmpty(id) && Find(id) != null && !_invented.Contains(id))
                {
                    _invented.Add(id);
                }
            }

            ActiveId = string.IsNullOrEmpty(snapshot.Active) || Find(snapshot.Active) == null || IsInvented(snapshot.Active) ? null : snapshot.Active;
            _queue.Clear();
            foreach (var id in snapshot.Queue ?? new List<string>())
            {
                if (!string.IsNullOrEmpty(id) && Find(id) != null && id != ActiveId && !_queue.Contains(id) && !IsInvented(id) && _queue.Count < MaxQueue)
                {
                    _queue.Add(id);
                }
            }

            UnassignedPoints = snapshot.Unassigned;
            PausedForMoney = snapshot.PausedForMoney;
            _spentMonthKey = snapshot.SpentMonthKey;
            SpentMonthTalerRaw = snapshot.SpentMonthTaler;
            _spentSeasonKey = snapshot.SpentSeasonKey;
            SpentSeasonTalerRaw = snapshot.SpentSeasonTaler;
            NextNotificationId = Math.Max(FirstNotificationId, snapshot.NextNotificationId);
            Effects.Rebuild(_invented.Select(Find).Where(p => p != null));
            Changed?.Invoke();
        }

        /// <summary>
        /// Gives a loaded save what it already built (game-research-tree design §8, on every load since game-play-tbar-start-lift): every project
        /// that unlocks one of <paramref name="builtItemIds"/> counts as invented, so the player can build it again.
        /// Planned projects are skipped. Raises no notifications. Returns the ids added.
        /// </summary>
        public List<string> GrantBuilt(IEnumerable<string> builtItemIds)
        {
            var built = new HashSet<string>(builtItemIds ?? Enumerable.Empty<string>());
            var added = new List<string>();
            foreach (var project in Catalogue)
            {
                if (project.Planned || IsInvented(project.Id) || !project.Unlocks.Any(built.Contains))
                {
                    continue;
                }

                _invented.Add(project.Id);
                added.Add(project.Id);
            }

            if (added.Count > 0)
            {
                Effects.Rebuild(_invented.Select(Find).Where(p => p != null));
                Changed?.Invoke();
            }

            return added;
        }
    }
}
