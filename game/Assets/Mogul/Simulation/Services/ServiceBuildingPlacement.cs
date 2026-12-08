using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;

namespace Mogul.Simulation.Services
{
    /// <summary>Why a service building placement is refused, in check order; the build tool turns it into text.</summary>
    public enum ServicePlacementIssue
    {
        None,
        OutsideMap,
        OutsideValley,
        TooSteep,
        TooUneven,

        /// <summary>The footprint overlaps a built apartment or service building.</summary>
        SpaceTaken,

        /// <summary>The footprint overlaps a built slope (slope-network "Slopes block other buildings").</summary>
        OnSlope,

        /// <summary>Part of it lies outside the revealed play area (game-play-area-unlocks design §7).</summary>
        OutsidePlayArea,
    }

    public readonly struct ServiceBuildingPlacementResult
    {
        public ServiceBuildingPlacementResult(ServicePlacementIssue issue, float floorAltitude, float minGroundAltitude, float2[] outline, int[] trees)
        {
            Issue = issue;
            FloorAltitude = floorAltitude;
            MinGroundAltitude = minGroundAltitude;
            Outline = outline ?? Array.Empty<float2>();
            Trees = trees ?? Array.Empty<int>();
        }

        public bool IsValid => Issue == ServicePlacementIssue.None;

        public ServiceBuildingPlacementResult WithIssue(ServicePlacementIssue issue) =>
            new ServiceBuildingPlacementResult(issue, FloorAltitude, MinGroundAltitude, Outline, Trees);

        public ServicePlacementIssue Issue { get; }

        /// <summary>Altitude of the floor and forecourt: the highest terrain sample under the footprint.</summary>
        public float FloorAltitude { get; }

        /// <summary>The lowest terrain sample under the footprint; the plinth reaches below it.</summary>
        public float MinGroundAltitude { get; }

        /// <summary>The footprint's 4 corners on the map (X, Z): front-left, front-right, back-right, back-left. Also for invalid placements.</summary>
        public float2[] Outline { get; }

        /// <summary>Indices (ascending) of the standing trees whose trunks are inside the footprint; building removes them.</summary>
        public int[] Trees { get; }
    }

    /// <summary>
    /// Where a service building may stand (game-play-build-service-buildings design §2): the whole footprint on the
    /// map, a valley-only design wholly in the valley, nowhere steeper than 8° (over one grid spacing) and no more than
    /// 1.5 m between the highest and lowest sample, then no overlap with built footprints. The floor sits at the
    /// highest sample. Pure and deterministic.
    /// </summary>
    public static class ServiceBuildingPlacement
    {
        public const float MaxSteepnessDegrees = 8f;
        public const float MaxReliefM = 1.5f;
        public const float SampleStepM = 2f;

        /// <summary>Building-frame point to the map: yaw turns clockwise seen from above (Unity Y rotation).</summary>
        public static float2 ToWorld(float2 centre, float yawDegrees, float2 local) => ApartmentPlacement.ToWorld(centre, yawDegrees, local);

        /// <summary>The footprint of <paramref name="design"/> at a centre and yaw.</summary>
        public static BuildingFootprint Footprint(in ServiceBuildingDesign design, float2 centre, float yawDegrees) =>
            new BuildingFootprint(centre, yawDegrees, design.FootprintM);

        /// <summary>
        /// Checks a placement; changes nothing. <paramref name="regions"/> null means no region limit (sessions
        /// without a map); <paramref name="built"/> are the apartments' and service buildings' footprints;
        /// <paramref name="trees"/> minus <paramref name="removedTrees"/> are the standing trees.
        /// </summary>
        public static ServiceBuildingPlacementResult Evaluate(HeightField field, IMapRegions regions, in ServiceBuildingDesign design,
            float2 centre, float yawDegrees, IReadOnlyList<BuildingFootprint> built, TreeGridIndex trees, ICollection<int> removedTrees = null,
            float maxSteepnessDegrees = MaxSteepnessDegrees, float maxReliefM = MaxReliefM) =>
            Evaluate(field, regions, design.FootprintM, design.ValleyOnly, centre, yawDegrees, built, trees, removedTrees,
                maxSteepnessDegrees, maxReliefM);

        /// <summary>
        /// The same check for any footprint (width × depth in metres, forecourt toward +Z) and allowed region
        /// (<paramref name="valleyOnly"/>: the valley only; otherwise the whole map). Retail buildings use this
        /// (game-play-ski-rental-and-shop design §2).
        /// </summary>
        public static ServiceBuildingPlacementResult Evaluate(HeightField field, IMapRegions regions, float2 footprintM, bool valleyOnly,
            float2 centre, float yawDegrees, IReadOnlyList<BuildingFootprint> built, TreeGridIndex trees, ICollection<int> removedTrees = null,
            float maxSteepnessDegrees = MaxSteepnessDegrees, float maxReliefM = MaxReliefM)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            var half = footprintM * 0.5f;
            var outline = new[]
            {
                ToWorld(centre, yawDegrees, new float2(-half.x, half.y)),
                ToWorld(centre, yawDegrees, new float2(half.x, half.y)),
                ToWorld(centre, yawDegrees, new float2(half.x, -half.y)),
                ToWorld(centre, yawDegrees, new float2(-half.x, -half.y)),
            };

            var maxX = field.WidthMetres;
            var maxZ = field.DepthMetres;
            foreach (var p in outline)
            {
                if (p.x < 0f || p.y < 0f || p.x > maxX || p.y > maxZ)
                {
                    return new ServiceBuildingPlacementResult(ServicePlacementIssue.OutsideMap, 0f, 0f, outline, null);
                }
            }

            var footprint = new BuildingFootprint(centre, yawDegrees, footprintM);
            var treesInside = footprint.TreesInside(trees, removedTrees);
            var outsideValley = valleyOnly && regions != null && LeavesValley(regions, outline);

            var nx = (int)math.ceil(footprintM.x / SampleStepM) + 1;
            var nz = (int)math.ceil(footprintM.y / SampleStepM) + 1;
            var stepX = footprintM.x / (nx - 1);
            var stepZ = footprintM.y / (nz - 1);
            var max = float.MinValue;
            var min = float.MaxValue;
            var steep = false;
            for (var iz = 0; iz < nz; iz++)
            {
                for (var ix = 0; ix < nx; ix++)
                {
                    var p = ToWorld(centre, yawDegrees, new float2(-half.x + ix * stepX, -half.y + iz * stepZ));
                    var a = field.AltitudeAt(p.x, p.y);
                    max = math.max(max, a);
                    min = math.min(min, a);
                    if (!steep)
                    {
                        steep = field.SteepnessAt(p.x, p.y, field.Spacing) > maxSteepnessDegrees;
                    }
                }
            }

            var issue = outsideValley ? ServicePlacementIssue.OutsideValley
                : steep ? ServicePlacementIssue.TooSteep
                : max - min > maxReliefM ? ServicePlacementIssue.TooUneven
                : footprint.OverlapsAny(built) ? ServicePlacementIssue.SpaceTaken
                : ServicePlacementIssue.None;
            return new ServiceBuildingPlacementResult(issue, max, min, outline, treesInside);
        }

        /// <summary>
        /// The valley is everything below the valley edge line (a function of X) between the side margins, so the
        /// footprint is in the valley exactly when its outline is (as for hotels). The outline is sampled every
        /// <see cref="SampleStepM"/>.
        /// </summary>
        private static bool LeavesValley(IMapRegions regions, float2[] outline)
        {
            for (var i = 0; i < outline.Length; i++)
            {
                var a = outline[i];
                var b = outline[(i + 1) % outline.Length];
                var n = math.max(1, (int)math.ceil(math.distance(a, b) / SampleStepM));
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
