namespace Mogul.Simulation.Views
{
    /// <summary>Where the HUD reads the resort's figures from (game-player-hud design §3).</summary>
    public interface IResortStatusSource
    {
        /// <summary>The figures as they are now. Cheap and allocation-free; the HUD reads it every 0.25 s.</summary>
        ResortStatus Current { get; }
    }
}
