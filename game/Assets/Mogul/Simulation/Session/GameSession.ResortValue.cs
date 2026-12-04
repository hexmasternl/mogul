using Mogul.Simulation.Economy.ResortValue;

namespace Mogul.Simulation.Session
{
    /// <summary>The resort value and reputation (game-resort-value; resort-value.md).</summary>
    public sealed partial class GameSession
    {
        /// <summary>
        /// The resort value and reputation numbers. The code defaults until <c>SimulationRunner</c> maps
        /// <c>ResortValueSettings.asset</c> onto it at start-up.
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("A rule of the game from ResortValueSettings.asset, the same in every game; not player state.")]
        public ResortValueTuning ResortValueTuning { get; set; } = ResortValueTuning.CreateDefault();
    }
}
