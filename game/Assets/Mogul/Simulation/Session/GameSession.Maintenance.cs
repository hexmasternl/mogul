using Mogul.Simulation.Maintenance;

namespace Mogul.Simulation.Session
{
    /// <summary>Lift maintenance in the game (game-play-lift-maintenance).</summary>
    public sealed partial class GameSession
    {
        [Mogul.Simulation.Saving.NotSaved("Not saved yet: lifts load at 100% until the maintenance snapshot lands (task 3.1).")]
        private MaintenanceSystem _maintenance;

        /// <summary>Lift condition, breakdowns and mechanics.</summary>
        public MaintenanceSystem Maintenance => _maintenance ??= new MaintenanceSystem(this);
    }
}
