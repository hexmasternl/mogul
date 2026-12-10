using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Views;

namespace Mogul.Simulation.Milestones
{
    /// <summary>Where a milestone stands (resort-milestones "Milestone states").</summary>
    public enum MilestoneStatus
    {
        /// <summary>Its prerequisite is not completed yet.</summary>
        Upcoming = 0,

        Active = 1,

        /// <summary>Its target was reached; the reward waits to be claimed.</summary>
        Completed = 2,

        Claimed = 3,
    }

    /// <summary>The saved state of one milestone: when it was completed and claimed (game seconds), or null.</summary>
    public sealed class MilestoneState
    {
        public long? CompletedAt { get; internal set; }

        public long? ClaimedAt { get; internal set; }

        public bool IsCompleted => CompletedAt.HasValue;

        public bool IsClaimed => ClaimedAt.HasValue;
    }

    /// <summary>
    /// The milestones of a game (game-play-milestones design §3, §4): a state per catalogue id, evaluated each night
    /// (after the reputation update) and straight after a build, with completion latched and rewards claimed once.
    /// </summary>
    public sealed class MilestoneSystem : INightTick, INotificationFeed
    {
        private readonly Dictionary<string, MilestoneState> _states = new Dictionary<string, MilestoneState>();

        [Mogul.Simulation.Saving.NotSaved("The catalogue is a rule of the game; the per-id states are saved.")]
        private readonly IReadOnlyList<MilestoneDefinition> _catalogue;

        [Mogul.Simulation.Saving.NotSaved("Reads the session; rebuilt with it.")]
        private readonly MilestoneContext _context;

        [Mogul.Simulation.Saving.NotSaved("The session's clock.")]
        private readonly Func<long> _now;

        public MilestoneSystem(IReadOnlyList<MilestoneDefinition> catalogue, MilestoneContext context, Func<long> now)
        {
            _catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _now = now ?? (() => 0L);
            foreach (var m in _catalogue)
            {
                _states[m.Id] = new MilestoneState();
            }
        }

        /// <summary>The milestones in catalogue (evaluation) order.</summary>
        public IReadOnlyList<MilestoneDefinition> Catalogue => _catalogue;

        /// <summary>Raised after an evaluation completed milestones or a claim applied a reward.</summary>
        public event Action Changed;

        /// <summary>Raised with the milestones one evaluation completed, in catalogue order (never empty).</summary>
        public event Action<IReadOnlyList<MilestoneDefinition>> Completed;

        /// <summary>The definition of <paramref name="id"/>; throws on an unknown id.</summary>
        public MilestoneDefinition Definition(string id) =>
            _catalogue.FirstOrDefault(m => m.Id == id) ?? throw new ArgumentException($"Unknown milestone id: {id}", nameof(id));

        /// <summary>The state of <paramref name="id"/>; throws on an unknown id.</summary>
        public MilestoneState StateOf(string id) =>
            id != null && _states.TryGetValue(id, out var state) ? state : throw new ArgumentException($"Unknown milestone id: {id}", nameof(id));

        /// <summary>
        /// Whether milestone <paramref name="id"/> is completed, claimed counting as completed (resort-milestones
        /// "Completed milestone query"; for the area unlocks). Throws <see cref="ArgumentException"/> on an unknown id.
        /// </summary>
        public bool IsCompleted(string id) => StateOf(id).IsCompleted;

        /// <summary>Upcoming, active, completed or claimed.</summary>
        public MilestoneStatus StatusOf(string id)
        {
            var state = StateOf(id);
            if (state.IsClaimed)
            {
                return MilestoneStatus.Claimed;
            }

            if (state.IsCompleted)
            {
                return MilestoneStatus.Completed;
            }

            var prerequisite = Definition(id).PrerequisiteId;
            return prerequisite == null || StateOf(prerequisite).IsCompleted ? MilestoneStatus.Active : MilestoneStatus.Upcoming;
        }

        /// <summary>The metric's value now.</summary>
        public long Measure(string id) => MilestoneMetrics.For(Definition(id)).Measure(_context);

        /// <summary>Completed milestones whose reward was not claimed yet.</summary>
        public int UnclaimedCount => _states.Values.Count(s => s.IsCompleted && !s.IsClaimed);

        /// <summary>
        /// Evaluates every milestone once (design §3): a milestone may complete only when its prerequisite was completed
        /// before this evaluation started, so chains advance one step per evaluation. Completion is latched. Returns
        /// the newly completed milestones in catalogue order.
        /// </summary>
        public IReadOnlyList<MilestoneDefinition> Evaluate()
        {
            var completedBefore = new HashSet<string>(_states.Where(s => s.Value.IsCompleted).Select(s => s.Key));
            var now = _now();
            var completed = new List<MilestoneDefinition>();
            foreach (var m in _catalogue)
            {
                if (completedBefore.Contains(m.Id) || (m.PrerequisiteId != null && !completedBefore.Contains(m.PrerequisiteId)))
                {
                    continue;
                }

                if (MilestoneMetrics.For(m).Measure(_context) >= m.Target)
                {
                    _states[m.Id].CompletedAt = now;
                    completed.Add(m);
                }
            }

            if (completed.Count > 0)
            {
                Notify(completed, now);
                Completed?.Invoke(completed);
                Changed?.Invoke();
            }

            return completed;
        }

        /// <summary>The first id of milestone notifications (other feeds use 2, 3 and 4 million).</summary>
        public const long FirstNotificationId = 5_000_000;

        /// <summary>More completions than this in one evaluation raise one combined notification.</summary>
        public const int MaxSingleNotifications = 3;

        public const string ClaimLabel = "Claim";

        /// <summary>The id of the next notification (saved with the milestones).</summary>
        public long NextNotificationId { get; internal set; } = FirstNotificationId;

        /// <summary>"Milestone reached: …" (with Claim) and "<N> milestones reached" (resort-milestones "Completion notification").</summary>
        public event Action<Notification> Raised;

        public static string ReachedTitle(MilestoneDefinition m) => "Milestone reached: " + m.Title;

        private void Notify(IReadOnlyList<MilestoneDefinition> completed, long now)
        {
            if (completed.Count <= MaxSingleNotifications)
            {
                foreach (var m in completed)
                {
                    Raised?.Invoke(new Notification(NextNotificationId++, NotificationSeverity.Info, ReachedTitle(m),
                        $"Reward: {m.Reward.Text}. Claim it here or in the Goals panel.", now, null, ClaimLabel,
                        NotificationActions.ClaimMilestone(m.Id)));
                }

                return;
            }

            var titles = string.Join("\n", completed.Select(m => "• " + m.Title));
            Raised?.Invoke(new Notification(NextNotificationId++, NotificationSeverity.Info, $"{completed.Count} milestones reached",
                titles + "\nClaim the rewards in the Goals panel.", now));
        }

        /// <summary>Marks <paramref name="id"/> completed now, whatever its metric (development and test hook); raises <see cref="Changed"/>.</summary>
        public void DebugComplete(string id)
        {
            var state = StateOf(id);
            if (!state.IsCompleted)
            {
                state.CompletedAt = _now();
                Changed?.Invoke();
            }
        }

        /// <summary>The nightly evaluation (registered after the reputation update).</summary>
        public void Night() => Evaluate();

        /// <summary>Applies a claimed reward (the session books Taler and boosts the reputation); nothing when unset.</summary>
        [Mogul.Simulation.Saving.NotSaved("Wiring to the session's ledger and reputation.")]
        public Action<MilestoneReward> ApplyReward { get; set; }

        /// <summary>Whether <paramref name="id"/> is completed and not claimed yet (its Claim action is available).</summary>
        public bool CanClaim(string id) => _states.TryGetValue(id ?? string.Empty, out var s) && s.IsCompleted && !s.IsClaimed;

        /// <summary>
        /// Claims a completed milestone's reward (design §4): applies it once, records the claim date and raises
        /// <see cref="Changed"/>. A milestone that is not completed or already claimed changes nothing and returns false.
        /// </summary>
        public bool Claim(string id)
        {
            if (!CanClaim(id))
            {
                return false;
            }

            var state = _states[id];
            state.ClaimedAt = _now();
            ApplyReward?.Invoke(Definition(id).Reward);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Tells listeners the states changed (a claim or a restore).</summary>
        internal void RaiseChanged() => Changed?.Invoke();
    }
}
