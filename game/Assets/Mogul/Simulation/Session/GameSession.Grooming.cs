using Mogul.Simulation.Grooming;

namespace Mogul.Simulation.Session
{
    /// <summary>Piste grooming in the game (game-play-piste-grooming).</summary>
    public sealed partial class GameSession
    {
        private GroomingSystem _grooming;

        /// <summary>Slope grooming records, groomers and the night run.</summary>
        public GroomingSystem Grooming => _grooming ??= new GroomingSystem(this);
    }
}
