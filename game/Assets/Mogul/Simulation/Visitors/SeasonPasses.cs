namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// A world that sells season passes to local skiers (game-play-lift-pass-types-periods design §4). The game's world
    /// always does; the visitor test worlds keep it off unless a test turns it on, like
    /// <see cref="IAmenityWorld.SellsPassesAtSalesPoints"/>.
    /// </summary>
    public interface ISeasonPassWorld
    {
        bool SellsSeasonPasses { get; }

        /// <summary>The season pass price (Taler).</summary>
        int SeasonPassPrice { get; }

        /// <summary>The 1-day pass price in the standard period (base × the standard percentage), the sale's yardstick.</summary>
        int StandardDayPassPrice { get; }
    }

    /// <summary>
    /// This season's season pass sale (design §4): the season it belongs to, the day it happened, how many sold and at what
    /// price. <see cref="SeasonYear"/> -1 means no sale yet; a sale for an earlier season means this season's is still to
    /// come and there are no holders.
    /// </summary>
    public sealed class SeasonPasses
    {
        public int SeasonYear = -1;
        public long SaleDay = -1;
        public int Sold;
        public int PriceTaler;

        /// <summary>Whether the sale of season <paramref name="seasonYear"/> has happened.</summary>
        public bool SoldIn(int seasonYear) => SeasonYear == seasonYear;

        /// <summary>The holders of season <paramref name="seasonYear"/> (0 before its sale).</summary>
        public int HoldersIn(int seasonYear) => SoldIn(seasonYear) ? Sold : 0;
    }
}
