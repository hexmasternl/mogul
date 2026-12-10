using System;
using Mogul.Simulation.Research;
using Mogul.Simulation.Time;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Research in the game (game-play-research-panel design §1): the research system, the player commands (which,
    /// like <see cref="Rename"/>, work while time is paused) and the daily step at each day change.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>The budget, projects, queue and inventions.</summary>
        public ResearchSystem Research { get; } = new ResearchSystem();

        /// <summary>Today's local date (the day whose end pays the next instalment).</summary>
        public DateTime Today => Calendar.LocalDateTime.Date;

        public bool SetResearchBudget(ResearchBudget budget) => Research.SetBudget(budget);

        public bool StartResearch(string projectId) => Stamp().Start(projectId);

        public bool QueueResearch(string projectId) => Stamp().Enqueue(projectId);

        public bool RemoveQueued(string projectId) => Research.RemoveQueued(projectId);

        /// <summary>Moves a queued project up (−1) or down (+1).</summary>
        public bool MoveQueued(string projectId, int by) => Research.MoveQueued(projectId, by);

        public bool StopResearch() => Stamp().Stop();

        /// <summary>Whether a buildable item (catalogue id) is invented or needs no research (research-locks).</summary>
        public bool IsUnlocked(string itemId) => Research.IsUnlocked(itemId);

        /// <summary>
        /// The lift unlock query the lift type choice asks (gondola design §1); every lift type by default. Tests and a
        /// later research change can replace it.
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("Set up by the game (a hook for lift unlocks); every lift is unlocked by default.")]
        public Mogul.Simulation.Lifts.ILiftUnlocks LiftUnlocks { get; set; } = Mogul.Simulation.Lifts.AllLiftsUnlocked.Instance;

        /// <summary>Whether a lift type may be chosen: unlocked by <see cref="LiftUnlocks"/> and not locked by research.</summary>
        public bool IsLiftUnlocked(string liftTypeId) => LiftUnlocks.IsUnlocked(liftTypeId) && Research.IsUnlocked(liftTypeId);

        /// <summary>
        /// Marks a research project invented at once: for tests, scenarios and development tools that build locked
        /// items in a new game (design risks). Not a player command.
        /// </summary>
        public bool DebugInvent(string projectId) => Stamp().Invent(projectId);

        /// <summary>
        /// Invents every project that is not planned at once: for tests, scenarios and development tools that build
        /// items the research tree locks in a new game (game-research-tree). Not a player command. Returns how many
        /// projects it invented.
        /// </summary>
        public int DebugInventAll()
        {
            var count = 0;
            foreach (var project in Research.Catalogue)
            {
                if (!project.Planned && Stamp().Invent(project.Id, announceNewResearch: false)) // nothing is left to announce
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Stamps research notifications with the current game time.</summary>
        private ResearchSystem Stamp()
        {
            Research.NotificationTime = Calendar.GameSeconds;
            return Research;
        }

        /// <summary>Pays one instalment for every local day that ended between <paramref name="before"/> and <paramref name="now"/>.</summary>
        private void StepResearch(long before, long now)
        {
            var from = GameCalendar.DayIndexAt(before);
            var to = GameCalendar.DayIndexAt(now);
            Research.NotificationTime = now;
            for (var day = from; day < to; day++)
            {
                Research.OnDayEnded(GameClockSettings.Epoch.Date.AddDays(day), Ledger);
            }
        }
    }
}
