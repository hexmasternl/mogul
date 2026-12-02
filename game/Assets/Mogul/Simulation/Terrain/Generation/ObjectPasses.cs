using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>
    /// Pass 13: trees, boulders and outcrops. Each kind is placed on its own jittered grid (a cheap,
    /// deterministic stand-in for Poisson-disc sampling with a guaranteed minimum spacing) and thinned
    /// by a density that follows altitude, steepness and stand noise, then by the exclusion rules.
    /// </summary>
    public static class ObjectPasses
    {
        private const uint TreeChannel = 0x7EE5;
        private const uint RockChannel = 0xB0D1;

        public static void Trees(GeneratedMap map)
        {
            var s = map.Settings;
            var field = map.Heights;
            var rng = TerrainNoise.Rng(s.Seed, TreeChannel);
            var standOffset = rng.NextFloat2(-1000f, 1000f);
            var edgeOffset = rng.NextFloat2(-1000f, 1000f);
            var speciesOffset = rng.NextFloat2(-1000f, 1000f);
            var threshold = StandThreshold(standOffset, s);
            var clear = new Clearance(map);
            var counts = new int[3];

            var cells = (int)math.ceil(s.MapSize / s.TreeCell);
            for (var cz = 0; cz < cells; cz++)
            {
                for (var cx = 0; cx < cells; cx++)
                {
                    var jitter = rng.NextFloat2(-s.TreeJitter, s.TreeJitter);
                    var roll = rng.NextFloat();
                    var speciesRoll = rng.NextFloat();
                    var shape = rng.NextFloat2();
                    var p = (new float2(cx, cz) + 0.5f + jitter) * s.TreeCell;
                    if (math.any(p < 0f) || math.any(p > s.MapSize))
                    {
                        continue;
                    }

                    var altitude = field.AltitudeAt(p.x, p.y);
                    var top = MapAltitude.Treeline - 1f - s.TreelineRaggedness * (0.5f + 0.5f * TerrainNoise.Fbm(p / 260f + edgeOffset, 3));
                    if (altitude >= top)
                    {
                        continue;
                    }

                    var stand = TerrainNoise.Fbm(p / s.StandWavelength + standOffset, 4);
                    var inStand = math.smoothstep(threshold - 0.05f, threshold + 0.05f, stand);
                    var fade = 1f - math.smoothstep(s.TreeFadeStart, top, altitude);
                    if (roll >= s.StandDensity * inStand * fade)
                    {
                        continue;
                    }

                    if (field.SteepnessAt(p.x, p.y) > s.TreeMaxSteepness || clear.Excluded(p, s.TreeRoadClearance, s.TreePathClearance))
                    {
                        continue;
                    }

                    var species = PickSpecies(altitude, p, speciesOffset, speciesRoll);
                    counts[(int)species]++;
                    map.Trees.Add(new TreePlacement
                    {
                        Species = species,
                        Position = p,
                        Scale = math.lerp(0.75f, 1.25f, shape.x) * math.lerp(1.05f, 0.85f, math.smoothstep(1500f, MapAltitude.Treeline, altitude)),
                        RotationDegrees = shape.y * 360f,
                    });
                }
            }

            map.Notes.Add($"Trees: {map.Trees.Count} (spruce {counts[0]}, pine {counts[1]}, larch {counts[2]})");
        }

        public static void Rocks(GeneratedMap map)
        {
            var s = map.Settings;
            var field = map.Heights;
            var rng = TerrainNoise.Rng(s.Seed, RockChannel);
            var clear = new Clearance(map);
            var trees = new PointGrid(8f);
            foreach (var tree in map.Trees)
            {
                trees.Add(tree.Position);
            }

            // Boulders: more of them higher up and on steeper ground.
            var boulders = 0;
            var cells = (int)math.ceil(s.MapSize / s.BoulderCell);
            for (var cz = 0; cz < cells; cz++)
            {
                for (var cx = 0; cx < cells; cx++)
                {
                    var p = (new float2(cx, cz) + 0.5f + rng.NextFloat2(-0.4f, 0.4f)) * s.BoulderCell;
                    var roll = rng.NextFloat();
                    var shape = rng.NextFloat2();
                    if (math.any(p < 0f) || math.any(p > s.MapSize))
                    {
                        continue;
                    }

                    var altitude = field.AltitudeAt(p.x, p.y);
                    var steepness = field.SteepnessAt(p.x, p.y); // the exact runtime measure, not the coarser grid
                    var density = math.lerp(s.BoulderDensityLow, s.BoulderDensityHigh, math.smoothstep(2000f, 2400f, altitude))
                                  * (0.6f + 0.8f * math.smoothstep(15f, 38f, steepness));
                    if (roll >= density || steepness > s.BoulderMaxSteepness || clear.Excluded(p, 2f, 1.5f) || trees.AnyWithin(p, 3f))
                    {
                        continue;
                    }

                    map.Rocks.Add(new RockPlacement
                    {
                        Kind = RockKind.Boulder,
                        Position = p,
                        Scale = math.lerp(0.6f, 1.6f, shape.x * shape.x),
                        RotationDegrees = shape.y * 360f,
                    });
                    boulders++;
                }
            }

            // Outcrops: on not-too-steep ground right at the edge or foot of a rock wall.
            var outcrops = 0;
            cells = (int)math.ceil(s.MapSize / s.OutcropCell);
            for (var cz = 0; cz < cells; cz++)
            {
                for (var cx = 0; cx < cells; cx++)
                {
                    var p = (new float2(cx, cz) + 0.5f + rng.NextFloat2(-0.4f, 0.4f)) * s.OutcropCell;
                    var roll = rng.NextFloat();
                    var shape = rng.NextFloat2();
                    if (math.any(p < 15f) || math.any(p > s.MapSize - 15f) || roll >= s.OutcropChance)
                    {
                        continue;
                    }

                    if (field.SteepnessAt(p.x, p.y) > s.BoulderMaxSteepness || !NextToWall(map, p, 15f, s.OutcropCliffSteepness))
                    {
                        continue;
                    }

                    if (clear.Excluded(p, 3f, 2f) || trees.AnyWithin(p, 4f))
                    {
                        continue;
                    }

                    map.Rocks.Add(new RockPlacement
                    {
                        Kind = RockKind.Outcrop,
                        Position = p,
                        Scale = math.lerp(1f, 2.2f, shape.x),
                        RotationDegrees = shape.y * 360f,
                    });
                    outcrops++;
                }
            }

            map.Notes.Add($"Rocks: {boulders} boulders, {outcrops} outcrops");
        }

        private static bool NextToWall(GeneratedMap map, float2 p, float distance, float wallSteepness)
        {
            for (var k = 0; k < 8; k++)
            {
                var angle = k * math.PI / 4f;
                var q = p + new float2(math.cos(angle), math.sin(angle)) * distance;
                if (map.SteepnessAt(q.x, q.y) >= wallSteepness)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The stand-noise value above which a point is in a stand, so stands cover the configured share.</summary>
        private static float StandThreshold(float2 offset, BaseMapSettings s)
        {
            const int n = 96;
            var values = new float[n * n];
            for (var z = 0; z < n; z++)
            {
                for (var x = 0; x < n; x++)
                {
                    var p = (new float2(x, z) + 0.5f) * (s.MapSize / n);
                    values[z * n + x] = TerrainNoise.Fbm(p / s.StandWavelength + offset, 4);
                }
            }

            System.Array.Sort(values);
            return values[(int)math.clamp((1f - s.StandCoverage) * values.Length, 0, values.Length - 1)];
        }

        /// <summary>Spruce low down, pine in the middle, larch near the treeline; patchy so kinds cluster.</summary>
        private static TreeSpecies PickSpecies(float altitude, float2 p, float2 offset, float roll)
        {
            var spruce = (1f - 0.8f * math.smoothstep(1500f, 2000f, altitude)) * (1f + 0.6f * TerrainNoise.Fbm(p / 180f + offset, 2));
            var t = (altitude - 1800f) / 220f;
            var pine = (0.3f + 0.7f * math.exp(-t * t)) * (1f + 0.6f * TerrainNoise.Fbm(p / 180f + offset + 37.1f, 2));
            var larch = (0.15f + 0.95f * math.smoothstep(1750f, 2100f, altitude)) * (1f + 0.6f * TerrainNoise.Fbm(p / 180f + offset + 71.3f, 2));
            spruce = math.max(spruce, 0.01f);
            pine = math.max(pine, 0.01f);
            larch = math.max(larch, 0.01f);
            var r = roll * (spruce + pine + larch);
            if (r < spruce)
            {
                return TreeSpecies.Spruce;
            }

            return r < spruce + pine ? TreeSpecies.Pine : TreeSpecies.Larch;
        }

        /// <summary>Ground no object may use: valley, apron, roads, paths and the area around shacks.</summary>
        private sealed class Clearance
        {
            private readonly GeneratedMap _map;
            private readonly PolylineIndex _roads = new PolylineIndex();
            private readonly PolylineIndex _paths = new PolylineIndex();
            private readonly float _roadHalf;
            private readonly float _pathHalf;
            private readonly PointGrid _shacks = new PointGrid(32f);

            public Clearance(GeneratedMap map)
            {
                _map = map;
                foreach (var track in map.Tracks)
                {
                    if (track.Kind == TrackKind.Road)
                    {
                        _roads.Add(track.Points);
                        _roadHalf = math.max(_roadHalf, track.Width * 0.5f);
                    }
                    else
                    {
                        _paths.Add(track.Points);
                        _pathHalf = math.max(_pathHalf, track.Width * 0.5f);
                    }
                }

                foreach (var shack in map.Shacks)
                {
                    _shacks.Add(shack.Position);
                }
            }

            public bool Excluded(float2 p, float roadClearance, float pathClearance)
            {
                if (_map.Regions.Classify(p.x, p.y) != MapRegion.Mountain)
                {
                    return true;
                }

                var road = _roadHalf + roadClearance;
                var path = _pathHalf + pathClearance;
                return _roads.Distance(p, road) <= road
                       || _paths.Distance(p, path) <= path
                       || _shacks.AnyWithin(p, _map.Settings.ShackClearance);
            }
        }
    }
}
