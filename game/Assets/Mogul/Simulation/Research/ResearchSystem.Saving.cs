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

        /// <summary>Replaces the state with <paramref name="snapshot"/> (null: a new game's); raises <see cref="Changed"/>.</summary>
        public void Restore(ResearchSnapshot snapshot)
        {
            snapshot ??= ResearchSnapshot.Empty;
            Budget = Enum.TryParse<ResearchBudget>(snapshot.Budget, out var budget) ? budget : ResearchBudget.None;
            _points.Clear();
            foreach (var p in snapshot.Points ?? new List<ResearchPointsSnapshot>())
            {
                if (!string.IsNullOrEmpty(p.Id))
                {
                    _points[p.Id] = p.Points;
                }
            }

            _invented.Clear();
            foreach (var id in snapshot.Invented ?? new List<string>())
            {
                if (!string.IsNullOrEmpty(id) && !_invented.Contains(id))
                {
                    _invented.Add(id);
                }
            }

            ActiveId = string.IsNullOrEmpty(snapshot.Active) || IsInvented(snapshot.Active) ? null : snapshot.Active;
            _queue.Clear();
            foreach (var id in snapshot.Queue ?? new List<string>())
            {
                if (!string.IsNullOrEmpty(id) && id != ActiveId && !_queue.Contains(id) && !IsInvented(id) && _queue.Count < MaxQueue)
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
            Changed?.Invoke();
        }
    }
}
