using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Session;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Lodging
{
    /// <summary>What building a lodging design did: the building (null if refused), its check, price and payment.</summary>
    public readonly struct BuildLodgingResult
    {
        public BuildLodgingResult(BuiltLodging lodging, ApartmentPlacementResult placement, Quote quote = null, Affordability affordability = default)
        {
            Lodging = lodging;
            Placement = placement;
            Quote = quote;
            Affordability = affordability;
        }

        public BuiltLodging Lodging { get; }

        public ApartmentPlacementResult Placement { get; }

        /// <summary>The price at build time; null when the spot was invalid.</summary>
        public Quote Quote { get; }

        public Affordability Affordability { get; }

        public bool Built => Lodging != null;
    }

    /// <summary>
    /// The player's "build this chalet, guesthouse or hostel" (design §1, lodging-catalogue "Lodging in the price list").
    /// Checks the spot again against the session, prices it (build cost plus the trees under it) and charges it, then adds
    /// the building, records its build date, removes the trees under it and raises <see cref="GameSession.LodgingBuilt"/>.
    /// An invalid, unaffordable or re-priced build changes nothing.
    /// </summary>
    public sealed class BuildLodgingCommand
    {
        /// <param name="quote">The price the tool showed; the build is refused when it no longer matches. Null: charge the price at build time.</param>
        public BuildLodgingCommand(string designId, float2 centre, float yawDegrees, Quote quote = null)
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

        public BuildLodgingResult Execute(GameSession session)
        {
            var design = LodgingCatalogue.Get(DesignId);
            var placement = session.CheckLodging(design, Centre, YawDegrees);
            if (!placement.IsValid)
            {
                return new BuildLodgingResult(null, placement);
            }

            var price = session.QuoteLodging(design, placement);
            var paid = session.ChargeBuild(price, Quote, DesignId);
            return paid.IsOk
                ? new BuildLodgingResult(session.AddLodging(DesignId, Centre, YawDegrees, placement), placement, price, paid)
                : new BuildLodgingResult(null, placement, price, paid);
        }
    }
}
