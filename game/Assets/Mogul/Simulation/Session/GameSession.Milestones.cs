using Mogul.Simulation.Milestones;

namespace Mogul.Simulation.Session
{
    /// <summary>The milestones of a game (game-play-milestones design §3).</summary>
    public sealed partial class GameSession
    {
        [Mogul.Simulation.Saving.NotSaved("Saved as Milestones from format 31.")]
        private MilestoneSystem _milestones;

        /// <summary>The milestones: states, evaluation, claiming.</summary>
        public MilestoneSystem Milestones => _milestones;

        /// <summary>
        /// Creates the milestone system and evaluates it after every structure-built event (also while paused, as builds
        /// raise their events at once) and after a lift is taken out of the game.
        /// </summary>
        private void InitMilestones()
        {
            _milestones = new MilestoneSystem(MilestoneCatalogue.All, MilestoneContext.Of(this), () => Calendar.GameSeconds);
            TowLiftBuilt += _ => _milestones.Evaluate();
            GondolaLiftBuilt += _ => _milestones.Evaluate();
            CableCarBuilt += _ => _milestones.Evaluate();
            SlopeBuilt += _ => _milestones.Evaluate();
            LiftRemoved += _ => _milestones.Evaluate();
            _milestones.ApplyReward = ApplyMilestoneReward;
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

        /// <summary>The nightly evaluation: runs at a day change after the reputation update and the visitor day count.</summary>
        private void StepMilestones(long before, long now)
        {
            if (Mogul.Simulation.Time.GameCalendar.DayIndexAt(before) != Mogul.Simulation.Time.GameCalendar.DayIndexAt(now))
            {
                _milestones.Night();
            }
        }
    }
}
