using System;

namespace Mogul.Simulation.Economy
{
    /// <summary>The price a build card shows (game-ui-build-cards design §4): an amount, and whether it is a "from" price.</summary>
    public readonly struct CardPrice : IEquatable<CardPrice>
    {
        public CardPrice(long taler, bool isMinimum)
        {
            Taler = taler;
            IsMinimum = isMinimum;
        }

        /// <summary>The build cost of a building, or the price of a lift's shortest valid line.</summary>
        public long Taler { get; }

        /// <summary>True for a minimum ("from") price: a lift's price grows with its length.</summary>
        public bool IsMinimum { get; }

        /// <summary>Whether <paramref name="balanceTaler"/> pays for this price (a negative balance pays for nothing).</summary>
        public bool AffordableWith(long balanceTaler) => balanceTaler >= 0 && balanceTaler >= Taler;

        public bool Equals(CardPrice other) => Taler == other.Taler && IsMinimum == other.IsMinimum;

        public override bool Equals(object obj) => obj is CardPrice other && Equals(other);

        public override int GetHashCode() => (Taler.GetHashCode() * 397) ^ IsMinimum.GetHashCode();
    }

    /// <summary>
    /// The prices shown on build cards (game-ui-build-cards design §4, build-cards "Price on the card"), from the same
    /// <see cref="PriceList"/> and <see cref="CostCalculator"/> placement uses, so a card and its placement never disagree.
    /// </summary>
    public sealed class BuildCardPrices
    {
        private readonly CostCalculator _fixed;

        public BuildCardPrices(PriceList prices) => _fixed = new CostCalculator(prices ?? throw new ArgumentNullException(nameof(prices)));

        private BuildCardPrices()
        {
        }

        /// <summary>
        /// Card prices from the running game's price list (with its construction prices value, game-play-new-game-setup
        /// design §2), read at every call; the shipped list when no game runs. The default of the build pickers.
        /// </summary>
        public static BuildCardPrices ForCurrentGame() => new BuildCardPrices();

        private CostCalculator Costs => _fixed ?? new CostCalculator(Mogul.Simulation.Session.CurrentGame.Session?.Prices ?? DefaultPrices.List);

        public PriceList Prices => Costs.Prices;

        /// <summary>A building's build cost, rounded, without trees (cleared trees are added during placement).</summary>
        public CardPrice Building(string designId) => new CardPrice(Costs.Prices.Rounding.Round(Costs.Prices.Construction(Costs.Prices.Building(designId).BuildTaler)), false);

        /// <summary>A building's build cost, or null when the price list has no entry for <paramref name="designId"/>.</summary>
        public CardPrice? TryBuilding(string designId) =>
            Costs.Prices.TryGetBuilding(designId, out var price) ? new CardPrice(Costs.Prices.Rounding.Round(Costs.Prices.Construction(price.BuildTaler)), false) : (CardPrice?)null;

        /// <summary>A parking lot type's build price at its default size (<paramref name="spaces"/> spaces), rounded, without trees.</summary>
        public CardPrice ParkingLot(string typeId, int spaces) => new CardPrice(Costs.Prices.Rounding.Round(Costs.Prices.Construction(Costs.Prices.Parking.Type(typeId).BuildTaler(spaces))), false);

        /// <summary>
        /// A lift's minimum price: the shortest valid line, <paramref name="stations"/> stations plus
        /// <paramref name="minLengthM"/> at the type's price per metre, with no trees.
        /// </summary>
        public CardPrice Lift(string typeId, float minLengthM, int stations = 2) =>
            new CardPrice(Costs.QuoteLine(typeId, minLengthM, 0, stations).TotalTaler, true);
    }
}
