using System.Collections.Generic;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Tow
{
    public enum TowObstacleKind : byte
    {
        Shack,
        Rock,
        Tree,
    }

    /// <summary>Something standing on the map: a disc for shacks and rocks, a point for trees.</summary>
    public struct TowObstacle
    {
        public TowObstacleKind Kind;

        /// <summary>Index in the map cover's list of that kind (trees: <c>MapCover.Trees</c>).</summary>
        public int Index;

        public float2 Position;
        public float Radius;
    }

    /// <summary>The terrain a lift line is laid on (design §3): heights, steepness, obstacles and the road.</summary>
    public interface ITowTerrain
    {
        /// <summary>Map extent in metres (X, Z), from the origin.</summary>
        float2 Size { get; }

        /// <summary>Height field sample spacing (m).</summary>
        float Spacing { get; }

        float AltitudeAt(float x, float z);

        /// <summary>Steepness in degrees, measured over <paramref name="baseline"/> metres.</summary>
        float SteepnessAt(float x, float z, float baseline);

        /// <summary>Adds the shacks, rocks and standing trees whose position lies in [min, max] (radius included).</summary>
        void QueryObstacles(float2 min, float2 max, List<TowObstacle> into);

        /// <summary>Whether the road's surface (its centre line ± half its width) comes within <paramref name="radius"/> of a point.</summary>
        bool RoadWithin(float2 p, float radius);
    }

    /// <summary>The ground already taken by built lifts (corridors and station footprints).</summary>
    public interface ILiftOccupancy
    {
        IReadOnlyList<OrientedRect> Occupied { get; }
    }

    /// <summary>No lifts built.</summary>
    public sealed class NoLifts : ILiftOccupancy
    {
        public static readonly NoLifts Instance = new NoLifts();

        public IReadOnlyList<OrientedRect> Occupied { get; } = new OrientedRect[0];
    }

    /// <summary>
    /// <see cref="ITowTerrain"/> over the base map: the <see cref="HeightField"/>, the cover (shacks as 6 m discs,
    /// rocks as discs of 1.5 × scale, trees as points, the road) and the trees already removed.
    /// </summary>
    public sealed class MapTowTerrain : ITowTerrain
    {
        public const float ShackRadius = 6f;
        public const float RockRadiusPerScale = 1.5f;
        private const float Cell = 32f;

        private readonly HeightField _field;
        private readonly ISet<int> _removedTrees;
        private readonly ISet<int> _removedRocks;
        private readonly Dictionary<int2, List<TowObstacle>> _cells = new Dictionary<int2, List<TowObstacle>>();
        private readonly PolylineIndex _road = new PolylineIndex();
        private readonly float _roadHalfWidth;
        private readonly bool _hasRoad;
        private float _maxRadius;

        public MapTowTerrain(HeightField field, MapCover cover, ISet<int> removedTrees = null, ISet<int> removedRocks = null)
        {
            _field = field;
            _removedTrees = removedTrees ?? new HashSet<int>();
            _removedRocks = removedRocks ?? new HashSet<int>();
            if (cover == null)
            {
                return;
            }

            for (var i = 0; i < cover.Shacks.Count; i++)
            {
                Add(new TowObstacle { Kind = TowObstacleKind.Shack, Index = i, Position = cover.Shacks[i].Position, Radius = ShackRadius });
            }

            for (var i = 0; i < cover.Rocks.Count; i++)
            {
                Add(new TowObstacle { Kind = TowObstacleKind.Rock, Index = i, Position = cover.Rocks[i].Position, Radius = RockRadiusPerScale * cover.Rocks[i].Scale });
            }

            for (var i = 0; i < cover.Trees.Count; i++)
            {
                Add(new TowObstacle { Kind = TowObstacleKind.Tree, Index = i, Position = cover.Trees[i].Position });
            }

            var road = cover.Road;
            if (road != null && road.Points.Count > 1)
            {
                _road.Add(road.Points);
                _roadHalfWidth = road.Width * 0.5f;
                _hasRoad = true;
            }
        }

        public HeightField Field => _field;

        public float2 Size => new float2(_field.WidthMetres, _field.DepthMetres);

        public float Spacing => _field.Spacing;

        public float AltitudeAt(float x, float z) => _field.AltitudeAt(x, z);

        public float SteepnessAt(float x, float z, float baseline) => _field.SteepnessAt(x, z, baseline);

        public void QueryObstacles(float2 min, float2 max, List<TowObstacle> into)
        {
            var lo = (int2)math.floor((min - _maxRadius) / Cell);
            var hi = (int2)math.floor((max + _maxRadius) / Cell);
            for (var y = lo.y; y <= hi.y; y++)
            {
                for (var x = lo.x; x <= hi.x; x++)
                {
                    if (!_cells.TryGetValue(new int2(x, y), out var list))
                    {
                        continue;
                    }

                    foreach (var o in list)
                    {
                        if ((o.Kind == TowObstacleKind.Tree && _removedTrees.Contains(o.Index)) || (o.Kind == TowObstacleKind.Rock && _removedRocks.Contains(o.Index)))
                        {
                            continue;
                        }

                        if (o.Position.x + o.Radius >= min.x && o.Position.x - o.Radius <= max.x
                            && o.Position.y + o.Radius >= min.y && o.Position.y - o.Radius <= max.y)
                        {
                            into.Add(o);
                        }
                    }
                }
            }
        }

        public bool RoadWithin(float2 p, float radius) => _hasRoad && _road.Distance(p, radius + _roadHalfWidth) <= radius + _roadHalfWidth;

        private void Add(TowObstacle o)
        {
            var key = (int2)math.floor(o.Position / Cell);
            if (!_cells.TryGetValue(key, out var list))
            {
                list = new List<TowObstacle>();
                _cells[key] = list;
            }

            list.Add(o);
            _maxRadius = math.max(_maxRadius, o.Radius);
        }
    }
}
