using Mogul.Simulation.Session;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.SkiSchool
{
    /// <summary>What building a ski garden did: the garden (null if the spot was invalid) and the check it was built from.</summary>
    public readonly struct BuildSkiGardenResult
    {
        public BuildSkiGardenResult(BuiltSkiGarden garden, SkiGardenPlacementResult placement)
        {
            Garden = garden;
            Placement = placement;
        }

        public BuiltSkiGarden Garden { get; }

        public SkiGardenPlacementResult Placement { get; }

        public bool Built => Garden != null;
    }

    /// <summary>What building a ski school did: the school (null if refused) and the check it was built from.</summary>
    public readonly struct BuildSkiSchoolResult
    {
        public BuildSkiSchoolResult(BuiltSkiSchool school, SkiSchoolPlacementResult placement)
        {
            School = school;
            Placement = placement;
        }

        public BuiltSkiSchool School { get; }

        public SkiSchoolPlacementResult Placement { get; }

        public bool Built => School != null;
    }

    /// <summary>
    /// The player's "build a ski garden". It checks the spot again against the session, so a stale preview never
    /// builds on an invalid spot; a valid spot adds the garden, removes the trees under it
    /// (<see cref="GameSession.TreesCleared"/>) and raises <see cref="GameSession.SkiGardenBuilt"/>. An invalid one changes nothing.
    /// </summary>
    public sealed class BuildSkiGardenCommand
    {
        public BuildSkiGardenCommand(float2 centre, float yawDegrees)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
        }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public BuildSkiGardenResult Execute(GameSession session)
        {
            var placement = session.CheckSkiGarden(Centre, YawDegrees);
            return placement.IsValid
                ? new BuildSkiGardenResult(session.AddSkiGarden(Centre, YawDegrees, placement), placement)
                : new BuildSkiGardenResult(null, placement);
        }
    }

    /// <summary>
    /// The player's "build a ski school": as <see cref="BuildSkiGardenCommand"/>, and refused
    /// (<see cref="SkiPlacementIssue.NoSkiGarden"/>) while the resort has no ski garden. A new school has 3 instructors
    /// and raises <see cref="GameSession.SkiSchoolBuilt"/>.
    /// </summary>
    public sealed class BuildSkiSchoolCommand
    {
        public BuildSkiSchoolCommand(float2 centre, float yawDegrees)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
        }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public BuildSkiSchoolResult Execute(GameSession session)
        {
            var placement = session.CheckSkiSchool(Centre, YawDegrees);
            return placement.IsValid
                ? new BuildSkiSchoolResult(session.AddSkiSchool(Centre, YawDegrees, placement), placement)
                : new BuildSkiSchoolResult(null, placement);
        }
    }
}
