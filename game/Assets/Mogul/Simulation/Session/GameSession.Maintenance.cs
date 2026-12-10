using Mogul.Simulation.Maintenance;

namespace Mogul.Simulation.Session
{
    /// <summary>Lift maintenance in the game (game-play-lift-maintenance).</summary>
    public sealed partial class GameSession
    {
        private MaintenanceSystem _maintenance;
        private MechanicPool _mechanics;

        /// <summary>Lift condition, breakdowns and mechanics.</summary>
        public MaintenanceSystem Maintenance => _maintenance ??= new MaintenanceSystem(this);

        /// <summary>The resort-wide mechanic pool: hiring and dismissing (game-play-mechanic-pool).</summary>
        public MechanicPool Mechanics => _mechanics ??= new MechanicPool(this);
    }
}
