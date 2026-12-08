using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Services;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>Service buildings in the game (game-play-build-service-buildings design §5).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The service buildings built in this game, with their vehicles.</summary>
        public ServiceBuildingRegistry ServiceBuildings { get; } = new ServiceBuildingRegistry();

        /// <summary>
        /// The map's valley, apron and mountain, for buildings limited to the valley; null (no limit) in sessions
        /// without a map. Set by whoever loads the map.
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the base map's settings when the map is loaded; not player state.")]
        public IMapRegions Regions { get; set; }

        /// <summary>Raised after a service building is added to <see cref="ServiceBuildings"/> (after <see cref="TreesCleared"/>).</summary>
        public event Action<BuiltServiceBuilding> ServiceBuildingBuilt;

        /// <summary>Same as <see cref="BuildingFootprints"/> (kept for existing callers; a new list per call).</summary>
        public IReadOnlyList<BuildingFootprint> BuiltFootprints => BuildingFootprints();

        /// <summary>
        /// Checks a service building placement against the terrain, the regions, the built apartments and service
        /// buildings and the standing trees, without changing anything (for previews).
        /// </summary>
        public ServiceBuildingPlacementResult CheckServiceBuilding(in ServiceBuildingDesign design, float2 centre, float yawDegrees)
        {
            if (Field == null)
            {
                throw new InvalidOperationException("This session has no height field to place buildings on.");
            }

            var result = ServiceBuildingPlacement.Evaluate(Field, Regions, design, centre, yawDegrees, BuildingFootprints(), Trees, _removedTrees);
            if (result.IsValid && !InPlayAreaAll(result.Outline))
            {
                return result.WithIssue(ServicePlacementIssue.OutsidePlayArea);
            }

            return result.IsValid && OnSlope(result.Outline) ? result.WithIssue(ServicePlacementIssue.OnSlope) : result;
        }

        internal BuiltServiceBuilding AddServiceBuilding(string designId, float2 centre, float yawDegrees, in ServiceBuildingPlacementResult placement)
        {
            var building = ServiceBuildings.Add(designId, centre, yawDegrees, placement);
            RecordBuilt(Mogul.Simulation.Structures.StructureKind.ServiceBuilding, building.Id);
            ClearTrees(placement.Trees);
            ServiceBuildingBuilt?.Invoke(building);
            return building;
        }

        private void ClearTrees(int[] trees)
        {
            foreach (var tree in trees)
            {
                _removedTrees.Add(tree);
            }

            if (trees.Length > 0)
            {
                TreesCleared?.Invoke(trees);
            }
        }
    }
}
