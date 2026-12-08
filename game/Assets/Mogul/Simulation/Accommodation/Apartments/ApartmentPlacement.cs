using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Apartments
{
    /// <summary>Why a placement is refused; the build tool turns it into localised text.</summary>
    public enum PlacementIssue
    {
        None,
        OutsideMap,
        TooSteep,
        TooUneven,

        /// <summary>The footprint overlaps an apartment already built (apartment-placement: no overlap).</summary>
        SpaceTaken,

        /// <summary>The footprint overlaps a built slope (slope-network "Slopes block other buildings").</summary>
        OnSlope,

        /// <summary>Part of it lies outside the revealed play area (game-play-area-unlocks design §7).</summary>
        OutsidePlayArea,

        /// <summary>A valley-only lodging design reaches outside the valley (lodging-placement "Region check").</summary>
        OutsideValley,
    }

    /// <summary>One vertical pole under an apartment (design §3).</summary>
    public readonly struct PoleSpec
    {
        public PoleSpec(float2 localPosition, float2 worldPosition, float groundAltitude, float length, bool hidden)
        {
            LocalPosition = localPosition;
            WorldPosition = worldPosition;
            GroundAltitude = groundAltitude;
            Length = length;
            Hidden = hidden;
        }

        /// <summary>Position in the apartment's frame (X width, Z depth, origin at the footprint centre).</summary>
        public float2 LocalPosition { get; }

        /// <summary>Map position (X, Z) in metres.</summary>
        public float2 WorldPosition { get; }

        /// <summary>Terrain altitude directly under the pole.</summary>
        public float GroundAltitude { get; }

        /// <summary>From the floor down to its foot, including the <see cref="ApartmentPlacement.PoleEmbedM"/> sunk into the ground.</summary>
        public float Length { get; }

        /// <summary>True where the ground meets the floor, so nothing of the pole shows.</summary>
        public bool Hidden { get; }
    }

    public readonly struct ApartmentPlacementResult
    {
        public ApartmentPlacementResult(PlacementIssue issue, float floorAltitude, float minGroundAltitude, PoleSpec[] poles, int[] trees = null)
        {
            Issue = issue;
            FloorAltitude = floorAltitude;
            MinGroundAltitude = minGroundAltitude;
            Poles = poles ?? System.Array.Empty<PoleSpec>();
            Trees = trees ?? System.Array.Empty<int>();
        }

        /// <summary>Indices (ascending) of the trees whose trunks stand inside the footprint; building removes them.</summary>
        public int[] Trees { get; }

        public ApartmentPlacementResult WithIssue(PlacementIssue issue) => new ApartmentPlacementResult(issue, FloorAltitude, MinGroundAltitude, Poles, Trees);

        public bool IsValid => Issue == PlacementIssue.None;
        public PlacementIssue Issue { get; }

        /// <summary>Altitude of the bottom of the lowest level: the highest terrain point under the footprint.</summary>
        public float FloorAltitude { get; }

        public float MinGroundAltitude { get; }

        /// <summary>The poles, also for an invalid placement so a preview can show them; empty when outside the map.</summary>
        public PoleSpec[] Poles { get; }
    }

    /// <summary>
    /// How an apartment sits on the terrain (design §2–3): slope check over the rotated footprint, floor at
    /// the highest terrain point, and perimeter poles down to the ground. Pure and deterministic.
    /// </summary>
    public static class ApartmentPlacement
    {
        public const float MaxSteepnessDegrees = 15f;
        public const float MaxReliefM = 3f;
        public const float SampleStepM = 1f;
        public const float PoleInsetM = 0.3f;
        public const float MaxPoleSpacingM = 4f;
        public const float PoleEmbedM = 0.5f;
        public const float HiddenBelowM = 0.05f;

        /// <summary>World position of a point in the apartment frame; yaw turns clockwise seen from above (Unity Y rotation).</summary>
        public static float2 ToWorld(float2 centre, float yawDegrees, float2 local)
        {
            math.sincos(math.radians(yawDegrees), out var s, out var c);
            return centre + new float2(local.x * c + local.y * s, -local.x * s + local.y * c);
        }

        /// <summary>
        /// Checks a placement. The map is the height field's extent (the base map is 4,096 m square,
        /// <see cref="MapAltitude.MapSize"/>).
        /// </summary>
        public static ApartmentPlacementResult Evaluate(HeightField field, in ApartmentDesign design, float2 centre, float yawDegrees) =>
            EvaluateFootprint(field, design.FootprintM, centre, yawDegrees);

        /// <summary>
        /// The terrain check of any building on poles with a rectangular footprint of <paramref name="footprintM"/> (width X ×
        /// depth Z): apartments and lodging (game-play-chalets-guesthouses-hostels design §2) share it.
        /// </summary>
        public static ApartmentPlacementResult EvaluateFootprint(HeightField field, float2 footprintM, float2 centre, float yawDegrees)
        {
            var half = footprintM * 0.5f;
            var maxX = field.WidthMetres;
            var maxZ = field.DepthMetres;
            for (var i = 0; i < 4; i++)
            {
                var corner = ToWorld(centre, yawDegrees, new float2(i % 2 == 0 ? -half.x : half.x, i < 2 ? -half.y : half.y));
                if (corner.x < 0f || corner.y < 0f || corner.x > maxX || corner.y > maxZ)
                {
                    return new ApartmentPlacementResult(PlacementIssue.OutsideMap, 0f, 0f, null);
                }
            }

            var nx = (int)math.ceil(footprintM.x / SampleStepM) + 1;
            var nz = (int)math.ceil(footprintM.y / SampleStepM) + 1;
            var stepX = footprintM.x / (nx - 1);
            var stepZ = footprintM.y / (nz - 1);
            var max = float.MinValue;
            var min = float.MaxValue;
            var steep = false;
            // Steepness over a baseline of one grid spacing (design §2), compared as a gradient so no atan per sample.
            var h = field.Spacing * 0.5f;
            var maxGradient = math.tan(math.radians(MaxSteepnessDegrees));
            var maxGradientSq = maxGradient * maxGradient;
            math.sincos(math.radians(yawDegrees), out var sin, out var cos);
            for (var iz = 0; iz < nz; iz++)
            {
                var lz = -half.y + iz * stepZ;
                for (var ix = 0; ix < nx; ix++)
                {
                    var lx = -half.x + ix * stepX;
                    var px = centre.x + lx * cos + lz * sin;
                    var pz = centre.y - lx * sin + lz * cos;
                    var a = Bilinear(field, px, pz);
                    if (a > max)
                    {
                        max = a;
                    }

                    if (a < min)
                    {
                        min = a;
                    }

                    if (!steep)
                    {
                        var dx = (Bilinear(field, px + h, pz) - Bilinear(field, px - h, pz)) / Span(px, h, maxX);
                        var dz = (Bilinear(field, px, pz + h) - Bilinear(field, px, pz - h)) / Span(pz, h, maxZ);
                        steep = dx * dx + dz * dz > maxGradientSq;
                    }
                }
            }

            var issue = steep ? PlacementIssue.TooSteep : max - min > MaxReliefM ? PlacementIssue.TooUneven : PlacementIssue.None;
            return new ApartmentPlacementResult(issue, max, min, Poles(field, footprintM, centre, yawDegrees, max));
        }

        /// <summary>
        /// Checks a placement in a game (game-play-build-appartments design §2): the slope check above, then — only
        /// when the ground passed — overlap with <paramref name="built"/> ("space taken"), and the trees of
        /// <paramref name="trees"/> (not in <paramref name="removedTrees"/>) whose trunks stand inside the footprint.
        /// Changes nothing.
        /// </summary>
        public static ApartmentPlacementResult Evaluate(HeightField field, in ApartmentDesign design, float2 centre, float yawDegrees,
            IReadOnlyList<BuildingFootprint> built, TreeGridIndex trees, ICollection<int> removedTrees = null) =>
            EvaluateFootprint(field, design.FootprintM, centre, yawDegrees, built, trees, removedTrees);

        /// <summary>The in-game check above for any rectangular footprint on poles (apartments and lodging).</summary>
        public static ApartmentPlacementResult EvaluateFootprint(HeightField field, float2 footprintM, float2 centre, float yawDegrees,
            IReadOnlyList<BuildingFootprint> built, TreeGridIndex trees, ICollection<int> removedTrees = null)
        {
            var result = EvaluateFootprint(field, footprintM, centre, yawDegrees);
            if (result.Issue == PlacementIssue.OutsideMap)
            {
                return result;
            }

            var footprint = new BuildingFootprint(centre, yawDegrees, footprintM);
            var issue = result.Issue == PlacementIssue.None && footprint.OverlapsAny(built) ? PlacementIssue.SpaceTaken : result.Issue;
            return new ApartmentPlacementResult(issue, result.FloorAltitude, result.MinGroundAltitude, result.Poles,
                TreesInside(footprint, trees, removedTrees));
        }

        /// <summary>The trees (ascending indices) whose trunk points lie inside <paramref name="footprint"/>.</summary>
        public static int[] TreesInside(in BuildingFootprint footprint, TreeGridIndex trees, ICollection<int> removedTrees = null) =>
            footprint.TreesInside(trees, removedTrees);

        /// <summary>Same result as <see cref="HeightField.AltitudeAt"/>, without the math library calls (hot loop).</summary>
        private static float Bilinear(HeightField field, float x, float z)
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
            var ab = a + (b - a) * fx;
            var cd = c + (d - c) * fx;
            return ab + (cd - ab) * fz;
        }

        /// <summary>Distance a centred difference spans once both ends are clamped to the map (as HeightField does).</summary>
        private static float Span(float p, float h, float extent)
        {
            var span = (p + h < extent ? p + h : extent) - (p - h > 0f ? p - h : 0f);
            return span > 1e-3f ? span : 1e-3f;
        }

        /// <summary>Pole positions in the apartment frame: corners, plus each edge split into segments of at most 4 m.</summary>
        public static float2[] PoleLayout(float2 footprintM)
        {
            var h = footprintM * 0.5f - PoleInsetM;
            var segX = (int)math.ceil(2f * h.x / MaxPoleSpacingM);
            var segZ = (int)math.ceil(2f * h.y / MaxPoleSpacingM);
            var result = new float2[2 * (segX + segZ)];
            var k = 0;
            // Walk the perimeter: front-left, front-right, back-right, back-left, without repeating a corner.
            for (var i = 0; i < segX; i++)
            {
                result[k++] = new float2(-h.x + 2f * h.x * i / segX, -h.y);
            }

            for (var i = 0; i < segZ; i++)
            {
                result[k++] = new float2(h.x, -h.y + 2f * h.y * i / segZ);
            }

            for (var i = 0; i < segX; i++)
            {
                result[k++] = new float2(h.x - 2f * h.x * i / segX, h.y);
            }

            for (var i = 0; i < segZ; i++)
            {
                result[k++] = new float2(-h.x, h.y - 2f * h.y * i / segZ);
            }

            return result;
        }

        private static PoleSpec[] Poles(HeightField field, float2 footprintM, float2 centre, float yaw, float floor)
        {
            var layout = PoleLayout(footprintM);
            var poles = new PoleSpec[layout.Length];
            for (var i = 0; i < layout.Length; i++)
            {
                var world = ToWorld(centre, yaw, layout[i]);
                var ground = field.AltitudeAt(world.x, world.y);
                var exposed = floor - ground;
                poles[i] = new PoleSpec(layout[i], world, ground, exposed + PoleEmbedM, exposed < HiddenBelowM);
            }

            return poles;
        }
    }
}
