using Mogul.Simulation.Economy;
using Mogul.Simulation.Session;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Hotels
{
    /// <summary>What building a hotel did: the hotel (null if refused), its check, price and payment.</summary>
    public readonly struct BuildHotelResult
    {
        public BuildHotelResult(BuiltHotel hotel, HotelPlacementResult placement, Quote quote = null, Affordability affordability = default)
        {
            Hotel = hotel;
            Placement = placement;
            Quote = quote;
            Affordability = affordability;
        }

        public BuiltHotel Hotel { get; }

        public HotelPlacementResult Placement { get; }

        /// <summary>The price at build time; null when the spot was invalid.</summary>
        public Quote Quote { get; }

        public Affordability Affordability { get; }

        public bool Built => Hotel != null;
    }

    /// <summary>
    /// The player's "build this hotel" (hotel-build-tool "Placing builds the hotel", design D2): checks the spot again
    /// against the session, prices it (the design's cost scaled by rooms plus the trees under it) and charges it, then adds
    /// the hotel with its layout, position and rotation, records its build date and value, removes the trees under it and
    /// raises <see cref="GameSession.HotelBuilt"/>. An invalid, locked, unaffordable or re-priced build changes nothing.
    /// </summary>
    public sealed class BuildHotelCommand
    {
        /// <param name="quote">The price the tool showed; the build is refused when it no longer matches. Null: charge the price at build time.</param>
        public BuildHotelCommand(in HotelLayout layout, float2 position, float yawDegrees, Quote quote = null)
        {
            Layout = layout;
            Position = position;
            YawDegrees = yawDegrees;
            Quote = quote;
        }

        public HotelLayout Layout { get; }

        /// <summary>The centre of the entrance block's front edge.</summary>
        public float2 Position { get; }

        public float YawDegrees { get; }

        public Quote Quote { get; }

        public BuildHotelResult Execute(GameSession session)
        {
            var placement = session.CheckHotel(Layout, Position, YawDegrees);
            if (!placement.IsValid)
            {
                return new BuildHotelResult(null, placement);
            }

            var price = session.QuoteHotel(Layout, placement);
            var paid = session.ChargeBuild(price, Quote, Layout.DesignId);
            return paid.IsOk
                ? new BuildHotelResult(session.AddHotel(Layout, Position, YawDegrees, placement), placement, price, paid)
                : new BuildHotelResult(null, placement, price, paid);
        }
    }
}
