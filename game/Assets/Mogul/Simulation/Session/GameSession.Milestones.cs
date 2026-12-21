using Mogul.Simulation.Milestones;

namespace Mogul.Simulation.Session
{
    /// <summary>The milestones of a game (game-play-milestones design §3).</summary>
    public sealed partial class GameSession
    {
        private MilestoneSystem _milestones;

        /// <summary>The milestones: states, evaluation, claiming.</summary>
        public MilestoneSystem Milestones => _milestones;

        /// <summary>
        /// Creates the milestone system and evaluates it after every structure-built event (also while paused, as builds
        /// raise their events at once) and after a lift is taken out of the game.
        /// </summary>
        private void InitMilestones()
        {
            _milestones = new MilestoneSystem(MilestoneCatalogue.For(Profile), MilestoneContext.Of(this), () => Calendar.GameSeconds);
            TowLiftBuilt += _ => _milestones.Evaluate();
            GondolaLiftBuilt += _ => _milestones.Evaluate();
            CableCarBuilt += _ => _milestones.Evaluate();
            ChairLiftBuilt += _ => _milestones.Evaluate();
            SlopeBuilt += _ => _milestones.Evaluate();
            LiftRemoved += _ => _milestones.Evaluate();
            _milestones.ApplyReward = ApplyMilestoneReward;

            // Scenario goals are evaluated at the same moments (game-scenarios "Goal evaluation").
            TowLiftBuilt += _ => EvaluateScenarioAfterBuild();
            GondolaLiftBuilt += _ => EvaluateScenarioAfterBuild();
            CableCarBuilt += _ => EvaluateScenarioAfterBuild();
            ChairLiftBuilt += _ => EvaluateScenarioAfterBuild();
            SlopeBuilt += _ => EvaluateScenarioAfterBuild();
            LiftRemoved += _ => EvaluateScenarioAfterBuild();
            Speed.Changed += KeepLostScenarioPaused;
            UseScenario();
        }

        /// <summary>A Taler grant is booked as other income; a reputation boost raises the reputation (capped at 100).</summary>
        private void ApplyMilestoneReward(MilestoneReward reward)
        {
            switch (reward)
            {
                case TalerGrant grant:
                    Ledger.Receive(grant.Taler, Mogul.Simulation.Economy.Finance.FinanceCategory.OtherIncome);
                    break;
                case ReputationBoost boost:
                    ResortValue.Reputation.Boost(boost.Points);
                    ResortValue.MarkResortChanged();
                    break;
            }
        }

        private Mogul.Simulation.Saving.MilestonesSnapshot CaptureMilestones() => new Mogul.Simulation.Saving.MilestonesSnapshot
        {
            States = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(_milestones.CaptureStates(),
                s => new Mogul.Simulation.Saving.MilestoneSnapshot { Id = s.Id, CompletedAt = s.CompletedAt, ClaimedAt = s.ClaimedAt })),
            NextNotificationId = _milestones.NextNotificationId,
            LastDayVisitors = Visitors.DailyVisitors.LastDayCount,
            TodayVisitors = System.Linq.Enumerable.ToList(Visitors.DailyVisitors.TodayIds),
        };

        /// <summary>Puts back the saved milestone states and daily visitor count (an older save: none).</summary>
        private void RestoreMilestones(Mogul.Simulation.Saving.MilestonesSnapshot snapshot)
        {
            snapshot ??= new Mogul.Simulation.Saving.MilestonesSnapshot();
            var states = new System.Collections.Generic.List<(string, long?, long?)>();
            foreach (var s in snapshot.States ?? new System.Collections.Generic.List<Mogul.Simulation.Saving.MilestoneSnapshot>())
            {
                states.Add((s.Id, s.CompletedAt, s.ClaimedAt));
            }

            _milestones.Restore(states, snapshot.NextNotificationId);
            Visitors.DailyVisitors.Restore(snapshot.LastDayVisitors, snapshot.TodayVisitors);
        }

        /// <summary>The nightly evaluation: runs at a day change after the reputation update and the visitor day count.</summary>
        private void StepMilestones(long before, long now)
        {
            if (Mogul.Simulation.Time.GameCalendar.DayIndexAt(before) != Mogul.Simulation.Time.GameCalendar.DayIndexAt(now))
            {
                _milestones.Night();
                if (!_milestones.Suspended)
                {
                    Scenario?.Night(); // after the bank's day change: administration loses at once
                }
            }
        }
    }
}
