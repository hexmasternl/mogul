using Mogul.Simulation.Session;
using Unity.Mathematics;

namespace Mogul.Simulation.Services
{
    /// <summary>What building a service building did: the building (null if the spot was invalid) and the check it was built from.</summary>
    public readonly struct BuildServiceBuildingResult
    {
        public BuildServiceBuildingResult(BuiltServiceBuilding building, ServiceBuildingPlacementResult placement)
        {
            Building = building;
            Placement = placement;
        }

        public BuiltServiceBuilding Building { get; }

        public ServiceBuildingPlacementResult Placement { get; }

        public bool Built => Building != null;
    }

    /// <summary>
    /// The player's "build this service building" (design §5). It checks the spot again against the session, so a
    /// stale preview never builds on an invalid spot; a valid spot adds the building with one vehicle per parking spot,
    /// removes the trees under it (<see cref="GameSession.TreesCleared"/>) and raises
    /// <see cref="GameSession.ServiceBuildingBuilt"/>. An invalid one changes nothing.
    /// </summary>
    public sealed class BuildServiceBuildingCommand
    {
        public BuildServiceBuildingCommand(string designId, float2 centre, float yawDegrees)
        {
            DesignId = designId;
            Centre = centre;
            YawDegrees = yawDegrees;
        }

        public string DesignId { get; }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public BuildServiceBuildingResult Execute(GameSession session)
        {
            var placement = session.CheckServiceBuilding(ServiceBuildingCatalogue.Get(DesignId), Centre, YawDegrees);
            return placement.IsValid
                ? new BuildServiceBuildingResult(session.AddServiceBuilding(DesignId, Centre, YawDegrees, placement), placement)
                : new BuildServiceBuildingResult(null, placement);
        }
    }
}
