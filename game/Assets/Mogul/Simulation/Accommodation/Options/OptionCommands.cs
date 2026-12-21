using Mogul.Simulation.Economy;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Accommodation.Options
{
    /// <summary>What an option command did.</summary>
    public enum OptionChangeKind
    {
        Enabled,
        Disabled,

        /// <summary>No apartment or hotel with that id stands.</summary>
        NotFound,

        /// <summary>The building cannot have that option (a luxury-only option on a Regular hotel, a hotel option on an apartment).</summary>
        NotAllowed,

        /// <summary>The option is already in the asked state.</summary>
        Unchanged,

        /// <summary>The balance does not pay for it (see <see cref="OptionChangeResult.Affordability"/>).</summary>
        CannotAfford,
    }

    /// <summary>The result of an option command: what happened, and the Taler charged (enable) or refunded (disable).</summary>
    public readonly struct OptionChangeResult
    {
        public OptionChangeResult(OptionChangeKind kind, long taler = 0, Affordability affordability = default)
        {
            Kind = kind;
            Taler = taler;
            Affordability = affordability;
        }

        public OptionChangeKind Kind { get; }

        /// <summary>The price charged when enabled, the refund when disabled; 0 otherwise.</summary>
        public long Taler { get; }

        public Affordability Affordability { get; }

        public bool Changed => Kind == OptionChangeKind.Enabled || Kind == OptionChangeKind.Disabled;
    }

    /// <summary>
    /// Turns an apartment or hotel option on (design §4): checks the option is allowed, charges the table price through
    /// the ledger with the build affordability rule and raises <see cref="GameSession.AccommodationChanged"/>. Refused
    /// (nothing changes) when unaffordable.
    /// </summary>
    public sealed class EnableOptionCommand
    {
        public EnableOptionCommand(StructureRef building, AccommodationOption option)
        {
            Building = building;
            Option = option;
        }

        public StructureRef Building { get; }

        public AccommodationOption Option { get; }

        public OptionChangeResult Execute(GameSession session)
        {
            var check = session.CheckOption(Building, Option);
            if (check != OptionChangeKind.Enabled)
            {
                return new OptionChangeResult(check);
            }

            var options = session.AccommodationOptions.Of(Building);
            if (options.IsEnabled(Option))
            {
                return new OptionChangeResult(OptionChangeKind.Unchanged);
            }

            var quote = QuoteOf(Option, session.Prices); // × the game's construction prices (game-play-new-game-setup)
            var paid = session.Ledger.Charge(quote, Mogul.Simulation.Economy.Finance.FinanceCategory.Construction, Building);
            if (!paid.IsOk)
            {
                return new OptionChangeResult(OptionChangeKind.CannotAfford, 0, paid);
            }

            session.AccommodationOptions.For(Building).Enable(Option, quote.TotalTaler);
            session.RaiseAccommodationChanged(Building);
            return new OptionChangeResult(OptionChangeKind.Enabled, quote.TotalTaler, paid);
        }

        /// <summary>
        /// The price of <paramref name="option"/> as a quote, multiplied by the game's construction prices and rounded
        /// (price-rounding, game-difficulty "Construction prices"), for the confirm dialog and the booking. Without a price
        /// list: the shipped one, unmultiplied.
        /// </summary>
        public static Quote QuoteOf(AccommodationOption option, Mogul.Simulation.Economy.PriceList prices = null) =>
            (prices ?? Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Prices).QuoteBuild(
                new[] { new QuotePart(QuotePartKind.Option, AccommodationOptionTable.Get(option).PriceTaler) }, 0, 0);
    }

    /// <summary>
    /// Turns an apartment or hotel option off (design §4): credits 50 % of the price paid for it (rounded down to whole
    /// Taler) and raises <see cref="GameSession.AccommodationChanged"/>.
    /// </summary>
    public sealed class DisableOptionCommand
    {
        public DisableOptionCommand(StructureRef building, AccommodationOption option)
        {
            Building = building;
            Option = option;
        }

        public StructureRef Building { get; }

        public AccommodationOption Option { get; }

        public OptionChangeResult Execute(GameSession session)
        {
            var check = session.CheckOption(Building, Option);
            if (check != OptionChangeKind.Enabled)
            {
                return new OptionChangeResult(check);
            }

            var options = session.AccommodationOptions.Of(Building);
            if (!options.IsEnabled(Option))
            {
                return new OptionChangeResult(OptionChangeKind.Unchanged);
            }

            var refund = RefundOf(options.PaidTaler(Option));
            session.AccommodationOptions.For(Building).Disable(Option);
            session.Ledger.Receive(refund, Mogul.Simulation.Economy.Finance.FinanceCategory.Construction, Building);
            session.RaiseAccommodationChanged(Building);
            return new OptionChangeResult(OptionChangeKind.Disabled, refund);
        }

        /// <summary>Half of <paramref name="paidTaler"/>, rounded down.</summary>
        public static long RefundOf(long paidTaler) => paidTaler / 2;
    }
}
