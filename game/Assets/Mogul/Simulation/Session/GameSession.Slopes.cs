using System.Collections.Generic;
using Mogul.Simulation.Slopes;

namespace Mogul.Simulation.Session
{
    /// <summary>The slope network of a game (game-play-slope-creator design §2–§4).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The built slopes and their zones, with the lifts each zone connects to.</summary>
        public SlopeNetwork SlopeNetwork { get; } = new SlopeNetwork();

        /// <summary>The top exits and base entrances of every built lift, with their names (design §4).</summary>
        public List<LiftEnds> LiftEnds() => Mogul.Simulation.Slopes.LiftEnds.Of(Lifts);

        /// <summary>
        /// Connects every slope zone to the lifts whose exit or entrance lies inside it. Runs when a lift or slope is
        /// built and after loading, so a lift built after a slope connects too.
        /// </summary>
        public void ConnectSlopeZones() => SlopeNetwork.Connect(LiftEnds());
    }
}
