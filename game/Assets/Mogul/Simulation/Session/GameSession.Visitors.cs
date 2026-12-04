using Mogul.Simulation.Visitors;

namespace Mogul.Simulation.Session
{
    /// <summary>The visitor simulation of a game (game-play-visitor-spawning).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The visitor numbers (code defaults; the runner maps VisitorSettings.asset onto it).</summary>
        public VisitorTuning VisitorTuning { get; set; } = VisitorTuning.CreateDefault();
    }
}
