using System.Collections.Generic;

namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// The resort's growth (format 16, game-play-area-unlocks design §9): the revealed areas, the daily skier record and
    /// the areas whose ready notification was sent. Older saves migrate to an empty one: only the start area, best 0,
    /// today empty and nothing notified.
    /// </summary>
    public sealed class ProgressionSnapshot
    {
        /// <summary>The revealed area ids, the start area first; empty means only the start area.</summary>
        public List<string> RevealedAreas = new List<string>();

        public int BestDailySkiers;

        /// <summary>The visitor ids who rode a lift so far today, so a save in the middle of a day continues exactly.</summary>
        public List<int> TodaySkiers = new List<int>();

        public List<string> NotifiedAreas = new List<string>();

        public long NextNotificationId = Mogul.Simulation.Progression.AreaUnlockService.FirstNotificationId;
    }
}
