using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Editing
{
    /// <summary>An applied flatten as a save would store it (design §8): replaying the plan on the same ground gives the same heights.</summary>
    public readonly struct FlattenOperation
    {
        public FlattenOperation(float2 centre, float side)
        {
            Centre = centre;
            Side = side;
        }

        public float2 Centre { get; }

        public float Side { get; }
    }

    /// <summary>What <c>GameSession.Flatten</c> did: the plan it checked, its issues, and whether it was applied.</summary>
    public readonly struct FlattenResult
    {
        public FlattenResult(FlattenPlan plan, IReadOnlyList<FlattenIssue> issues, bool applied)
        {
            Plan = plan;
            Issues = issues;
            Applied = applied;
        }

        public FlattenPlan Plan { get; }

        public IReadOnlyList<FlattenIssue> Issues { get; }

        public bool Applied { get; }
    }
}
