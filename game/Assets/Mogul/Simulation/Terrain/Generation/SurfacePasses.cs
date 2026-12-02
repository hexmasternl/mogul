using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>Passes 11 and 12: the steepness grid and the four-layer splat.</summary>
    public static class SurfacePasses
    {
        /// <summary>Pass 11: fall-line steepness over 30 m for every height sample.</summary>
        public static void SteepnessGrid(GeneratedMap map)
        {
            var field = map.Heights;
            var steepness = new float[field.Heights.Length];
            for (var z = 0; z < field.SizeZ; z++)
            {
                for (var x = 0; x < field.SizeX; x++)
                {
                    steepness[z * field.SizeX + x] = field.SteepnessAt(x * field.Spacing, z * field.Spacing);
                }
            }

            map.SetSteepness(steepness);
        }

        /// <summary>
        /// Pass 12: Snow, Rock (mixed in from 35°, full from 40°), Meadow (valley, fading out over the
        /// apron) and Packed (road surface and paths). Snow fills what the others leave.
        /// </summary>
        public static void Splat(GeneratedMap map)
        {
            var s = map.Settings;
            var field = map.Heights;
            var n = field.Heights.Length;
            var packed = PackedMask(map);
            var splat = new byte[n * 4];
            for (var z = 0; z < field.SizeZ; z++)
            {
                for (var x = 0; x < field.SizeX; x++)
                {
                    var i = z * field.SizeX + x;
                    var wx = x * field.Spacing;
                    var wz = z * field.Spacing;
                    var p = packed[i];
                    var rock = math.smoothstep(s.RockMixStart, s.RockFull, map.Steepness[i]) * (1f - p);
                    var meadowBase = 1f - math.smoothstep(0f, s.ApronDepth, map.Regions.DistanceAboveValleyEdge(wx, wz));
                    var meadow = meadowBase * (1f - p) * (1f - rock);

                    var bRock = (byte)math.round(rock * 255f);
                    var bMeadow = (byte)math.round(meadow * 255f);
                    var bPacked = (byte)math.round(p * 255f);
                    var rest = 255 - bRock - bMeadow - bPacked;
                    if (rest < 0)
                    {
                        // Rounding overshoot: take it from the meadow.
                        bMeadow = (byte)math.max(0, bMeadow + rest);
                        rest = 0;
                    }

                    splat[i * 4 + GeneratedMap.SplatSnow] = (byte)rest;
                    splat[i * 4 + GeneratedMap.SplatRock] = bRock;
                    splat[i * 4 + GeneratedMap.SplatMeadow] = bMeadow;
                    splat[i * 4 + GeneratedMap.SplatPacked] = bPacked;
                }
            }

            map.SetSplat(splat);
        }

        /// <summary>
        /// 0–1 per sample: the road's level surface and the paths. Paths are drawn at least one sample
        /// wide, so they stay visible at coarse resolutions.
        /// </summary>
        public static float[] PackedMask(GeneratedMap map)
        {
            var field = map.Heights;
            var packed = new float[field.Heights.Length];
            for (var i = 0; i < packed.Length; i++)
            {
                packed[i] = math.smoothstep(0.7f, 0.95f, map.RoadFootprint[i]);
            }

            foreach (var track in map.Tracks)
            {
                if (track.Kind != TrackKind.Path)
                {
                    continue;
                }

                var half = math.max(track.Width * 0.5f, field.Spacing * 0.5f);
                var soft = math.max(0.5f, field.Spacing * 0.25f);
                var reach = half + soft;
                for (var k = 0; k < track.Points.Count - 1; k++)
                {
                    var a = track.Points[k];
                    var b = track.Points[k + 1];
                    var min = (int2)math.floor((math.min(a, b) - reach) / field.Spacing);
                    var max = (int2)math.ceil((math.max(a, b) + reach) / field.Spacing);
                    min = math.max(min, 0);
                    max = math.min(max, new int2(field.SizeX - 1, field.SizeZ - 1));
                    var ab = b - a;
                    var lenSq = math.max(math.lengthsq(ab), 1e-6f);
                    for (var z = min.y; z <= max.y; z++)
                    {
                        for (var x = min.x; x <= max.x; x++)
                        {
                            var q = new float2(x, z) * field.Spacing;
                            var t = math.saturate(math.dot(q - a, ab) / lenSq);
                            var d = math.distance(q, a + ab * t);
                            var w = 1f - math.smoothstep(half - soft, reach, d);
                            var i = z * field.SizeX + x;
                            if (w > packed[i])
                            {
                                packed[i] = w;
                            }
                        }
                    }
                }
            }

            return packed;
        }
    }
}
