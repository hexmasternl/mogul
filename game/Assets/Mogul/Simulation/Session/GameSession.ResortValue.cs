using Mogul.Simulation.Economy.ResortValue;

namespace Mogul.Simulation.Session
{
    /// <summary>The resort value and reputation (game-resort-value; resort-value.md).</summary>
    public sealed partial class GameSession
    {
        [Mogul.Simulation.Saving.NotSaved("Derived from the resort state; recomputed after a load (reputation is saved from task 5.4).")]
        private ResortValueService _resortValue;

        /// <summary>
        /// The resort value and reputation numbers. The code defaults until <c>SimulationRunner</c> maps
        /// <c>ResortValueSettings.asset</c> onto it at start-up.
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("A rule of the game from ResortValueSettings.asset, the same in every game; not player state.")]
        public ResortValueTuning ResortValueTuning { get; set; } = ResortValueTuning.CreateDefault();

        /// <summary>The resort value: factors, segment appeals, value, stars and reasons.</summary>
        public ResortValueService ResortValue => _resortValue ??= new ResortValueService(this);

        /// <summary>Read-only view of <see cref="ResortValue"/> for the UI.</summary>
        public IResortValueView ResortValueView => ResortValue;
    }
}
