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

        /// <summary>The footprints of every built apartment and service building, for the overlap checks (a new list per call).</summary>
        public IReadOnlyList<BuildingFootprint> BuiltFootprints
        {
            get
            {
                var all = new List<BuildingFootprint>(Apartments.Footprints.Count + ServiceBuildings.Footprints.Count);
                all.AddRange(Apartments.Footprints);
                all.AddRange(ServiceBuildings.Footprints);
                return all;
            }
        }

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

            return ServiceBuildingPlacement.Evaluate(Field, Regions, design, centre, yawDegrees, BuiltFootprints, Trees, _removedTrees);
        }

        internal BuiltServiceBuilding AddServiceBuilding(string designId, float2 centre, float yawDegrees, in ServiceBuildingPlacementResult placement)
        {
            var building = ServiceBuildings.Add(designId, centre, yawDegrees, placement);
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
