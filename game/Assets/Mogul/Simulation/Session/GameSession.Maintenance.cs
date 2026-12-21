using Mogul.Simulation.Maintenance;

namespace Mogul.Simulation.Session
{
    /// <summary>Lift maintenance in the game (game-play-lift-maintenance).</summary>
    public sealed partial class GameSession
    {
        private MaintenanceSystem _maintenance;
        [Mogul.Simulation.Saving.NotSaved("A view over Maintenance.State; the mechanics are saved there.")]
        private MechanicPool _mechanics;

        /// <summary>Lift condition, breakdowns and mechanics.</summary>
        public MaintenanceSystem Maintenance => _maintenance ??= CreateMaintenance();

        /// <summary>The maintenance system, with its stops counted as lift-stopped complaints (game-play-statistics-panel).</summary>
        private MaintenanceSystem CreateMaintenance()
        {
            var maintenance = new MaintenanceSystem(this);
            maintenance.LiftBrokeDown += OnLiftStopped;
            maintenance.LiftClosedForSafety += OnLiftStopped;
            maintenance.LiftBrokeDown += CountBreakdown; // the season's breakdowns (game-play-achievements)
            return maintenance;
        }

        /// <summary>The resort-wide mechanic pool: hiring and dismissing (game-play-mechanic-pool).</summary>
        public MechanicPool Mechanics => _mechanics ??= new MechanicPool(this);
    }
}
