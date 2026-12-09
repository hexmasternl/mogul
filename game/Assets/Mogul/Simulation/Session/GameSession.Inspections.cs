using Mogul.Simulation.Maintenance;

namespace Mogul.Simulation.Session
{
    /// <summary>Lift inspections in the game (game-play-lift-inspections).</summary>
    public sealed partial class GameSession
    {
        [Mogul.Simulation.Saving.NotSaved("Temporary: saved with format 23 (game-play-lift-inspections task 6.1).")]
        private InspectionSystem _inspections;

        /// <summary>Lift certificates, inspections and major incidents.</summary>
        public InspectionSystem Inspections => _inspections ??= new InspectionSystem(this);
    }
}
