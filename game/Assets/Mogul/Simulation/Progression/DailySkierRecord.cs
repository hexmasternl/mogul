using System;
using System.Collections.Generic;
using System.Linq;

namespace Mogul.Simulation.Progression
{
    /// <summary>
    /// The daily skier record (game-play-area-unlocks design §3): the distinct visitors who boarded a lift today, and the
    /// best such day so far, which never goes down. Lift boarding feeds it; the day rollover closes the day.
    /// </summary>
    public sealed class DailySkierRecord
    {
        private readonly HashSet<int> _today = new HashSet<int>();

        /// <summary>The highest number of distinct lift riders on one closed game day.</summary>
        public int Best { get; private set; }

        /// <summary>The distinct visitors who boarded a lift so far today.</summary>
        public int TodayCount => _today.Count;

        /// <summary>Today's riders in ascending id order (for saving).</summary>
        public IEnumerable<int> TodayIds => _today.OrderBy(i => i);

        /// <summary>Notes that a visitor boarded a lift; true when it is their first ride today.</summary>
        public bool Record(int visitorId) => _today.Add(visitorId);

        /// <summary>Ends the day: keeps the higher of today's count and the best, and starts a new day. True when the best rose.</summary>
        public bool CloseDay()
        {
            var rose = _today.Count > Best;
            Best = Math.Max(Best, _today.Count);
            _today.Clear();
            return rose;
        }

        /// <summary>Puts back a saved record.</summary>
        public void Restore(int best, IEnumerable<int> todayIds)
        {
            Best = Math.Max(0, best);
            _today.Clear();
            foreach (var id in todayIds ?? Enumerable.Empty<int>())
            {
                _today.Add(id);
            }
        }

        /// <summary>Raises the best to at least <paramref name="best"/> (development and test hook).</summary>
        public void RaiseBestTo(int best) => Best = Math.Max(Best, best);
    }
}
