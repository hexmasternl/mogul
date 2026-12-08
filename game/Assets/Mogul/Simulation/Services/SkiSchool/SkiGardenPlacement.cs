using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.SkiSchool
{
    /// <summary>Why a ski garden or ski school placement is refused, in check order; the build tool turns it into text.</summary>
    public enum SkiPlacementIssue
    {
        None,
        OutsideMap,
        TooSteep,

        /// <summary>School only: more than 2 m between the highest and lowest ground under it.</summary>
        TooUneven,

        /// <summary>The footprint overlaps a built apartment, service building, ski garden or ski school.</summary>
        SpaceTaken,

        /// <summary>School only, from the session: the resort has no ski garden yet.</summary>
        NoSkiGarden,

        /// <summary>The footprint overlaps a built slope (slope-network "Slopes block other buildings").</summary>
        OnSlope,

        /// <summary>Part of it lies outside the revealed play area (game-play-area-unlocks design §7).</summary>
        OutsidePlayArea,
    }

    public readonly struct SkiGardenPlacementResult
    {
        public SkiGardenPlacementResult(SkiPlacementIssue issue, float2[] outline, float3[] netting, float3[] conveyorGround,
            float3 conveyorBottom, float3 conveyorTop, float maxGradient, int[] trees)
        {
            Issue = issue;
            Outline = outline ?? Array.Empty<float2>();
            Netting = netting ?? Array.Empty<float3>();
            ConveyorGround = conveyorGround ?? Array.Empty<float3>();
            ConveyorBottom = conveyorBottom;
            ConveyorTop = conveyorTop;
            MaxGradient = maxGradient;
            Trees = trees ?? Array.Empty<int>();
        }

        public bool IsValid => Issue == SkiPlacementIssue.None;

        public SkiGardenPlacementResult WithIssue(SkiPlacementIssue issue) =>
            new SkiGardenPlacementResult(issue, Outline, Netting, ConveyorGround, ConveyorBottom, ConveyorTop, MaxGradient, Trees);

        public SkiPlacementIssue Issue { get; }

        /// <summary>The footprint's 4 corners on the map (X, Z): bottom-left, bottom-right, top-right, top-left. Also for invalid placements.</summary>
        public float2[] Outline { get; }

        /// <summary>
        /// The netting line on the ground (X, altitude, Z), every <see cref="SkiGardenPlacement.SampleStepM"/> around the
        /// outline from the bottom-left corner, without repeating it; empty when outside the map.
        /// </summary>
        public float3[] Netting { get; }

        /// <summary>The ground under the conveyor's centre line (X, altitude, Z), every sample step from bottom to top.</summary>
        public float3[] ConveyorGround { get; }

        /// <summary>
        /// The belt's bottom end (X, altitude, Z): the belt is straight from here to <see cref="ConveyorTop"/>, at ground
        /// level at its ends unless the ground between bulges up, when it is raised so it cuts in by no more than
        /// <see cref="SkiGardenPlacement.MaxConveyorCutM"/>. Where the ground dips below it, the view adds legs.
        /// </summary>
        public float3 ConveyorBottom { get; }

        public float3 ConveyorTop { get; }

        /// <summary>The steepest gradient (rise over run) found under the footprint; 0 when outside the map.</summary>
        public float MaxGradient { get; }

        /// <summary>Indices (ascending) of the standing trees whose trunks are inside the footprint; building removes them.</summary>
        public int[] Trees { get; }

        /// <summary>The belt's altitude at fraction <paramref name="t"/> (0 bottom, 1 top).</summary>
        public float BeltAltitude(float t) => math.lerp(ConveyorBottom.y, ConveyorTop.y, t);
    }

    /// <summary>
    /// Where a ski garden may stand (assets-ski-school design §2): the whole footprint on the map, the ground gradient
    /// under it (each 2 m sample measured over one grid spacing) no more than 30 %, and no overlap with built
    /// footprints. The garden follows the terrain; nothing is flattened. Pure and deterministic.
    /// </summary>
    public static class SkiGardenPlacement
    {
        public const float SampleStepM = 2f;

        /// <summary>The straight belt never goes deeper than this into the ground.</summary>
        public const float MaxConveyorCutM = 0.1f;

        /// <summary>Gradients are compared with this slack (float noise on altitudes over 1,000 m), so a slope of exactly 30 % is still valid.</summary>
        private const float GradientTolerance = 1e-3f;

        public static BuildingFootprint Footprint(float2 centre, float yawDegrees) =>
            new BuildingFootprint(centre, yawDegrees, SkiSchoolCatalogue.GardenItem.FootprintM);

        /// <summary>
        /// Checks a placement; changes nothing. <paramref name="built"/> are the built buildings' footprints;
        /// <paramref name="trees"/> minus <paramref name="removedTrees"/> are the standing trees.
        /// </summary>
        public static SkiGardenPlacementResult Evaluate(HeightField field, float2 centre, float yawDegrees,
            IReadOnlyList<BuildingFootprint> built, TreeGridIndex trees, ICollection<int> removedTrees = null)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            var size = SkiSchoolCatalogue.GardenItem.FootprintM;
            var half = size * 0.5f;
            var outline = new[]
            {
                ToWorld(centre, yawDegrees, new float2(-half.x, -half.y)),
                ToWorld(centre, yawDegrees, new float2(half.x, -half.y)),
                ToWorld(centre, yawDegrees, new float2(half.x, half.y)),
                ToWorld(centre, yawDegrees, new float2(-half.x, half.y)),
            };

            foreach (var p in outline)
            {
                if (p.x < 0f || p.y < 0f || p.x > field.WidthMetres || p.y > field.DepthMetres)
                {
                    return new SkiGardenPlacementResult(SkiPlacementIssue.OutsideMap, outline, null, null, default, default, 0f, null);
                }
            }

            var nx = (int)math.ceil(size.x / SampleStepM) + 1;
            var nz = (int)math.ceil(size.y / SampleStepM) + 1;
            var stepX = size.x / (nx - 1);
            var stepZ = size.y / (nz - 1);
            var maxGradient = 0f;
            for (var iz = 0; iz < nz; iz++)
            {
                for (var ix = 0; ix < nx; ix++)
                {
                    var p = ToWorld(centre, yawDegrees, new float2(-half.x + ix * stepX, -half.y + iz * stepZ));
                    maxGradient = math.max(maxGradient, GradientAt(field, p));
                }
            }

            var footprint = Footprint(centre, yawDegrees);
            var issue = maxGradient > SkiSchoolCatalogue.GardenMaxGradient + GradientTolerance ? SkiPlacementIssue.TooSteep
                : footprint.OverlapsAny(built) ? SkiPlacementIssue.SpaceTaken
                : SkiPlacementIssue.None;

            var conveyor = Conveyor(field, centre, yawDegrees, out var bottom, out var top);
            return new SkiGardenPlacementResult(issue, outline, Netting(field, outline), conveyor, bottom, top, maxGradient,
                footprint.TreesInside(trees, removedTrees));
        }

        /// <summary>Garden-frame point to the map: yaw turns clockwise seen from above (Unity Y rotation).</summary>
        public static float2 ToWorld(float2 centre, float yawDegrees, float2 local) => ApartmentPlacement.ToWorld(centre, yawDegrees, local);

        /// <summary>The ground gradient (rise over run) at a map point, by centred differences over one grid spacing.</summary>
        public static float GradientAt(HeightField field, float2 p)
        {
            var h = field.Spacing * 0.5f;
            var dx = (field.AltitudeAt(p.x + h, p.y) - field.AltitudeAt(p.x - h, p.y)) / Span(p.x, h, field.WidthMetres);
            var dz = (field.AltitudeAt(p.x, p.y + h) - field.AltitudeAt(p.x, p.y - h)) / Span(p.y, h, field.DepthMetres);
            return math.sqrt(dx * dx + dz * dz);
        }

        private static float Span(float p, float h, float extent)
        {
            var span = math.min(p + h, extent) - math.max(p - h, 0f);
            return math.max(span, 1e-3f);
        }

        private static float3[] Netting(HeightField field, float2[] outline)
        {
            var points = new List<float3>();
            for (var i = 0; i < outline.Length; i++)
            {
                var a = outline[i];
                var b = outline[(i + 1) % outline.Length];
                var n = math.max(1, (int)math.ceil(math.distance(a, b) / SampleStepM - 1e-4f));
                for (var k = 0; k < n; k++)
                {
                    var p = math.lerp(a, b, k / (float)n);
                    points.Add(new float3(p.x, field.AltitudeAt(p.x, p.y), p.y));
                }
            }

            return points.ToArray();
        }

        private static float3[] Conveyor(HeightField field, float2 centre, float yawDegrees, out float3 bottom, out float3 top)
        {
            var from = ToWorld(centre, yawDegrees, SkiSchoolCatalogue.ConveyorBottomLocal);
            var to = ToWorld(centre, yawDegrees, SkiSchoolCatalogue.ConveyorTopLocal);
            var n = (int)math.ceil(SkiSchoolCatalogue.ConveyorLengthM / SampleStepM - 1e-4f);
            var ground = new float3[n + 1];
            for (var k = 0; k <= n; k++)
            {
                var p = math.lerp(from, to, k / (float)n);
                ground[k] = new float3(p.x, field.AltitudeAt(p.x, p.y), p.y);
            }

            // A straight belt between the end samples, raised where the ground between bulges above it.
            var a = ground[0].y;
            var b = ground[n].y;
            var raise = 0f;
            for (var k = 1; k < n; k++)
            {
                raise = math.max(raise, ground[k].y - math.lerp(a, b, k / (float)n) - MaxConveyorCutM);
            }

            bottom = new float3(from.x, a + raise, from.y);
            top = new float3(to.x, b + raise, to.y);
            return ground;
        }
    }
}
