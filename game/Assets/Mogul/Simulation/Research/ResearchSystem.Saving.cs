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
            On = new List<string>(SwitchedOn),
            Active = string.Empty, // legacy fields, read from older saves only
            Queue = new List<string>(),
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

            // The switched-on set (design §5): the saved set, plus, from a save before format 30 (which wrote no set but
            // its active project and queue; newer saves write those empty), the active project and every queued project.
            // Only projects that are available after loading are kept, so removed ids and still-locked ones stay off.
            _on.Clear();
            var on = new List<string>(snapshot.On ?? new List<string>()) { snapshot.Active };
            on.AddRange(snapshot.Queue ?? new List<string>());
            foreach (var id in on)
            {
                if (IsAvailable(id))
                {
                    _on.Add(id);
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
        /// Invents at load every project whose saved points already reach its need (research-projects "Saves with points
        /// beyond a lowered cost", game-research-cost-tiers D4): in catalogue order, repeated so a project made available by
        /// an earlier one in the same pass is checked too. Each such project keeps exactly its need in points, its extra
        /// points join the unassigned points, and it leaves the switched-on set. Raises no notifications. Returns the ids added.
        /// </summary>
        public List<string> InventReached()
        {
            var added = new List<string>();
            var found = true;
            while (found)
            {
                found = false;
                foreach (var project in Catalogue)
                {
                    if (!IsAvailable(project.Id) || PointsOf(project.Id) < project.Points - Epsilon)
                    {
                        continue;
                    }

                    UnassignedPoints += Math.Max(0, PointsOf(project.Id) - project.Points);
                    _points[project.Id] = project.Points;
                    _on.Remove(project.Id);
                    _invented.Add(project.Id);
                    added.Add(project.Id);
                    found = true;
                }
            }

            if (added.Count > 0)
            {
                Effects.Rebuild(_invented.Select(Find).Where(p => p != null));
                Changed?.Invoke();
            }

            return added;
        }

        /// <summary>
        /// A Sandbox game (sandbox-mode "Everything available and unlocked"): every project that is not planned counts as
        /// invented and nothing stays switched on. Raises no notifications. Returns the ids added.
        /// </summary>
        public List<string> GrantAll()
        {
            var added = new List<string>();
            foreach (var project in Catalogue)
            {
                if (project.Planned || IsInvented(project.Id))
                {
                    continue;
                }

                _invented.Add(project.Id);
                _on.Remove(project.Id);
                added.Add(project.Id);
            }

            if (added.Count > 0)
            {
                Effects.Rebuild(_invented.Select(Find).Where(p => p != null));
                Changed?.Invoke();
            }

            return added;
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
                _on.Remove(project.Id); // research-tree "Switched-on node invented by a built item"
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
