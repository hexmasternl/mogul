using Mogul.Simulation.Economy;
using Mogul.Simulation.Session;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.Amenities
{
    /// <summary>What building an amenity did: the amenity (null if invalid or not paid for), the check, the price and the payment.</summary>
    public readonly struct BuildAmenityResult
    {
        public BuildAmenityResult(BuiltAmenity amenity, ServiceBuildingPlacementResult placement, Quote quote = null, Affordability affordability = default)
        {
            Amenity = amenity;
            Placement = placement;
            Quote = quote;
            Affordability = affordability;
        }

        public BuiltAmenity Amenity { get; }

        public ServiceBuildingPlacementResult Placement { get; }

        /// <summary>The price at build time; null when the spot was invalid.</summary>
        public Quote Quote { get; }

        public Affordability Affordability { get; }

        public bool Built => Amenity != null;
    }

    /// <summary>
    /// The player's "build this amenity" (game-play-guest-amenities design §1–2): checks the spot again, prices it (design
    /// cost plus trees), charges it through the ledger, adds the amenity with its build date and removes the trees under
    /// it. An invalid, unaffordable or re-priced one changes nothing.
    /// </summary>
    public sealed class BuildAmenityCommand
    {
        /// <param name="quote">The price the tool showed; the build is refused when it no longer matches. Null: charge the price at build time.</param>
        public BuildAmenityCommand(string designId, float2 centre, float yawDegrees, Quote quote = null)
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

        public BuildAmenityResult Execute(GameSession session)
        {
            var placement = session.CheckAmenity(AmenityCatalogue.Get(DesignId), Centre, YawDegrees);
            if (!placement.IsValid)
            {
                return new BuildAmenityResult(null, placement);
            }

            var price = session.QuoteAmenity(DesignId, placement);
            var paid = session.ChargeBuild(price, Quote, DesignId);
            return paid.IsOk
                ? new BuildAmenityResult(session.AddAmenity(DesignId, Centre, YawDegrees, placement), placement, price, paid)
                : new BuildAmenityResult(null, placement, price, paid);
        }
    }
}
