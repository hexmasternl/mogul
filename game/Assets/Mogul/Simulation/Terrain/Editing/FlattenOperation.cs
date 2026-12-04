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

    /// <summary>
    /// What <c>GameSession.Flatten</c> did: the plan it checked, its issues, whether it was applied, and its price and
    /// whether the balance paid for it (game-play-economy; not checked when the plan had issues).
    /// </summary>
    public readonly struct FlattenResult
    {
        public FlattenResult(FlattenPlan plan, IReadOnlyList<FlattenIssue> issues, bool applied,
            Mogul.Simulation.Economy.Quote quote = null, Mogul.Simulation.Economy.Affordability affordability = default)
        {
            Plan = plan;
            Issues = issues;
            Applied = applied;
            Quote = quote;
            Affordability = affordability;
        }

        public FlattenPlan Plan { get; }

        public IReadOnlyList<FlattenIssue> Issues { get; }

        public bool Applied { get; }

        /// <summary>The price at apply time; null when the plan had issues.</summary>
        public Mogul.Simulation.Economy.Quote Quote { get; }

        public Mogul.Simulation.Economy.Affordability Affordability { get; }
    }
}
