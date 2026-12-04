using Mogul.Simulation.Slopes;

namespace Mogul.Simulation.Session
{
    /// <summary>The slope network of a game (game-play-slope-creator design §2–§4).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The built slopes and their zones, with the lifts each zone connects to.</summary>
        public SlopeNetwork SlopeNetwork { get; } = new SlopeNetwork();
    }
}
