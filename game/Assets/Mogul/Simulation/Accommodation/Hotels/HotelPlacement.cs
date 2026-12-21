using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Hotels
{
    /// <summary>Why a hotel placement is refused, in order of priority; the build tool turns it into text.</summary>
    public enum HotelPlacementIssue
    {
        None,
        OutsideMap,
        OutsideValley,

        /// <summary>A module overlaps a standing building's footprint (hotel-placement "No overlap with other buildings").</summary>
        SpaceTaken,
        TooSteep,
        TooUneven,

        /// <summary>The footprint overlaps a built slope (a game's check only, after the terrain rules).</summary>
        OnSlope,

        /// <summary>Part of the footprint lies outside the revealed play area (a game's check only, after the terrain rules).</summary>
        OutsidePlayArea,
    }

    public readonly struct HotelPlacementResult
    {
        public HotelPlacementResult(HotelPlacementIssue issue, float floorAltitude, float minGroundAltitude, float2[] outline,
            BuildingFootprint[] footprint = null, int[] trees = null)
        {
            Issue = issue;
            FloorAltitude = floorAltitude;
            MinGroundAltitude = minGroundAltitude;
            Outline = outline ?? System.Array.Empty<float2>();
            Footprint = footprint ?? System.Array.Empty<BuildingFootprint>();
            Trees = trees ?? System.Array.Empty<int>();
        }

        /// <summary>One rectangle per module (<see cref="HotelFootprint"/>); empty from the terrain-only check.</summary>
        public BuildingFootprint[] Footprint { get; }

        /// <summary>Indices (ascending) of the standing trees under the footprint; building removes them. Empty from the terrain-only check.</summary>
        public int[] Trees { get; }

        public HotelPlacementResult WithIssue(HotelPlacementIssue issue) =>
            new HotelPlacementResult(issue, FloorAltitude, MinGroundAltitude, Outline, Footprint, Trees);

        public bool IsValid => Issue == HotelPlacementIssue.None;

        public HotelPlacementIssue Issue { get; }

        /// <summary>Altitude of the ground floor: the highest terrain sample under the footprint.</summary>
        public float FloorAltitude { get; }

        /// <summary>The lowest terrain sample under the footprint; the plinth reaches below it.</summary>
        public float MinGroundAltitude { get; }

        /// <summary>The hotel's outline on the map (X, Z), closed; also for invalid placements so a preview can show it.</summary>
        public float2[] Outline { get; }
    }

    /// <summary>
    /// Where a hotel may stand (design §5): inside the map, the whole footprint in the valley, nowhere
    /// steeper than 5° across the height cell under any sample (one grid spacing, design §5), and no more than 1.5 m between the highest and lowest sample. The
    /// ground floor sits at the highest sample. Pure and deterministic; allocates only the result.
    /// </summary>
    public static class HotelPlacement
    {
        public const float MaxSteepnessDegrees = 5f;
        public const float MaxReliefM = 1.5f;
        public const float SampleStepM = 2f;

        /// <summary>Hotel-frame point to the map: yaw turns clockwise seen from above (Unity Y rotation).</summary>
        public static float2 ToWorld(float2 position, float yawDegrees, float2 local) => position + HotelGeometry.Rotate(yawDegrees, local);

        public static HotelPlacementResult Evaluate(HeightField field, IMapRegions regions, in HotelLayout layout, float2 position, float yawDegrees) =>
            Evaluate(field, regions, HotelGeometry.Build(layout), position, yawDegrees);

        /// <summary>
        /// The check in a game (hotel-placement "No overlap with other buildings"): the terrain and region check, with
        /// "space taken" when any module overlaps <paramref name="built"/>, after the map and the valley and before too
        /// steep and too uneven; plus the standing trees under the modules. Changes nothing.
        /// </summary>
        public static HotelPlacementResult Evaluate(HeightField field, IMapRegions regions, in HotelLayout layout, float2 position, float yawDegrees,
            IReadOnlyList<BuildingFootprint> built, TreeGridIndex trees, ICollection<int> removedTrees = null)
        {
            var geometry = HotelGeometry.Build(layout);
            var footprint = HotelFootprint.For(geometry, position, yawDegrees);
            var result = Evaluate(field, regions, geometry, position, yawDegrees, footprint, built);
            return result.Issue == HotelPlacementIssue.OutsideMap
                ? result
                : new HotelPlacementResult(result.Issue, result.FloorAltitude, result.MinGroundAltitude, result.Outline, footprint,
                    HotelFootprint.TreesInside(footprint, trees, removedTrees));
        }

        /// <summary>The same check for geometry already built from the layout (the preview keeps it between frames).</summary>
        public static HotelPlacementResult Evaluate(HeightField field, IMapRegions regions, HotelLayoutGeometry geometry, float2 position, float yawDegrees) =>
            Evaluate(field, regions, geometry, position, yawDegrees, null, null);

        private static HotelPlacementResult Evaluate(HeightField field, IMapRegions regions, HotelLayoutGeometry geometry, float2 position, float yawDegrees,
            BuildingFootprint[] footprint, IReadOnlyList<BuildingFootprint> built)
        {
            math.sincos(math.radians(yawDegrees), out var sin, out var cos);
            var outline = new float2[geometry.Outline.Length];
            for (var i = 0; i < outline.Length; i++)
            {
                outline[i] = World(geometry.Outline[i]);
            }

            var maxX = field.WidthMetres;
            var maxZ = field.DepthMetres;
            foreach (var p in outline)
            {
                if (p.x < 0f || p.y < 0f || p.x > maxX || p.y > maxZ)
                {
                    return new HotelPlacementResult(HotelPlacementIssue.OutsideMap, 0f, 0f, outline, footprint);
                }
            }

            var max = float.MinValue;
            var min = float.MaxValue;
            var outsideValley = OutlineLeavesValley(regions, outline);
            var steep = false;
            var maxGradient = math.tan(math.radians(MaxSteepnessDegrees));
            var maxGradientSq = maxGradient * maxGradient;
            foreach (var m in geometry.Modules)
            {
                var fl = World(m.FrontLeft);
                var fr = World(m.FrontRight);
                var br = World(m.BackRight);
                var bl = World(m.BackLeft);
                var across = math.max(math.distance(fl, fr), math.distance(bl, br));
                var deep = math.max(math.distance(fl, bl), math.distance(fr, br));
                var nu = (int)math.ceil(across / SampleStepM) + 1;
                var nv = (int)math.ceil(deep / SampleStepM) + 1;
                for (var iv = 0; iv < nv; iv++)
                {
                    var v = iv / (float)(nv - 1);
                    var left = fl + (bl - fl) * v;
                    var right = fr + (br - fr) * v;
                    for (var iu = 0; iu < nu; iu++)
                    {
                        var u = iu / (float)(nu - 1);
                        var px = left.x + (right.x - left.x) * u;
                        var pz = left.y + (right.y - left.y) * u;
                        var a = Cell(field, px, pz, out var dx, out var dz);
                        if (a > max)
                        {
                            max = a;
                        }

                        if (a < min)
                        {
                            min = a;
                        }

                        steep |= dx * dx + dz * dz > maxGradientSq;
                    }
                }
            }

            var issue = outsideValley ? HotelPlacementIssue.OutsideValley
                : footprint != null && HotelFootprint.OverlapsAny(footprint, built) ? HotelPlacementIssue.SpaceTaken
                : steep ? HotelPlacementIssue.TooSteep
                : max - min > MaxReliefM ? HotelPlacementIssue.TooUneven
                : HotelPlacementIssue.None;
            return new HotelPlacementResult(issue, max, min, outline, footprint);

            float2 World(float2 local) => position + new float2(local.x * cos + local.y * sin, -local.x * sin + local.y * cos);
        }

        /// <summary>
        /// The valley is everything below the valley edge line (a function of X) between the side margins, so a
        /// vertical line through any point of the footprint meets the outline further uphill: the footprint is in
        /// the valley exactly when its outline is. The outline is sampled every <see cref="SampleStepM"/>.
        /// </summary>
        private static bool OutlineLeavesValley(IMapRegions regions, float2[] outline)
        {
            if (regions == null)
            {
                return false; // no regions (test maps): everything counts as valley, as for lodging
            }

            for (var i = 0; i < outline.Length; i++)
            {
                var a = outline[i];
                var b = outline[(i + 1) % outline.Length];
                var n = (int)math.ceil(math.distance(a, b) / SampleStepM);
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

        /// <summary>
        /// Same altitude as <see cref="HeightField.AltitudeAt"/>, plus the slope (dAltitude/dx, dAltitude/dz) of the
        /// height cell there: a gradient over one grid spacing, read from the four corners already loaded. Inlined
        /// math (hot loop: about 900 samples for a widest Large).
        /// </summary>
        private static float Cell(HeightField field, float x, float z, out float slopeX, out float slopeZ)
        {
            var sizeX = field.SizeX;
            var sizeZ = field.SizeZ;
            var gx = x / field.Spacing;
            var gz = z / field.Spacing;
            gx = gx < 0f ? 0f : gx > sizeX - 1 ? sizeX - 1 : gx;
            gz = gz < 0f ? 0f : gz > sizeZ - 1 ? sizeZ - 1 : gz;
            var x0 = (int)gx;
            var z0 = (int)gz;
            if (x0 > sizeX - 2)
            {
                x0 = sizeX - 2;
            }

            if (z0 > sizeZ - 2)
            {
                z0 = sizeZ - 2;
            }

            var fx = gx - x0;
            var fz = gz - z0;
            var heights = field.Heights;
            var i = z0 * sizeX + x0;
            var a = heights[i];
            var b = heights[i + 1];
            var c = heights[i + sizeX];
            var d = heights[i + sizeX + 1];
            var inv = 1f / field.Spacing;
            slopeX = ((b - a) + (d - c - b + a) * fz) * inv;
            slopeZ = ((c - a) + (d - c - b + a) * fx) * inv;
            var ab = a + (b - a) * fx;
            var cd = c + (d - c) * fx;
            return ab + (cd - ab) * fz;
        }
    }
}
