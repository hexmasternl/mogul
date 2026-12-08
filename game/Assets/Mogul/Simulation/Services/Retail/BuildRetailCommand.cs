using Mogul.Simulation.Economy;
using Mogul.Simulation.Session;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.Retail
{
    /// <summary>What building a retail building did: the building (null if invalid or not paid for), the check, the price and the payment.</summary>
    public readonly struct BuildRetailResult
    {
        public BuildRetailResult(BuiltRetail building, ServiceBuildingPlacementResult placement, Quote quote = null, Affordability affordability = default)
        {
            Building = building;
            Placement = placement;
            Quote = quote;
            Affordability = affordability;
        }

        public BuiltRetail Building { get; }

        public ServiceBuildingPlacementResult Placement { get; }

        /// <summary>The price at build time; null when the spot was invalid.</summary>
        public Quote Quote { get; }

        public Affordability Affordability { get; }

        public bool Built => Building != null;
    }

    /// <summary>
    /// The player's "build this retail building" (game-play-ski-rental-and-shop design §2). It checks the spot again
    /// against the session, prices it (design cost plus trees), charges it through the ledger, then adds the building
    /// and removes the trees under it. An invalid, unaffordable or re-priced one changes nothing.
    /// </summary>
    public sealed class BuildRetailCommand
    {
        /// <param name="quote">The price the tool showed; the build is refused when it no longer matches. Null: charge the price at build time.</param>
        public BuildRetailCommand(string designId, float2 centre, float yawDegrees, Quote quote = null)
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

        public BuildRetailResult Execute(GameSession session)
        {
            var placement = session.CheckRetail(RetailCatalogue.Get(DesignId), Centre, YawDegrees);
            if (!placement.IsValid)
            {
                return new BuildRetailResult(null, placement);
            }

            var price = session.QuoteRetail(DesignId, placement);
            var paid = session.ChargeBuild(price, Quote, DesignId);
            return paid.IsOk
                ? new BuildRetailResult(session.AddRetail(DesignId, Centre, YawDegrees, placement), placement, price, paid)
                : new BuildRetailResult(null, placement, price, paid);
        }
    }
}
