namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// The game's price list (game-play-economy design §2), now a thin façade over the shipped balance file
    /// (game-economy-balance-parameters design §2): every value comes from <c>Content/Resources/Economy/balance.json</c>.
    /// Tuning the economy is an edit of that file; a new catalogue type needs an entry there (the balance check names
    /// the missing one).
    /// </summary>
    public static class DefaultPrices
    {
        /// <summary>The game's price list, built from <see cref="BalanceCatalogue.Shipped"/>.</summary>
        public static PriceList List => BalanceCatalogue.Shipped.Prices;
    }
}
