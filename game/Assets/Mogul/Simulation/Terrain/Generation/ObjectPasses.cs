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
                    var top = s.Profile.Treeline - 1f - s.TreelineRaggedness * (0.5f + 0.5f * TerrainNoise.Fbm(p / 260f + edgeOffset, 3));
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

                    var species = PickSpecies(altitude, p, speciesOffset, speciesRoll, s.Profile.Treeline);
                    counts[(int)species]++;
                    map.Trees.Add(new TreePlacement
                    {
                        Species = species,
                        Position = p,
                        Scale = math.lerp(0.75f, 1.25f, shape.x) * math.lerp(1.05f, 0.85f, math.smoothstep(s.Profile.Treeline - 700f, s.Profile.Treeline, altitude)),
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
                    var density = math.lerp(s.BoulderDensityLow, s.BoulderDensityHigh, math.smoothstep(s.Profile.Treeline - 200f, s.Profile.Treeline + 200f, altitude))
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

        private const uint SmallCoverChannel = 0x5C0F;

        /// <summary>Share of forest-edge trees that get small cover, and of boulders above the treeline that get shrubs.</summary>
        public const float EdgeCoverShare = 0.4f;
        public const float AlpineShrubShare = 0.5f;

        /// <summary>Logs lie only below this altitude: 200 m under the treeline (2,000 m on the base map; design D5).</summary>
        public static float LogMaxAltitude(MapProfile profile) => profile.Treeline - 200f;

        /// <summary>Small cover keeps this far from shacks (design D5), besides the general shack clearance.</summary>
        public const float SmallCoverShackClearance = 6f;

        /// <summary>
        /// Pass 14 (game-art-detail-nature design D5): shrubs and fallen logs at forest edges and in clearings, each bound
        /// to a host tree within 1.5–5 m; dwarf pine and juniper among boulders above the treeline. Own RNG channel and
        /// read-only on the trees and rocks, so they stay byte-identical. Never on the valley floor, the apron, roads,
        /// paths or within 6 m of a shack; logs only below 2,000 m.
        /// </summary>
        public static void SmallCover(GeneratedMap map)
        {
            var s = map.Settings;
            var field = map.Heights;
            var rng = TerrainNoise.Rng(s.Seed, SmallCoverChannel);
            var clear = new Clearance(map);
            var logMax = LogMaxAltitude(s.Profile);
            var trees = new PointGrid(4f);
            var buckets = new Dictionary<int2, List<float2>>();
            foreach (var tree in map.Trees)
            {
                trees.Add(tree.Position);
                var key = (int2)math.floor(tree.Position / 12f);
                if (!buckets.TryGetValue(key, out var list))
                {
                    buckets[key] = list = new List<float2>();
                }

                list.Add(tree.Position);
            }

            var shacks = new PointGrid(32f);
            foreach (var shack in map.Shacks)
            {
                shacks.Add(shack.Position);
            }

            var items = map.Cover.SmallCover;
            items.Clear();

            bool Free(float2 p, float trunkClearance)
            {
                if (math.any(p < 0f) || math.any(p > s.MapSize) || clear.Excluded(p, 2f, 1.5f) || shacks.AnyWithin(p, SmallCoverShackClearance))
                {
                    return false;
                }

                return field.SteepnessAt(p.x, p.y) <= s.TreeMaxSteepness && !trees.AnyWithin(p, trunkClearance);
            }

            foreach (var tree in map.Trees)
            {
                var roll = rng.NextFloat();
                var count = rng.NextInt(0, 4);
                var spin = rng.NextFloat(0f, 2f * math.PI);
                if (roll >= EdgeCoverShare || count == 0 || !AtForestEdge(buckets, tree.Position))
                {
                    continue;
                }

                var altitude = field.AltitudeAt(tree.Position.x, tree.Position.y);
                for (var k = 0; k < count; k++)
                {
                    var angle = spin + k * 2.1f + rng.NextFloat(-0.5f, 0.5f);
                    var p = tree.Position + new float2(math.cos(angle), math.sin(angle)) * rng.NextFloat(1.5f, 5f);
                    var kindRoll = rng.NextFloat();
                    var shape = rng.NextFloat2();
                    var log = altitude < logMax && kindRoll < 0.22f;
                    var kind = log ? (kindRoll < 0.11f ? SmallCoverKind.LogA : SmallCoverKind.LogB)
                        : kindRoll < 0.5f ? SmallCoverKind.ShrubJuniper : kindRoll < 0.75f ? SmallCoverKind.ShrubRose : SmallCoverKind.ShrubPine;
                    if (!Free(p, log ? 2.6f : 1.2f))
                    {
                        continue;
                    }

                    items.Add(new SmallCoverPlacement
                    {
                        Kind = kind,
                        Position = p,
                        Scale = math.lerp(0.75f, 1.2f, shape.x),
                        RotationDegrees = shape.y * 360f,
                        Host = tree.Position,
                    });
                }
            }

            foreach (var rock in map.Rocks)
            {
                var roll = rng.NextFloat();
                var count = rng.NextInt(1, 3);
                var spin = rng.NextFloat(0f, 2f * math.PI);
                if (rock.Kind != RockKind.Boulder || roll >= AlpineShrubShare
                    || field.AltitudeAt(rock.Position.x, rock.Position.y) < s.Profile.Treeline - 100f)
                {
                    continue;
                }

                for (var k = 0; k < count; k++)
                {
                    var angle = spin + k * 2.6f;
                    var p = rock.Position + new float2(math.cos(angle), math.sin(angle)) * rng.NextFloat(1.8f, 4f) * math.max(1f, rock.Scale);
                    var shape = rng.NextFloat2();
                    if (!Free(p, 1.2f))
                    {
                        continue;
                    }

                    items.Add(new SmallCoverPlacement
                    {
                        Kind = shape.x < 0.5f ? SmallCoverKind.ShrubPine : SmallCoverKind.ShrubJuniper,
                        Position = p,
                        Scale = math.lerp(0.6f, 1.0f, shape.x),
                        RotationDegrees = shape.y * 360f,
                        Host = rock.Position,
                        HostIsRock = true,
                    });
                }
            }

            map.Notes.Add($"Small cover: {items.Count}");
        }

        /// <summary>A tree at a forest edge: fewer than 2 neighbours within 12 m on one side (of four).</summary>
        private static bool AtForestEdge(Dictionary<int2, List<float2>> buckets, float2 p)
        {
            var counts = new int4(0);
            var key = (int2)math.floor(p / 12f);
            for (var y = -1; y <= 1; y++)
            {
                for (var x = -1; x <= 1; x++)
                {
                    if (!buckets.TryGetValue(key + new int2(x, y), out var list))
                    {
                        continue;
                    }

                    foreach (var q in list)
                    {
                        var d = q - p;
                        var d2 = math.lengthsq(d);
                        if (d2 < 1e-4f || d2 > 144f)
                        {
                            continue;
                        }

                        counts += new int4(d.x > 0f ? 1 : 0, d.x < 0f ? 1 : 0, d.y > 0f ? 1 : 0, d.y < 0f ? 1 : 0);
                    }
                }
            }

            return math.cmin(counts) < 2;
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
        private static TreeSpecies PickSpecies(float altitude, float2 p, float2 offset, float roll, float treeline)
        {
            var spruce = (1f - 0.8f * math.smoothstep(treeline - 700f, treeline - 200f, altitude)) * (1f + 0.6f * TerrainNoise.Fbm(p / 180f + offset, 2));
            var t = (altitude - (treeline - 400f)) / 220f;
            var pine = (0.3f + 0.7f * math.exp(-t * t)) * (1f + 0.6f * TerrainNoise.Fbm(p / 180f + offset + 37.1f, 2));
            var larch = (0.15f + 0.95f * math.smoothstep(treeline - 450f, treeline - 100f, altitude)) * (1f + 0.6f * TerrainNoise.Fbm(p / 180f + offset + 71.3f, 2));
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
