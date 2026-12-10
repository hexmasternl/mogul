using System.Collections.Generic;
using Mogul.Simulation.Terrain.Editing;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Tow
{
    /// <summary>
    /// A lift terrain with planned station levellings on top (lift-station-levelling "Line checks use the levelled
    /// ground"): inside a planned levelling's region it returns the planned heights and their steepness, elsewhere the
    /// base terrain. Levellings are added in order (base, mid, top), each planned on the result of the ones before, so a
    /// later one re-levels any shared ground. Trees a levelling clears are no longer reported as obstacles (they are
    /// charged under Terrain work, not the line's clearing).
    /// </summary>
    public sealed class LevelledTowTerrain : ITowTerrain
    {
        private readonly List<StationLevellingPlan> _plans = new List<StationLevellingPlan>();
        private readonly HashSet<int> _clearedTrees = new HashSet<int>();
        private readonly int _sizeX;
        private readonly int _sizeZ;

        public LevelledTowTerrain(ITowTerrain baseTerrain)
        {
            Base = baseTerrain;
            _sizeX = (int)math.round(baseTerrain.Size.x / baseTerrain.Spacing) + 1;
            _sizeZ = (int)math.round(baseTerrain.Size.y / baseTerrain.Spacing) + 1;
        }

        public ITowTerrain Base { get; }

        /// <summary>The levellings added so far, in order.</summary>
        public IReadOnlyList<StationLevellingPlan> Plans => _plans;

        public float2 Size => Base.Size;

        public float Spacing => Base.Spacing;

        /// <summary>Plans a levelling on the ground as it is with the levellings so far; does not add it.</summary>
        public StationLevellingPlan Plan(in OrientedRect footprint, ApronSides sides, FlattenLimits limits)
        {
            var plan = StationLevelling.Plan(_sizeX, _sizeZ, Spacing, Sample, footprint, sides, limits);
            StationLevelling.FillCover(plan, this);
            return plan;
        }

        /// <summary>Adds a planned levelling: from now on its heights are the ground and its trees are gone.</summary>
        public void Add(StationLevellingPlan plan)
        {
            _plans.Add(plan);
            foreach (var t in plan.Trees)
            {
                _clearedTrees.Add(t);
            }
        }

        /// <summary>The sample at grid (x, z), clamped to the map: the latest levelling covering it, else the base terrain.</summary>
        public float Sample(int x, int z)
        {
            x = math.clamp(x, 0, _sizeX - 1);
            z = math.clamp(z, 0, _sizeZ - 1);
            for (var i = _plans.Count - 1; i >= 0; i--)
            {
                if (_plans[i].Region.Contains(x, z))
                {
                    return _plans[i].HeightAt(x, z);
                }
            }

            return Base.AltitudeAt(x * Spacing, z * Spacing);
        }

        public float AltitudeAt(float x, float z)
        {
            if (_plans.Count == 0)
            {
                return Base.AltitudeAt(x, z);
            }

            var gx = math.clamp(x / Spacing, 0f, _sizeX - 1);
            var gz = math.clamp(z / Spacing, 0f, _sizeZ - 1);
            var x0 = math.min((int)gx, _sizeX - 2);
            var z0 = math.min((int)gz, _sizeZ - 2);
            if (!NearPlan(x0, z0))
            {
                return Base.AltitudeAt(x, z);
            }

            var fx = gx - x0;
            var fz = gz - z0;
            var a = math.lerp(Sample(x0, z0), Sample(x0 + 1, z0), fx);
            var b = math.lerp(Sample(x0, z0 + 1), Sample(x0 + 1, z0 + 1), fx);
            return math.lerp(a, b, fz);
        }

        public float SteepnessAt(float x, float z, float baseline)
        {
            var h = baseline * 0.5f;
            var reach = (int)math.ceil(h / Spacing) + 1;
            var gx = (int)(x / Spacing);
            var gz = (int)(z / Spacing);
            var near = false;
            foreach (var p in _plans)
            {
                var r = p.Region;
                if (gx >= r.XMin - reach && gx < r.XMax + reach && gz >= r.YMin - reach && gz < r.YMax + reach)
                {
                    near = true;
                    break;
                }
            }

            if (!near)
            {
                return Base.SteepnessAt(x, z, baseline);
            }

            var dx = (AltitudeAt(x + h, z) - AltitudeAt(x - h, z)) / baseline;
            var dz = (AltitudeAt(x, z + h) - AltitudeAt(x, z - h)) / baseline;
            return math.degrees(math.atan(math.sqrt(dx * dx + dz * dz)));
        }

        public void QueryObstacles(float2 min, float2 max, List<TowObstacle> into)
        {
            if (_clearedTrees.Count == 0)
            {
                Base.QueryObstacles(min, max, into);
                return;
            }

            var found = new List<TowObstacle>();
            Base.QueryObstacles(min, max, found);
            foreach (var o in found)
            {
                if (o.Kind != TowObstacleKind.Tree || !_clearedTrees.Contains(o.Index))
                {
                    into.Add(o);
                }
            }
        }

        public bool RoadWithin(float2 p, float radius) => Base.RoadWithin(p, radius);

        private bool NearPlan(int x0, int z0)
        {
            foreach (var p in _plans)
            {
                var r = p.Region;
                if (x0 + 1 >= r.XMin && x0 < r.XMax && z0 + 1 >= r.YMin && z0 < r.YMax)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
