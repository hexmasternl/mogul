using Mogul.Simulation.Economy;
using Mogul.Simulation.Session;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Apartments
{
    /// <summary>
    /// What building an apartment did: the apartment (null if the spot was invalid or not paid for), the check it was
    /// built from, the price and whether the balance paid for it.
    /// </summary>
    public readonly struct BuildApartmentResult
    {
        public BuildApartmentResult(BuiltApartment apartment, ApartmentPlacementResult placement, Quote quote = null,
            Affordability affordability = default)
        {
            Apartment = apartment;
            Placement = placement;
            Quote = quote;
            Affordability = affordability;
        }

        public BuiltApartment Apartment { get; }

        public ApartmentPlacementResult Placement { get; }

        /// <summary>The price at build time; null when the spot was invalid.</summary>
        public Quote Quote { get; }

        /// <summary>Whether the balance paid for the apartment (not checked when the spot was invalid).</summary>
        public Affordability Affordability { get; }

        public bool Built => Apartment != null;
    }

    /// <summary>
    /// The player's "build this apartment" (game-play-build-appartments design §1). It checks the spot again against
    /// the session, so a stale preview never builds an invalid apartment; a valid spot is priced again and charged
    /// (game-play-economy design §3), then adds the apartment, removes the trees under it
    /// (<see cref="GameSession.TreesCleared"/>) and raises <see cref="GameSession.ApartmentBuilt"/>. An invalid,
    /// unaffordable or re-priced one changes nothing.
    /// </summary>
    public sealed class BuildApartmentCommand
    {
        /// <param name="quote">The price the tool showed; the build is refused when it no longer matches. Null: charge the price at build time.</param>
        public BuildApartmentCommand(string designId, float2 centre, float yawDegrees, Quote quote = null)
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

        public BuildApartmentResult Execute(GameSession session)
        {
            var design = ApartmentCatalogue.Get(DesignId);
            var placement = session.CheckApartment(design, Centre, YawDegrees);
            if (!placement.IsValid)
            {
                return new BuildApartmentResult(null, placement);
            }

            var price = session.QuoteApartment(design, placement);
            var paid = session.ChargeBuild(price, Quote, DesignId);
            return paid.IsOk
                ? new BuildApartmentResult(session.AddApartment(DesignId, Centre, YawDegrees, placement), placement, price, paid)
                : new BuildApartmentResult(null, placement, price, paid);
        }
    }
}
