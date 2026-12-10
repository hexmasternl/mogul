using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.Amenities
{
    /// <summary>
    /// Where an amenity may stand (amenity-placement spec, design §2): the slope-side retail rules — anywhere on the map,
    /// at most 8° and 1.5 m relief under the footprint, level on a plinth at the highest point, trees under it removed,
    /// no overlap with any built building. It is the shared service-building evaluation with the map-wide region (the
    /// same call the slope-side retail designs use), so retail and amenities can't drift apart.
    /// </summary>
    public static class AmenityPlacement
    {
        public static ServiceBuildingPlacementResult Evaluate(HeightField field, IMapRegions regions, in AmenityDesign design, float2 centre,
            float yawDegrees, IReadOnlyList<BuildingFootprint> built, TreeGridIndex trees, ICollection<int> removedTrees = null) =>
            ServiceBuildingPlacement.Evaluate(field, regions, design.FootprintM, design.ValleyOnly, centre, yawDegrees, built, trees, removedTrees);
    }
}
