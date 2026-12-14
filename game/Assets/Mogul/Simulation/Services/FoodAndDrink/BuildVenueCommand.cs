using Mogul.Simulation.Economy;
using Mogul.Simulation.Session;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.FoodAndDrink
{
    /// <summary>What building a venue did: the venue (null if invalid or not paid for), the check, the price and the payment.</summary>
    public readonly struct BuildVenueResult
    {
        public BuildVenueResult(BuiltVenue venue, VenuePlacementResult placement, Quote quote = null, Affordability affordability = default)
        {
            Venue = venue;
            Placement = placement;
            Quote = quote;
            Affordability = affordability;
        }

        public BuiltVenue Venue { get; }

        public VenuePlacementResult Placement { get; }

        /// <summary>The price at build time; null when the spot was invalid.</summary>
        public Quote Quote { get; }

        public Affordability Affordability { get; }

        public bool Built => Venue != null;
    }

    /// <summary>
    /// The player's "build this venue" (game-play-food-drink-catalogue-expansion design §8): checks the spot again, prices
    /// it (design cost plus trees), charges it through the ledger, adds the venue with its rotation, floor height and build
    /// date and removes the trees under it. An invalid, locked, unaffordable or re-priced one changes nothing. Legacy
    /// designs are never built.
    /// </summary>
    public sealed class BuildVenueCommand
    {
        /// <param name="quote">The price the tool showed; the build is refused when it no longer matches. Null: charge the price at build time.</param>
        public BuildVenueCommand(string designId, float2 centre, float yawDegrees, Quote quote = null)
        {
            DesignId = designId;
            Centre = centre;
            YawDegrees = yawDegrees;
            Quote = quote;
        }

        public string DesignId { get; }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public Quote Quote { get; }

        public BuildVenueResult Execute(GameSession session)
        {
            var design = VenueCatalogue.Get(DesignId);
            var placement = session.CheckVenue(design, Centre, YawDegrees);
            if (!placement.IsValid || design.IsLegacy)
            {
                return new BuildVenueResult(null, placement);
            }

            var price = session.QuoteVenue(DesignId, placement);
            var paid = session.ChargeBuild(price, Quote, DesignId);
            return paid.IsOk
                ? new BuildVenueResult(session.AddVenue(DesignId, Centre, YawDegrees, placement), placement, price, paid)
                : new BuildVenueResult(null, placement, price, paid);
        }
    }
}
