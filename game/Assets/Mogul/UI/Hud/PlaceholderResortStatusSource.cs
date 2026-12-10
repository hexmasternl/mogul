using Mogul.Simulation.Views;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// Stands in for the simulation until it exists (game-player-hud design §7): the starting balance from
    /// docs/financial.md §3, a fixed winter day and no visitors. The development Debug panel nudges the balance.
    /// </summary>
    public sealed class PlaceholderResortStatusSource : IResortStatusSource
    {
        public static long StartingBalanceTaler => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Start.BalanceTaler;
        public const float TemperatureC = -4f;
        public const float SnowTopCm = 114f;
        public const float SnowValleyCm = 64f;

        public ResortStatus Current { get; set; } =
            new ResortStatus(StartingBalanceTaler, TemperatureC, SnowTopCm, SnowValleyCm, 0, 0);

        /// <summary>Changes the balance by <paramref name="taler"/> (negative to spend).</summary>
        public void AddToBalance(long taler) => Current = Current.WithBalance(Current.BalanceTaler + taler);
    }
}
