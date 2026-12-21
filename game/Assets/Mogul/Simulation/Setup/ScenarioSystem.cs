using System;
using System.Collections.Generic;
using Mogul.Simulation.Milestones;

namespace Mogul.Simulation.Setup
{
    /// <summary>Why a scenario ended.</summary>
    public enum ScenarioEndReason
    {
        None,

        /// <summary>Every goal was met at the same evaluation.</summary>
        GoalsMet,

        /// <summary>The deadline passed without a win.</summary>
        DeadlinePassed,

        /// <summary>The resort went into administration.</summary>
        Administration,
    }

    /// <summary>
    /// A scenario game's win/lose check (game-play-new-game-setup design §4; spec game-scenarios): runs inside the
    /// milestone evaluation (nightly and after builds), measures every goal from one snapshot of the game and decides
    /// <b>won</b> when all are met at once, on or before the deadline. <b>Lost</b> is decided at the day change after the
    /// deadline date or when the resort is in administration. Goals are not latched; the outcome is.
    /// </summary>
    public sealed class ScenarioSystem
    {
        private readonly ScenarioState _state;
        private readonly IReadOnlyList<ScenarioGoal> _goals;
        private readonly MilestoneContext _context;
        private readonly Func<DateTime> _today;
        private readonly Func<bool> _inAdministration;

        public ScenarioSystem(ScenarioState state, IReadOnlyList<ScenarioGoal> goals, MilestoneContext context, Func<DateTime> today,
            Func<bool> inAdministration = null)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _goals = goals ?? Array.Empty<ScenarioGoal>();
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _today = today ?? (() => DateTime.MinValue);
            _inAdministration = inAdministration ?? (() => false);
        }

        public ScenarioState State => _state;

        public IReadOnlyList<ScenarioGoal> Goals => _goals;

        public ScenarioOutcome Outcome => _state.Outcome;

        public bool IsOver => _state.Outcome != ScenarioOutcome.Running;

        /// <summary>Why the scenario ended (not saved: read from the outcome and the goals when a save loads).</summary>
        public ScenarioEndReason Reason { get; private set; }

        /// <summary>The date the outcome was decided.</summary>
        public DateTime? DecidedOn { get; private set; }

        /// <summary>Raised once, when the scenario is won or lost.</summary>
        public event Action<ScenarioSystem> Ended;

        /// <summary>Raised after every evaluation (the Goals panel refreshes).</summary>
        public event Action Changed;

        /// <summary>The value of goal <paramref name="index"/> at the last evaluation (measured now when there was none).</summary>
        public long ValueOf(int index) =>
            index < _state.LastGoalValues.Count ? (long)_state.LastGoalValues[index] : _goals[index].Measure(_context);

        /// <summary>Whether goal <paramref name="index"/> was met at the last evaluation.</summary>
        public bool IsMet(int index) => _goals[index].IsMet(ValueOf(index));

        /// <summary>Whole days from today to the deadline (0 on the deadline day); null without a deadline.</summary>
        public int? DaysLeft => _state.Deadline.HasValue ? Math.Max(0, (int)(_state.Deadline.Value.Date - _today().Date).TotalDays) : (int?)null;

        /// <summary>
        /// Measures every goal and decides the outcome (after builds and at the nightly evaluation). Administration loses
        /// at once; all goals met on or before the deadline wins. Nothing changes once the outcome is decided.
        /// </summary>
        public void Evaluate() => EvaluateAt(_today().Date);

        private void EvaluateAt(DateTime today)
        {
            if (IsOver)
            {
                return;
            }

            _state.LastGoalValues.Clear();
            var allMet = _goals.Count > 0;
            foreach (var goal in _goals)
            {
                var value = goal.Measure(_context);
                _state.LastGoalValues.Add(value);
                allMet &= goal.IsMet(value);
            }

            if (_inAdministration())
            {
                End(ScenarioOutcome.Lost, ScenarioEndReason.Administration, today);
            }
            else if (allMet && (!_state.Deadline.HasValue || today <= _state.Deadline.Value.Date))
            {
                End(ScenarioOutcome.Won, ScenarioEndReason.GoalsMet, today);
            }

            Changed?.Invoke();
        }

        /// <summary>
        /// The nightly evaluation at a day change (the clock already in the new day): goals first, then, when the new day
        /// is after the deadline, the scenario is lost. The night judges the day that just ended, so the night after the
        /// deadline day can still win.
        /// </summary>
        public void Night()
        {
            EvaluateAt(_today().Date.AddDays(-1));
            if (!IsOver && _state.Deadline.HasValue && _today().Date > _state.Deadline.Value.Date)
            {
                End(ScenarioOutcome.Lost, ScenarioEndReason.DeadlinePassed, _state.Deadline.Value.Date);
                Changed?.Invoke();
            }
        }

        /// <summary>Keep playing after a win (game-scenarios "Keep playing after a win"): the deadline is cleared; the outcome stays Won.</summary>
        public void KeepPlaying()
        {
            if (_state.Outcome == ScenarioOutcome.Won)
            {
                _state.Deadline = null;
                Changed?.Invoke();
            }
        }

        /// <summary>After a load: the reason of an ended scenario, read back from its goals and deadline.</summary>
        public void RestoreReason()
        {
            Reason = _state.Outcome switch
            {
                ScenarioOutcome.Won => ScenarioEndReason.GoalsMet,
                ScenarioOutcome.Lost => _inAdministration() ? ScenarioEndReason.Administration : ScenarioEndReason.DeadlinePassed,
                _ => ScenarioEndReason.None,
            };
        }

        /// <summary>The player-facing reason: "Every goal was met.", "The deadline passed.", "The resort went into administration."</summary>
        public string ReasonText => Reason switch
        {
            ScenarioEndReason.GoalsMet => "Every goal was met.",
            ScenarioEndReason.DeadlinePassed => "The deadline passed before every goal was met.",
            ScenarioEndReason.Administration => "The resort went into administration.",
            _ => "",
        };

        private void End(ScenarioOutcome outcome, ScenarioEndReason reason, DateTime on)
        {
            _state.Outcome = outcome;
            Reason = reason;
            DecidedOn = on;
            Ended?.Invoke(this);
        }
    }
}
