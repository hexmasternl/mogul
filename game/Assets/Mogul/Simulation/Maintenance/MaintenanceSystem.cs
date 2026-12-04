using System;
using Mogul.Simulation.Session;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>
    /// Lift maintenance (game-play-lift-maintenance design §2–§5): wear, breakdowns, closing at Critical and the
    /// mechanics who service and repair lifts. Pure and deterministic; owned by the <see cref="GameSession"/>, which
    /// steps it once per fixed step. Presentation and UI only read it and send commands.
    /// </summary>
    public sealed partial class MaintenanceSystem
    {
        private readonly GameSession _session;

        public MaintenanceSystem(GameSession session) => _session = session ?? throw new ArgumentNullException(nameof(session));

        /// <summary>The conditions (and, later, mechanics) of this game.</summary>
        public MaintenanceState State { get; } = new MaintenanceState();

        /// <summary>The condition of lift <paramref name="liftId"/> (a 100% record for a newly built lift); null for an unknown id.</summary>
        public LiftCondition ConditionOf(int liftId)
        {
            State.Sync(_session.Lifts);
            return State.Find(liftId);
        }

        /// <summary>Every lift's condition in ascending lift id, brought up to date with the built lifts.</summary>
        public System.Collections.Generic.IReadOnlyList<LiftCondition> Conditions
        {
            get
            {
                State.Sync(_session.Lifts);
                return State.Conditions;
            }
        }
    }
}
