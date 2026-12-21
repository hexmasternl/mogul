using Mogul.Simulation.Setup;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// The game's setup (game-play-new-game-setup design §1): mode, difficulty and scenario state, given at creation and
    /// replaced by a save's setup on load. Systems read it from here; nothing reads a global.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>How this game was set up; Career, Normal unless the game was created or loaded with another setup.</summary>
        public GameSetup Setup { get; private set; }

        /// <summary>The game's mode (a shortcut for <c>Setup.Mode</c>).</summary>
        public GameMode Mode => Setup.Mode;

        /// <summary>The game's difficulty (a shortcut for <c>Setup.Difficulty</c>).</summary>
        public DifficultyValues Difficulty => Setup.Difficulty;
    }
}
