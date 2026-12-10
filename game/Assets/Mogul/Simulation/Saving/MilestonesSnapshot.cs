using System.Collections.Generic;

namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// The milestones (format 31, game-play-milestones design §7): per milestone id the completed and claimed game
    /// seconds, the next notification id, and the daily visitor count the Daily visitors metric reads. Older saves migrate
    /// to an empty one: nothing completed, and the first evaluation after loading completes what is already met.
    /// </summary>
    public sealed class MilestonesSnapshot
    {
        public List<MilestoneSnapshot> States = new List<MilestoneSnapshot>();

        public long NextNotificationId = Mogul.Simulation.Milestones.MilestoneSystem.FirstNotificationId;

        /// <summary>Distinct visitors in the resort during the last closed day.</summary>
        public int LastDayVisitors;

        /// <summary>The visitor ids in the resort so far today, so a save in the middle of a day continues exactly.</summary>
        public List<int> TodayVisitors = new List<int>();
    }

    /// <summary>One milestone's state: game seconds of completion and claim, or null.</summary>
    public sealed class MilestoneSnapshot
    {
        public string Id;
        public long? CompletedAt;
        public long? ClaimedAt;
    }
}
