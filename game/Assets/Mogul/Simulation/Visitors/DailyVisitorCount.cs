using System.Collections.Generic;
using System.Linq;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// The distinct visitors (stay guests and day visitors) in the resort during one game day (game-play-milestones
    /// design §2): every arrival is recorded, and the night closes the day and starts the next one with whoever is still
    /// in the resort. <see cref="LastDayCount"/> is the day that just ended.
    /// </summary>
    public sealed class DailyVisitorCount
    {
        private readonly HashSet<int> _today = new HashSet<int>();

        /// <summary>Distinct visitors in the resort so far today.</summary>
        public int TodayCount => _today.Count;

        /// <summary>Distinct visitors in the resort during the last closed day; 0 before the first night.</summary>
        public int LastDayCount { get; private set; }

        /// <summary>Today's visitors in ascending id order (for saving).</summary>
        public IEnumerable<int> TodayIds => _today.OrderBy(i => i);

        /// <summary>Notes that a visitor is in the resort today; true when it is the first time today.</summary>
        public bool Record(int visitorId) => _today.Add(visitorId);

        /// <summary>Ends the day and starts the next with the visitors still in the resort.</summary>
        public void CloseDay(IEnumerable<int> stillPresent)
        {
            LastDayCount = _today.Count;
            _today.Clear();
            foreach (var id in stillPresent ?? Enumerable.Empty<int>())
            {
                _today.Add(id);
            }
        }

        /// <summary>Puts back a saved count.</summary>
        public void Restore(int lastDayCount, IEnumerable<int> todayIds)
        {
            LastDayCount = System.Math.Max(0, lastDayCount);
            _today.Clear();
            foreach (var id in todayIds ?? Enumerable.Empty<int>())
            {
                _today.Add(id);
            }
        }

        /// <summary>Forgets everything (a new game).</summary>
        public void Clear() => Restore(0, null);
    }
}
