using System.Collections.Generic;
using Mogul.Simulation.Terrain.Editing;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Applying lift station levellings (lift-station-levelling "Applied with the lift and saved"): the same path as a
    /// flatten, so the height field, the terrain tiles, the snow and the steepness follow, and the change is saved as a
    /// terrain edit (height differences from the base map).
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>
        /// Writes each levelling's heights in order (each was planned on the ground the earlier ones leave), removes
        /// their trees and rocks and raises <see cref="TerrainEdited"/>, <see cref="TreesCleared"/> and
        /// <see cref="RocksCleared"/>. Called by the lift build commands after charging, right before the lift is added.
        /// </summary>
        internal void ApplyLevellings(IReadOnlyList<StationLevellingPlan> levellings)
        {
            if (levellings == null || levellings.Count == 0)
            {
                return;
            }

            var trees = new List<int>();
            var rocks = new List<int>();
            foreach (var plan in levellings)
            {
                if (Field != null)
                {
                    RememberBase(plan.Region);
                    plan.ApplyTo(Field);
                    RoundToCentimetres(plan.Region);
                }

                foreach (var t in plan.Trees)
                {
                    if (_removedTrees.Add(t))
                    {
                        trees.Add(t);
                    }
                }

                foreach (var r in plan.Rocks)
                {
                    if (_removedRocks.Add(r))
                    {
                        rocks.Add(r);
                    }
                }

                if (Field != null)
                {
                    TerrainEdited?.Invoke(plan.Region);
                }
            }

            if (trees.Count > 0)
            {
                trees.Sort();
                TreesCleared?.Invoke(trees.ToArray());
            }

            if (rocks.Count > 0)
            {
                rocks.Sort();
                RocksCleared?.Invoke(rocks.ToArray());
            }
        }

        /// <summary><see cref="ApplyLevellings"/>, then <paramref name="plan"/> (so a build command can apply and add in one expression).</summary>
        internal T Levelled<T>(T plan, IReadOnlyList<StationLevellingPlan> levellings)
        {
            ApplyLevellings(levellings);
            return plan;
        }
    }
}
