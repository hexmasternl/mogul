using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>
    /// The landform passes of the base-map generator (design §3). Each pass works on the whole grid
    /// in a fixed loop order, so results depend only on the settings.
    /// </summary>
    internal static class LandformPasses
    {
        /// <summary>The base map's profile until the settings carry one (game-play-map-selection 1.3).</summary>
        private static readonly MapProfile Profile = MapProfile.Base;

        private static float Rise => Profile.Rise;

        /// <summary>Pass 1 and 2: massif, side ridges, apron ramp, rolling ground and detail noise.</summary>
        public static void Shape(GeneratedMap map)
        {
            var s = map.Settings;
            var field = map.Heights;
            var rng = TerrainNoise.Rng(s.Seed, 1);
            var rollingOffset = rng.NextFloat2(-5000f, 5000f);
            var detailOffset = rng.NextFloat2(-5000f, 5000f);
            var warpOffsetA = rng.NextFloat2(-5000f, 5000f);
            var warpOffsetB = rng.NextFloat2(-5000f, 5000f);
            var ridgeOffset = rng.NextFloat2(-5000f, 5000f);
            var apronSlope = math.tan(math.radians(s.ApronGradeDegrees));

            for (var zi = 0; zi < field.SizeZ; zi++)
            {
                for (var xi = 0; xi < field.SizeX; xi++)
                {
                    var p = new float2(xi, zi) * field.Spacing;

                    // Massif: smooth union of cone-shaped elements.
                    var massif = 0f;
                    foreach (var e in s.Massif)
                    {
                        massif = TerrainNoise.SmoothMax(massif, Element(e, p), s.MassifBlend);
                    }

                    // Side ridges along the east, west and north edges so the map does not end in a cut.
                    var ridgeNoise = 0.5f + 0.5f * noise.snoise(p / 1100f + ridgeOffset);
                    var ridgeHeight = s.SideRidgeHeight + s.SideRidgeVariation * (ridgeNoise - 0.5f) * 2f;
                    var edge = math.min(math.min(p.x, s.MapSize - p.x), s.MapSize - p.y);
                    // Shaped from the unshifted valley edge, so the foot settings leave the mountain itself alone.
                    var above = map.Regions.DistanceAboveBaseValleyEdge(p.x, p.y);
                    var ridgeGate = math.smoothstep(s.ApronDepth, s.ApronDepth + 400f, above);
                    var ridge = ridgeHeight * Square(1f - math.smoothstep(0f, s.SideRidgeWidth, edge)) * ridgeGate;

                    // Gentle general rise northwards from the valley edge (the apron ramp).
                    var ramp = ApronRamp(above, apronSlope, s.ApronRampLength);

                    var baseHeight = ramp + massif + ridge;

                    // Detail grows with height: none in the valley, a little on the apron, most up top.
                    var heightFactor = math.saturate(baseHeight / 900f);
                    var warp = new float2(
                        TerrainNoise.Fbm(p / s.WarpWavelength + warpOffsetA, 3),
                        TerrainNoise.Fbm(p / s.WarpWavelength + warpOffsetB, 3)) * s.WarpAmplitude;
                    var rolling = s.RollingAmplitude * TerrainNoise.Fbm(p / s.RollingWavelength + rollingOffset, 3)
                                  * math.smoothstep(0f, 250f, above);
                    var detail = s.DetailAmplitude * (TerrainNoise.Ridged((p + warp) / s.DetailWavelength + detailOffset, s.DetailOctaves, 2.03f, s.DetailGain) - 0.45f)
                                 * heightFactor * heightFactor;

                    field[xi, zi] = Profile.ValleyFloor + math.max(0f, baseHeight + rolling + detail);
                }
            }
        }

        private static float Square(float v) => v * v;

        private static float Element(MassifElement e, float2 p)
        {
            var angle = math.radians(e.RotationDegrees);
            var c = math.cos(angle);
            var sn = math.sin(angle);
            var d = p - e.Centre;
            var local = new float2(c * d.x + sn * d.y, -sn * d.x + c * d.y);
            var t = math.length(local / e.Radius);
            return t >= 1f ? 0f : e.RelativeHeight * Rise * math.pow(1f - t, e.Exponent);
        }

        /// <summary>Rises at the apron gradient from the valley edge, then levels off smoothly.</summary>
        private static float ApronRamp(float above, float slope, float length)
        {
            if (above <= 0f)
            {
                return 0f;
            }

            // Integral of a slope that stays constant, then fades to zero over the last half of the length.
            var flatStart = length * 0.5f;
            if (above <= flatStart)
            {
                return above * slope;
            }

            var u = math.min(above - flatStart, flatStart);
            var fade = u - u * u / (2f * flatStart);
            return (flatStart + fade) * slope;
        }

        /// <summary>Pass 3: terrace rock bands into the upper mountain, recording a cliff mask.</summary>
        public static void RockBands(GeneratedMap map)
        {
            var s = map.Settings;
            var field = map.Heights;
            var rng = TerrainNoise.Rng(s.Seed, 3);
            var maskOffset = rng.NextFloat2(-5000f, 5000f);
            var stepOffset = rng.NextFloat(0f, s.CliffStep);
            var threshold = 1f - s.CliffCoverage * 2f;

            for (var i = 0; i < field.Heights.Length; i++)
            {
                var p = new float2(i % field.SizeX, i / field.SizeX) * field.Spacing;
                var h = field.Heights[i];
                var altitudeMask = math.smoothstep(s.CliffMinAltitude, s.CliffFullAltitude, h);
                if (altitudeMask <= 0f)
                {
                    continue;
                }

                var n = TerrainNoise.Fbm(p / s.CliffWavelength + maskOffset, 3);
                var mask = math.smoothstep(threshold, threshold + 0.25f, n) * altitudeMask;
                if (mask <= 0f)
                {
                    continue;
                }

                var steps = (h - Profile.ValleyFloor + stepOffset) / s.CliffStep;
                var floor = math.floor(steps);
                var terraced = (floor + math.smoothstep(s.CliffSharpness, 1f, steps - floor)) * s.CliffStep
                               + Profile.ValleyFloor - stepOffset;
                field.Heights[i] = math.lerp(h, terraced, mask * s.CliffStrength);
                map.CliffMask[i] = mask;
            }
        }

        /// <summary>Pass 4: thermal erosion that settles slopes steeper than the talus angle, sparing rock bands.</summary>
        public static void ThermalErosion(GeneratedMap map)
        {
            var s = map.Settings;
            var field = map.Heights;
            var h = field.Heights;
            var talus = math.tan(math.radians(s.TalusDegrees)) * field.Spacing;
            var talusDiagonal = talus * math.SQRT2;
            for (var it = 0; it < s.ErosionIterations; it++)
            {
                for (var z = 1; z < field.SizeZ - 1; z++)
                {
                    for (var x = 1; x < field.SizeX - 1; x++)
                    {
                        var i = z * field.SizeX + x;
                        if (map.CliffMask[i] > 0.3f)
                        {
                            continue;
                        }

                        // Move material to the lowest neighbour that lies beyond the talus angle.
                        var bestExcess = 0f;
                        var bestIndex = -1;
                        for (var dz = -1; dz <= 1; dz++)
                        {
                            for (var dx = -1; dx <= 1; dx++)
                            {
                                if (dx == 0 && dz == 0)
                                {
                                    continue;
                                }

                                var j = i + dz * field.SizeX + dx;
                                var limit = dx != 0 && dz != 0 ? talusDiagonal : talus;
                                var excess = h[i] - h[j] - limit;
                                if (excess > bestExcess)
                                {
                                    bestExcess = excess;
                                    bestIndex = j;
                                }
                            }
                        }

                        if (bestIndex >= 0)
                        {
                            var moved = bestExcess * 0.25f;
                            h[i] -= moved;
                            h[bestIndex] += moved;
                        }
                    }
                }
            }
        }

        /// <summary>Pass 7 (run before the fix-ups): rescale the rise so the highest point is exactly the summit.</summary>
        public static void NormaliseSummit(GeneratedMap map)
        {
            var (_, max) = map.Heights.Range();
            var scale = Rise / math.max(1f, max - Profile.ValleyFloor);
            var h = map.Heights.Heights;
            for (var i = 0; i < h.Length; i++)
            {
                h[i] = Profile.ValleyFloor + (h[i] - Profile.ValleyFloor) * scale;
            }
        }

        /// <summary>Pass 5: a level valley floor and a gentle apron, feathered into the ground around them.</summary>
        public static void ValleyAndApron(GeneratedMap map)
        {
            var s = map.Settings;
            var field = map.Heights;
            var rng = TerrainNoise.Rng(s.Seed, 5);
            var microOffset = rng.NextFloat2(-5000f, 5000f);
            var apronSlope = math.tan(math.radians(s.ApronGradeDegrees));
            const float feather = 150f;

            for (var zi = 0; zi < field.SizeZ; zi++)
            {
                for (var xi = 0; xi < field.SizeX; xi++)
                {
                    var p = new float2(xi, zi) * field.Spacing;
                    var side = map.Regions.DistanceInsideSideMargins(p.x);
                    var sideWeight = math.smoothstep(-feather, 0f, side);
                    if (sideWeight <= 0f)
                    {
                        continue;
                    }

                    var above = map.Regions.DistanceAboveValleyEdge(p.x, p.y);
                    var keep = math.smoothstep(s.ApronDepth, s.ApronDepth + s.ApronBlend, above);
                    if (keep >= 1f)
                    {
                        continue;
                    }

                    var micro = s.ValleyMicroRelief * noise.snoise(p / 120f + microOffset) * (1f - math.saturate(above / 50f));
                    var target = Profile.ValleyFloor + ApronRamp(above, apronSlope, s.ApronRampLength) + micro;
                    var current = field[xi, zi];
                    var fixedHeight = math.lerp(target, current, keep);
                    field[xi, zi] = math.lerp(current, fixedHeight, sideWeight);
                }
            }
        }

        /// <summary>
        /// Pass 5b (game-terrain-gentler-mountain-foot): reshape the foot of the mountain across the start area.
        /// Below the top line <c>FootTopZ</c>, each column of the band becomes the smooth maximum of the apron ramp
        /// (from the shifted valley edge) and a straight climb at <c>FootTargetGradeDegrees</c> down from the
        /// unchanged ground at the top line, joined to that ground over <c>FootTopBlend</c> and eased in and out
        /// over the band's side blend. Runs straight after the valley and apron levelling, so it owns the whole
        /// profile of the band; ground from the top line north and outside the band keeps its height.
        /// </summary>
        public static void MountainFoot(GeneratedMap map)
        {
            var s = map.Settings;
            var field = map.Heights;
            if (s.FootTopZ <= 0f)
            {
                return;
            }

            var rng = TerrainNoise.Rng(s.Seed, 6);
            var detailOffset = rng.NextFloat2(-5000f, 5000f);
            var grade = math.tan(math.radians(s.FootTargetGradeDegrees));
            var apronSlope = math.tan(math.radians(s.ApronGradeDegrees));
            var topIndex = math.clamp((int)math.round(s.FootTopZ / field.Spacing), 0, field.SizeZ - 1);
            var top = topIndex * field.Spacing;
            var topBlend = math.max(1e-3f, s.FootTopBlend);

            for (var xi = 0; xi < field.SizeX; xi++)
            {
                var x = xi * field.Spacing;
                var weight = map.Regions.FootWeight(x);
                if (weight <= 0f)
                {
                    continue;
                }

                var topHeight = field[xi, topIndex];
                for (var zi = 0; zi < topIndex; zi++)
                {
                    var z = zi * field.Spacing;
                    var above = map.Regions.DistanceAboveValleyEdge(x, z);
                    var apron = Profile.ValleyFloor + ApronRamp(above, apronSlope, s.ApronRampLength);
                    var climb = topHeight - grade * (top - z);
                    var curve = TerrainNoise.SmoothMax(apron, climb, s.FootJoinBlend);
                    var current = field[xi, zi];

                    // Keep the valley's micro relief from the levelling pass (it fades out 50 m above the edge).
                    if (above < 50f)
                    {
                        curve += current - apron;
                    }

                    var join = math.smoothstep(top - topBlend, top, z);
                    var detail = s.FootDetailAmplitude * noise.snoise(new float2(x, z) / s.FootDetailWavelength + detailOffset)
                                 * math.smoothstep(0f, s.ApronDepth, above) * (1f - join);
                    var reshaped = math.lerp(curve + detail, current, join);
                    field[xi, zi] = math.lerp(current, reshaped, weight);
                }
            }
        }

        /// <summary>
        /// Pass 6: plan a winding route from the apron to the treeline over gentle ground and carve
        /// it into a level-across corridor whose gradient never exceeds the limit.
        /// </summary>
        public static void EasyCorridor(GeneratedMap map)
        {
            var s = map.Settings;
            var field = map.Heights;
            var planner = new PathPlanner(field, s.PlanSpacing);
            var startX = s.CorridorStart.x;
            var start = new float2(startX, map.Regions.ValleyEdgeZ(startX) + s.ApronDepth * 0.6f);
            var maxGrade = math.tan(math.radians(s.CorridorMaxGradeDegrees));
            var softGrade = maxGrade * 0.85f;

            var route = planner.Find(
                start,
                (cell, altitude) => altitude >= s.CorridorTopAltitude && map.Regions.Classify(cell.x * planner.Spacing, cell.y * planner.Spacing) == MapRegion.Mountain,
                (from, to, length, a, b) =>
                {
                    var grade = math.abs(b - a) / length;
                    var over = math.max(0f, grade - softGrade) / softGrade;
                    return length * (1f + 60f * over * over + 4f * over);
                },
                turnPenalty: s.CorridorTurnPenalty);

            if (route.Count < 2)
            {
                map.Warnings.Add("Easy corridor: no route found from the apron to the treeline.");
                return;
            }

            var line = TrackCarver.Resample(TrackCarver.Smooth(TrackCarver.Resample(route, 32f), 5), 4f);
            var landings = TrackCarver.TurnLandings(line, s.CorridorHalfWidth * 1.5f, 0.2f);
            var profile = TrackCarver.Profile(field, line, maxGrade, 30f, s.CorridorTopAltitude, landings);
            TrackCarver.Carve(field, line, profile, s.CorridorHalfWidth, s.CorridorBlend, footprint: map.CorridorFootprint);
            map.Corridor.AddRange(line);

            var steepest = 0f;
            foreach (var p in line)
            {
                steepest = math.max(steepest, field.SteepnessAt(p.x, p.y));
            }

            map.Notes.Add($"Easy corridor: {TrackCarver.Length(line):0} m long, {profile[0]:0}–{profile[profile.Length - 1]:0} m, " +
                          $"max grade {math.degrees(math.atan(TrackCarver.MaxGrade(field, line, 30f))):0.0}°, steepest ground on the line {steepest:0.0}°");
        }
    }
}
