using Mogul.Simulation.Session;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Apartments
{
    /// <summary>What building an apartment did: the apartment (null if the spot was invalid) and the check it was built from.</summary>
    public readonly struct BuildApartmentResult
    {
        public BuildApartmentResult(BuiltApartment apartment, ApartmentPlacementResult placement)
        {
            Apartment = apartment;
            Placement = placement;
        }

        public BuiltApartment Apartment { get; }

        public ApartmentPlacementResult Placement { get; }

        public bool Built => Apartment != null;
    }

    /// <summary>
    /// The player's "build this apartment" (game-play-build-appartments design §1). It checks the spot again against
    /// the session, so a stale preview never builds an invalid apartment; a valid spot adds the apartment, removes
    /// the trees under it (<see cref="GameSession.TreesCleared"/>) and raises <see cref="GameSession.ApartmentBuilt"/>.
    /// An invalid one changes nothing.
    /// </summary>
    public sealed class BuildApartmentCommand
    {
        public BuildApartmentCommand(string designId, float2 centre, float yawDegrees)
        {
            DesignId = designId;
            Centre = centre;
            YawDegrees = yawDegrees;
        }

        public string DesignId { get; }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public BuildApartmentResult Execute(GameSession session)
        {
            var placement = session.CheckApartment(ApartmentCatalogue.Get(DesignId), Centre, YawDegrees);
            return placement.IsValid
                ? new BuildApartmentResult(session.AddApartment(DesignId, Centre, YawDegrees, placement), placement)
                : new BuildApartmentResult(null, placement);
        }
    }
}
