using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.SkiSchool
{
    public readonly struct SkiSchoolPlacementResult
    {
        public SkiSchoolPlacementResult(SkiPlacementIssue issue, float floorAltitude, float minGroundAltitude, float2[] outline, int[] trees)
        {
            Issue = issue;
            FloorAltitude = floorAltitude;
            MinGroundAltitude = minGroundAltitude;
            Outline = outline ?? Array.Empty<float2>();
            Trees = trees ?? Array.Empty<int>();
        }

        public bool IsValid => Issue == SkiPlacementIssue.None;

        public SkiPlacementIssue Issue { get; }

        /// <summary>Altitude of the floor: the highest terrain sample under the footprint.</summary>
        public float FloorAltitude { get; }

        /// <summary>The lowest terrain sample under the footprint; the stone plinth reaches below it.</summary>
        public float MinGroundAltitude { get; }

        /// <summary>The footprint's 4 corners on the map (X, Z): front-left, front-right, back-right, back-left. Also for invalid placements.</summary>
        public float2[] Outline { get; }

        /// <summary>Indices (ascending) of the standing trees whose trunks are inside the footprint; building removes them.</summary>
        public int[] Trees { get; }

        public SkiSchoolPlacementResult WithIssue(SkiPlacementIssue issue) =>
            new SkiSchoolPlacementResult(issue, FloorAltitude, MinGroundAltitude, Outline, Trees);
    }

    /// <summary>
    /// Where a ski school may stand (assets-ski-school design §3), the apartment way with the school's limits: the
    /// whole footprint on the map, nowhere steeper than 10° (each 1 m sample measured over one grid spacing, as for
    /// apartments), no more than 2 m between the highest and lowest sample, then no overlap with built footprints.
    /// The floor sits at the highest sample with a plinth down to the ground. Pure and deterministic.
    /// </summary>
    public static class SkiSchoolPlacement
    {
        /// <summary>As <see cref="ApartmentPlacement.SampleStepM"/>.</summary>
        public const float SampleStepM = ApartmentPlacement.SampleStepM;

        public static BuildingFootprint Footprint(float2 centre, float yawDegrees) =>
            new BuildingFootprint(centre, yawDegrees, SkiSchoolCatalogue.SchoolItem.FootprintM);

        /// <summary>Checks a placement; changes nothing.</summary>
        public static SkiSchoolPlacementResult Evaluate(HeightField field, float2 centre, float yawDegrees,
            IReadOnlyList<BuildingFootprint> built, TreeGridIndex trees, ICollection<int> removedTrees = null)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            var size = SkiSchoolCatalogue.SchoolItem.FootprintM;
            var half = size * 0.5f;
            var outline = new[]
            {
                ApartmentPlacement.ToWorld(centre, yawDegrees, new float2(-half.x, half.y)),
                ApartmentPlacement.ToWorld(centre, yawDegrees, new float2(half.x, half.y)),
                ApartmentPlacement.ToWorld(centre, yawDegrees, new float2(half.x, -half.y)),
                ApartmentPlacement.ToWorld(centre, yawDegrees, new float2(-half.x, -half.y)),
            };

            foreach (var p in outline)
            {
                if (p.x < 0f || p.y < 0f || p.x > field.WidthMetres || p.y > field.DepthMetres)
                {
                    return new SkiSchoolPlacementResult(SkiPlacementIssue.OutsideMap, 0f, 0f, outline, null);
                }
            }

            var nx = (int)math.ceil(size.x / SampleStepM) + 1;
            var nz = (int)math.ceil(size.y / SampleStepM) + 1;
            var stepX = size.x / (nx - 1);
            var stepZ = size.y / (nz - 1);
            var maxGradient = math.tan(math.radians(SkiSchoolCatalogue.SchoolMaxSteepnessDegrees));
            var max = float.MinValue;
            var min = float.MaxValue;
            var steep = false;
            for (var iz = 0; iz < nz; iz++)
            {
                for (var ix = 0; ix < nx; ix++)
                {
                    var p = ApartmentPlacement.ToWorld(centre, yawDegrees, new float2(-half.x + ix * stepX, -half.y + iz * stepZ));
                    var a = field.AltitudeAt(p.x, p.y);
                    max = math.max(max, a);
                    min = math.min(min, a);
                    steep = steep || SkiGardenPlacement.GradientAt(field, p) > maxGradient;
                }
            }

            var footprint = Footprint(centre, yawDegrees);
            var issue = steep ? SkiPlacementIssue.TooSteep
                : max - min > SkiSchoolCatalogue.SchoolMaxReliefM ? SkiPlacementIssue.TooUneven
                : footprint.OverlapsAny(built) ? SkiPlacementIssue.SpaceTaken
                : SkiPlacementIssue.None;
            return new SkiSchoolPlacementResult(issue, max, min, outline, footprint.TreesInside(trees, removedTrees));
        }
    }
}
