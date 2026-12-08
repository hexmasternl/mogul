using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Lodging
{
    /// <summary>
    /// How a chalet, guesthouse or hostel sits on the terrain (game-play-chalets-guesthouses-hostels design §2,
    /// lodging-placement spec): the apartment slope, floor, pole and tree check over the design's footprint
    /// (<see cref="ApartmentPlacement.EvaluateFootprint(HeightField, float2, float2, float)"/>), plus the region rule for
    /// valley-only designs. Reasons in order: outside the map, outside the valley, too steep, too uneven, space taken.
    /// Pure and deterministic; a check never removes trees.
    /// </summary>
    public static class LodgingPlacement
    {
        /// <summary>Distance between region samples along the footprint's outline (as <c>HotelPlacement</c>).</summary>
        public const float RegionSampleStepM = 2f;

        /// <summary>The terrain and region check only (no overlap, no trees).</summary>
        public static ApartmentPlacementResult Evaluate(HeightField field, IMapRegions regions, in LodgingDesign design, float2 centre,
            float yawDegrees)
        {
            var result = ApartmentPlacement.EvaluateFootprint(field, design.FootprintM, centre, yawDegrees);
            if (result.Issue == PlacementIssue.OutsideMap)
            {
                return result;
            }

            return design.ValleyOnly && LeavesValley(regions, design.FootprintM, centre, yawDegrees)
                ? result.WithIssue(PlacementIssue.OutsideValley)
                : result;
        }

        /// <summary>
        /// The check in a game: the terrain and region check, then — only when those passed — overlap with
        /// <paramref name="built"/> ("space taken"), and the standing trees whose trunks are inside the footprint.
        /// </summary>
        public static ApartmentPlacementResult Evaluate(HeightField field, IMapRegions regions, in LodgingDesign design, float2 centre,
            float yawDegrees, IReadOnlyList<BuildingFootprint> built, TreeGridIndex trees, ICollection<int> removedTrees = null)
        {
            var result = ApartmentPlacement.EvaluateFootprint(field, design.FootprintM, centre, yawDegrees, built, trees, removedTrees);
            if (result.Issue == PlacementIssue.OutsideMap)
            {
                return result;
            }

            if (design.ValleyOnly && LeavesValley(regions, design.FootprintM, centre, yawDegrees))
            {
                return result.WithIssue(PlacementIssue.OutsideValley);
            }

            return result;
        }

        /// <summary>
        /// True when any point of the rotated footprint's outline (sampled every <see cref="RegionSampleStepM"/>, corners
        /// included) is not in the valley. The valley lies below an edge line that is a function of X, so the footprint is in
        /// the valley exactly when its outline is (see <c>HotelPlacement</c>). No regions: everything counts as valley.
        /// </summary>
        public static bool LeavesValley(IMapRegions regions, float2 footprintM, float2 centre, float yawDegrees)
        {
            if (regions == null)
            {
                return false;
            }

            var h = footprintM * 0.5f;
            var corners = new[]
            {
                ApartmentPlacement.ToWorld(centre, yawDegrees, new float2(-h.x, -h.y)),
                ApartmentPlacement.ToWorld(centre, yawDegrees, new float2(h.x, -h.y)),
                ApartmentPlacement.ToWorld(centre, yawDegrees, new float2(h.x, h.y)),
                ApartmentPlacement.ToWorld(centre, yawDegrees, new float2(-h.x, h.y)),
            };
            for (var i = 0; i < 4; i++)
            {
                var a = corners[i];
                var b = corners[(i + 1) % 4];
                var n = (int)math.ceil(math.distance(a, b) / RegionSampleStepM);
                for (var k = 0; k < n; k++)
                {
                    var p = a + (b - a) * (k / (float)n);
                    if (regions.Classify(p.x, p.y) != MapRegion.Valley)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
