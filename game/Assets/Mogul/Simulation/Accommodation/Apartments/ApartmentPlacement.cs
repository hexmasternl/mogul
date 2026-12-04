using System;
using System.Collections.Generic;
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
    }

    /// <summary>A built apartment's footprint on the map: centre, yaw (clockwise from above) and wall size.</summary>
    public readonly struct ApartmentFootprint
    {
        /// <summary>Footprints that overlap by no more than this (metres) only touch.</summary>
        public const float TouchToleranceM = 0.01f;

        public ApartmentFootprint(float2 centre, float yawDegrees, float2 sizeM)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            SizeM = sizeM;
        }

        public float2 Centre { get; }

        public float YawDegrees { get; }

        public float2 SizeM { get; }

        /// <summary>Separating-axis test on the two rotated rectangles (4 axes); touching edges do not overlap.</summary>
        public bool Overlaps(in ApartmentFootprint other)
        {
            math.sincos(math.radians(YawDegrees), out var sa, out var ca);
            math.sincos(math.radians(other.YawDegrees), out var sb, out var cb);
            // Local X and Z axes in world space (see ApartmentPlacement.ToWorld).
            var ax = new float2(ca, -sa);
            var az = new float2(sa, ca);
            var bx = new float2(cb, -sb);
            var bz = new float2(sb, cb);
            var ha = SizeM * 0.5f;
            var hb = other.SizeM * 0.5f;
            var d = other.Centre - Centre;
            return Overlap(ax, d, ha, hb, ax, az, bx, bz) && Overlap(az, d, ha, hb, ax, az, bx, bz)
                && Overlap(bx, d, ha, hb, ax, az, bx, bz) && Overlap(bz, d, ha, hb, ax, az, bx, bz);
        }

        private static bool Overlap(float2 axis, float2 d, float2 ha, float2 hb, float2 ax, float2 az, float2 bx, float2 bz)
        {
            var ra = ha.x * math.abs(math.dot(ax, axis)) + ha.y * math.abs(math.dot(az, axis));
            var rb = hb.x * math.abs(math.dot(bx, axis)) + hb.y * math.abs(math.dot(bz, axis));
            return math.abs(math.dot(d, axis)) < ra + rb - TouchToleranceM;
        }

        /// <summary>True when a map point lies inside the rectangle (edges included).</summary>
        public bool Contains(float2 point)
        {
            math.sincos(math.radians(YawDegrees), out var s, out var c);
            var d = point - Centre;
            var half = SizeM * 0.5f;
            return math.abs(d.x * c - d.y * s) <= half.x && math.abs(d.x * s + d.y * c) <= half.y;
        }

        /// <summary>The axis-aligned box around the rectangle, for grid queries.</summary>
        public void Bounds(out float2 min, out float2 max)
        {
            math.sincos(math.radians(YawDegrees), out var s, out var c);
            var half = SizeM * 0.5f;
            var extent = new float2(half.x * math.abs(c) + half.y * math.abs(s), half.x * math.abs(s) + half.y * math.abs(c));
            min = Centre - extent;
            max = Centre + extent;
        }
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
        public static ApartmentPlacementResult Evaluate(HeightField field, in ApartmentDesign design, float2 centre, float yawDegrees)
        {
            var half = design.FootprintM * 0.5f;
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

            var nx = (int)math.ceil(design.FootprintM.x / SampleStepM) + 1;
            var nz = (int)math.ceil(design.FootprintM.y / SampleStepM) + 1;
            var stepX = design.FootprintM.x / (nx - 1);
            var stepZ = design.FootprintM.y / (nz - 1);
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
            return new ApartmentPlacementResult(issue, max, min, Poles(field, design, centre, yawDegrees, max));
        }

        /// <summary>
        /// Checks a placement in a game (game-play-build-appartments design §2): the slope check above, then — only
        /// when the ground passed — overlap with <paramref name="built"/> ("space taken"), and the trees of
        /// <paramref name="trees"/> (not in <paramref name="removedTrees"/>) whose trunks stand inside the footprint.
        /// Changes nothing.
        /// </summary>
        public static ApartmentPlacementResult Evaluate(HeightField field, in ApartmentDesign design, float2 centre, float yawDegrees,
            IReadOnlyList<ApartmentFootprint> built, TreeGridIndex trees, ICollection<int> removedTrees = null)
        {
            var result = Evaluate(field, design, centre, yawDegrees);
            if (result.Issue == PlacementIssue.OutsideMap)
            {
                return result;
            }

            var footprint = new ApartmentFootprint(centre, yawDegrees, design.FootprintM);
            var issue = result.Issue;
            if (issue == PlacementIssue.None && built != null)
            {
                for (var i = 0; i < built.Count; i++)
                {
                    if (footprint.Overlaps(built[i]))
                    {
                        issue = PlacementIssue.SpaceTaken;
                        break;
                    }
                }
            }

            return new ApartmentPlacementResult(issue, result.FloorAltitude, result.MinGroundAltitude, result.Poles,
                TreesInside(footprint, trees, removedTrees));
        }

        /// <summary>The trees (ascending indices) whose trunk points lie inside <paramref name="footprint"/>.</summary>
        public static int[] TreesInside(in ApartmentFootprint footprint, TreeGridIndex trees, ICollection<int> removedTrees = null)
        {
            if (trees == null || trees.Count == 0)
            {
                return Array.Empty<int>();
            }

            footprint.Bounds(out var min, out var max);
            var candidates = new List<int>();
            trees.Query(min, max, candidates);
            var inside = new List<int>();
            foreach (var i in candidates)
            {
                if ((removedTrees == null || !removedTrees.Contains(i)) && footprint.Contains(trees.Position(i)))
                {
                    inside.Add(i);
                }
            }

            inside.Sort();
            return inside.ToArray();
        }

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

        private static PoleSpec[] Poles(HeightField field, in ApartmentDesign design, float2 centre, float yaw, float floor)
        {
            var layout = PoleLayout(design.FootprintM);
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
