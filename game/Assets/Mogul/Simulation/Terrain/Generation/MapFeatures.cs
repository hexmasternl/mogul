using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    public enum TrackKind : byte
    {
        Road = 0,
        Path = 1,
    }

    /// <summary>A road or walking path: its centre line (world X/Z, metres) and width.</summary>
    [Serializable]
    public sealed class TerrainTrack
    {
        public TrackKind Kind;
        public float Width;
        public List<float2> Points = new List<float2>();

        public TerrainTrack(TrackKind kind, float width, IEnumerable<float2> points)
        {
            Kind = kind;
            Width = width;
            Points.AddRange(points);
        }

        public float2 Start => Points[0];
        public float2 End => Points[Points.Count - 1];
    }

    public enum ShackKind : byte
    {
        MountainHut = 0,
        HayBarn = 1,
    }

    [Serializable]
    public struct ShackPlacement
    {
        public ShackKind Kind;
        public float2 Position;
        public float Altitude;

        /// <summary>Yaw in degrees; the front faces downhill.</summary>
        public float RotationDegrees;
    }

    /// <summary>
    /// Fast nearest-distance queries against a set of polylines, bucketed on a uniform grid.
    /// </summary>
    public sealed class PolylineIndex
    {
        private readonly float _cell;
        private readonly Dictionary<int2, List<(float2 a, float2 b, int owner)>> _buckets = new Dictionary<int2, List<(float2, float2, int)>>();

        public PolylineIndex(float cell = 32f) => _cell = cell;

        public void Add(IReadOnlyList<float2> points, int owner = 0)
        {
            for (var i = 0; i < points.Count - 1; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                var min = (int2)math.floor(math.min(a, b) / _cell);
                var max = (int2)math.floor(math.max(a, b) / _cell);
                for (var y = min.y; y <= max.y; y++)
                {
                    for (var x = min.x; x <= max.x; x++)
                    {
                        var key = new int2(x, y);
                        if (!_buckets.TryGetValue(key, out var list))
                        {
                            list = new List<(float2, float2, int)>();
                            _buckets[key] = list;
                        }

                        list.Add((a, b, owner));
                    }
                }
            }
        }

        /// <summary>Distance to the nearest segment within <paramref name="maxDistance"/>, else +∞.</summary>
        public float Distance(float2 p, float maxDistance) => Nearest(p, maxDistance).distance;

        public (float distance, int owner) Nearest(float2 p, float maxDistance)
        {
            var (distance, owner, _) = NearestPoint(p, maxDistance);
            return (distance, owner);
        }

        /// <summary>Nearest segment within <paramref name="maxDistance"/>: its distance, owner and the closest point on it.</summary>
        public (float distance, int owner, float2 point) NearestPoint(float2 p, float maxDistance)
        {
            var best = float.PositiveInfinity;
            var owner = -1;
            var point = p;
            var min = (int2)math.floor((p - maxDistance) / _cell);
            var max = (int2)math.floor((p + maxDistance) / _cell);
            for (var y = min.y; y <= max.y; y++)
            {
                for (var x = min.x; x <= max.x; x++)
                {
                    if (!_buckets.TryGetValue(new int2(x, y), out var list))
                    {
                        continue;
                    }

                    foreach (var (a, b, o) in list)
                    {
                        var ab = b - a;
                        var t = math.saturate(math.dot(p - a, ab) / math.max(math.lengthsq(ab), 1e-6f));
                        var q = a + ab * t;
                        var d = math.distance(p, q);
                        if (d < best)
                        {
                            best = d;
                            owner = o;
                            point = q;
                        }
                    }
                }
            }

            return best <= maxDistance ? (best, owner, point) : (float.PositiveInfinity, -1, p);
        }
    }

    public enum TreeSpecies : byte
    {
        Spruce = 0,
        Pine = 1,
        Larch = 2,
    }

    /// <summary>One tree: kind, position on the ground (world X/Z), size and yaw.</summary>
    [Serializable]
    public struct TreePlacement
    {
        public TreeSpecies Species;
        public float2 Position;
        public float Scale;
        public float RotationDegrees;
    }

    public enum RockKind : byte
    {
        Boulder = 0,
        Outcrop = 1,
    }

    [Serializable]
    public struct RockPlacement
    {
        public RockKind Kind;
        public float2 Position;
        public float Scale;
        public float RotationDegrees;
    }

    /// <summary>Points bucketed on a uniform grid, for "is anything within r metres" queries.</summary>
    public sealed class PointGrid
    {
        private readonly float _cell;
        private readonly Dictionary<int2, List<float2>> _buckets = new Dictionary<int2, List<float2>>();

        public PointGrid(float cell) => _cell = cell;

        public void Add(float2 p)
        {
            var key = (int2)math.floor(p / _cell);
            if (!_buckets.TryGetValue(key, out var list))
            {
                list = new List<float2>();
                _buckets[key] = list;
            }

            list.Add(p);
        }

        public bool AnyWithin(float2 p, float radius)
        {
            var min = (int2)math.floor((p - radius) / _cell);
            var max = (int2)math.floor((p + radius) / _cell);
            var r2 = radius * radius;
            for (var y = min.y; y <= max.y; y++)
            {
                for (var x = min.x; x <= max.x; x++)
                {
                    if (!_buckets.TryGetValue(new int2(x, y), out var list))
                    {
                        continue;
                    }

                    foreach (var q in list)
                    {
                        if (math.distancesq(p, q) <= r2)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Everything on the base map besides the ground: roads and paths, shacks, viewpoints, trees and rocks.
    /// Produced by the generator and stored with the committed map; the audit reads it.
    /// </summary>
    public sealed class MapCover
    {
        /// <summary>The service road (first), its branch, and the walking paths.</summary>
        public List<TerrainTrack> Tracks { get; } = new List<TerrainTrack>();

        public List<ShackPlacement> Shacks { get; } = new List<ShackPlacement>();

        /// <summary>Places a walking path ends at that is not a shack: lookouts on the upper mountain.</summary>
        public List<float2> Viewpoints { get; } = new List<float2>();

        public List<TreePlacement> Trees { get; } = new List<TreePlacement>();

        public List<RockPlacement> Rocks { get; } = new List<RockPlacement>();

        /// <summary>Shrubs and fallen logs bound to a host tree or rock (game-art-detail-nature D5); not obstacles.</summary>
        public List<SmallCoverPlacement> SmallCover { get; } = new List<SmallCoverPlacement>();

        /// <summary>The main service road, or null when there is none.</summary>
        public TerrainTrack Road => Tracks.Find(t => t.Kind == TrackKind.Road);

        /// <summary>Positions of every placed object: trees, rocks and shacks.</summary>
        public List<float2> ObjectPositions()
        {
            var positions = new List<float2>(Trees.Count + Rocks.Count + Shacks.Count);
            Trees.ForEach(t => positions.Add(t.Position));
            Rocks.ForEach(r => positions.Add(r.Position));
            Shacks.ForEach(s => positions.Add(s.Position));
            return positions;
        }
    }
}
