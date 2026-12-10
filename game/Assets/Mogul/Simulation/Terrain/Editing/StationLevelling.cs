using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Editing
{
    /// <summary>Which sides of a station footprint get the 8 m approach apron (lift-station-levelling "Levelled area and approach apron").</summary>
    [Flags]
    public enum ApronSides : byte
    {
        None = 0,

        /// <summary>Behind the footprint, away from the line (a base station: where the queue forms).</summary>
        Behind = 1,

        /// <summary>Beyond the footprint, along the line (a top or end station: where riders ski away).</summary>
        Ahead = 2,

        /// <summary>On both sides across the line (a gondola mid-station: where riders board and leave).</summary>
        Across = 4,
    }

    /// <summary>An oriented rectangle as a levelling area.</summary>
    internal readonly struct RectArea : ILevelArea
    {
        private readonly OrientedRect _rect;

        public RectArea(in OrientedRect rect) => _rect = rect;

        public float HalfShortSide => math.min(_rect.HalfLength, _rect.HalfWidth);

        public float Distance(float2 p) => StationLevelling.DistanceTo(_rect, p);

        public void Bounds(out float2 min, out float2 max) => (min, max) = _rect.Bounds();

        public bool EasesChange => true;

        public float2 Nearest(float2 p)
        {
            var l = math.clamp(_rect.ToLocal(p), -new float2(_rect.HalfWidth, _rect.HalfLength), new float2(_rect.HalfWidth, _rect.HalfLength));
            return _rect.Centre + _rect.AxisX * l.x + _rect.AxisZ * l.y;
        }
    }

    /// <summary>
    /// A planned station levelling (lift-station-levelling): the levelled area (footprint plus apron), the blend band,
    /// the new heights of the samples they touch, the flat height and the earth moved, plus the trees and rocks it
    /// clears. Planning never changes the field; <see cref="ApplyTo"/> writes the region.
    /// </summary>
    public sealed class StationLevellingPlan
    {
        internal StationLevellingPlan(OrientedRect footprint, OrientedRect area, float spacing, in LevelOutcome o)
        {
            Footprint = footprint;
            Area = area;
            Spacing = spacing;
            Band = o.Band;
            Region = o.Region;
            Heights = o.Heights;
            FlatHeight = o.Flat;
            Cut = o.Cut;
            Fill = o.Fill;
            DeepestChange = o.Deepest;
            OutsideMap = o.Outside;
        }

        /// <summary>The station's own footprint.</summary>
        public OrientedRect Footprint { get; }

        /// <summary>The levelled area: footprint plus apron.</summary>
        public OrientedRect Area { get; }

        /// <summary>The levelled area grown by the band: everything the levelling may reshape.</summary>
        public OrientedRect Outer => new OrientedRect(Area.Centre, Area.AxisZ, Area.HalfLength + Band, Area.HalfWidth + Band);

        public float Spacing { get; }

        /// <summary>The blend band's width (m).</summary>
        public float Band { get; }

        /// <summary>The samples the levelling writes (area plus band, clipped to the map).</summary>
        public SampleRect Region { get; }

        /// <summary>The new heights of <see cref="Region"/>, row by row (x fastest).</summary>
        public float[] Heights { get; }

        /// <summary>The altitude the area is levelled to: the mean of the untouched ground in it.</summary>
        public float FlatHeight { get; }

        public float Cut { get; }

        public float Fill { get; }

        /// <summary>Earth moved: cut plus fill (m³).</summary>
        public float Volume => Cut + Fill;

        /// <summary>The largest change of any sample, up or down (m).</summary>
        public float DeepestChange { get; }

        /// <summary>True when the area or its band reaches past the map's edge.</summary>
        public bool OutsideMap { get; }

        /// <summary>Ground reshaped (m²): the levelled area and its band (rounded corners).</summary>
        public double ReshapedArea
        {
            get
            {
                var w = Area.HalfWidth * 2.0;
                var l = Area.HalfLength * 2.0;
                return w * l + 2.0 * Band * (w + l) + Math.PI * Band * Band;
            }
        }

        /// <summary>Trees (cover indices, ascending) in the area and band that applying it removes.</summary>
        public int[] Trees { get; internal set; } = Array.Empty<int>();

        /// <summary>Rocks (cover indices, ascending) in the area and band that applying it removes.</summary>
        public int[] Rocks { get; internal set; } = Array.Empty<int>();

        /// <summary>Distance (m) from a map point to the levelled area; 0 inside.</summary>
        public float DistanceToArea(float2 p) => StationLevelling.DistanceTo(Area, p);

        /// <summary>True for a point inside the levelled area or its band.</summary>
        public bool Affects(float2 p) => DistanceToArea(p) <= Band;

        /// <summary>The planned height of the sample at grid (x, z), or NaN outside <see cref="Region"/>.</summary>
        public float HeightAt(int x, int z) =>
            Region.Contains(x, z) ? Heights[(z - Region.YMin) * Region.Width + (x - Region.XMin)] : float.NaN;

        /// <summary>Writes the planned heights into <paramref name="field"/> (only the samples in <see cref="Region"/>).</summary>
        public void ApplyTo(HeightField field)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            for (var z = 0; z < Region.Height; z++)
            {
                Array.Copy(Heights, z * Region.Width, field.Heights, (Region.YMin + z) * field.SizeX + Region.XMin, Region.Width);
            }
        }
    }

    /// <summary>
    /// Plans the levelling of a lift station (lift-station-levelling design): the footprint plus its apron set to the mean
    /// of the ground under it, eased back into the slope by the Flatten surface band rules (<see cref="TerrainFlatten"/>).
    /// </summary>
    public static class StationLevelling
    {
        /// <summary>Depth of the approach apron (m).</summary>
        public const float ApronDepth = 8f;

        /// <summary>The footprint grown by the apron on <paramref name="sides"/>.</summary>
        public static OrientedRect WithApron(in OrientedRect footprint, ApronSides sides)
        {
            var behind = (sides & ApronSides.Behind) != 0 ? ApronDepth : 0f;
            var ahead = (sides & ApronSides.Ahead) != 0 ? ApronDepth : 0f;
            var across = (sides & ApronSides.Across) != 0 ? ApronDepth : 0f;
            var centre = footprint.Centre + footprint.AxisZ * ((ahead - behind) * 0.5f);
            return new OrientedRect(centre, footprint.AxisZ, footprint.HalfLength + (ahead + behind) * 0.5f, footprint.HalfWidth + across);
        }

        /// <summary>Distance (m) from a map point to an oriented rectangle; 0 inside.</summary>
        public static float DistanceTo(in OrientedRect rect, float2 p)
        {
            var l = rect.ToLocal(p);
            return math.length(math.max(math.abs(l) - new float2(rect.HalfWidth, rect.HalfLength), 0f));
        }

        /// <summary>Plans levelling <paramref name="footprint"/> plus its apron on <paramref name="field"/>; changes nothing.</summary>
        public static StationLevellingPlan Plan(HeightField field, in OrientedRect footprint, ApronSides sides, FlattenLimits limits)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            return Plan(field.SizeX, field.SizeZ, field.Spacing, field.Sample, footprint, sides, limits);
        }

        /// <summary>Plans a levelling on any ground (<paramref name="sample"/> must clamp to the map's edge); changes nothing.</summary>
        public static StationLevellingPlan Plan(int sizeX, int sizeZ, float spacing, HeightSampler sample, in OrientedRect footprint, ApronSides sides, FlattenLimits limits)
        {
            var area = WithApron(footprint, sides);
            var o = TerrainFlatten.Level(sizeX, sizeZ, spacing, sample, new RectArea(area), limits);
            return new StationLevellingPlan(footprint, area, spacing, o);
        }

        /// <summary>Plans a levelling on the ground <paramref name="terrain"/> describes and fills in its trees and rocks.</summary>
        public static StationLevellingPlan Plan(ITowTerrain terrain, in OrientedRect footprint, ApronSides sides, FlattenLimits limits)
        {
            var spacing = terrain.Spacing;
            var sizeX = (int)math.round(terrain.Size.x / spacing) + 1;
            var sizeZ = (int)math.round(terrain.Size.y / spacing) + 1;
            float Sample(int x, int z) => terrain.AltitudeAt(math.clamp(x, 0, sizeX - 1) * spacing, math.clamp(z, 0, sizeZ - 1) * spacing);
            var plan = Plan(sizeX, sizeZ, spacing, Sample, footprint, sides, limits);
            FillCover(plan, terrain);
            return plan;
        }

        /// <summary>Sets the standing trees and rocks in the plan's area and band (the preview marks exactly these).</summary>
        public static void FillCover(StationLevellingPlan plan, ITowTerrain terrain)
        {
            var (min, max) = plan.Outer.Bounds();
            var found = new List<TowObstacle>();
            terrain.QueryObstacles(min, max, found);
            var trees = new SortedSet<int>();
            var rocks = new SortedSet<int>();
            foreach (var o in found)
            {
                if (o.Kind == TowObstacleKind.Tree && plan.Affects(o.Position))
                {
                    trees.Add(o.Index);
                }
                else if (o.Kind == TowObstacleKind.Rock && plan.DistanceToArea(o.Position) <= plan.Band + o.Radius)
                {
                    rocks.Add(o.Index);
                }
            }

            plan.Trees = new int[trees.Count];
            trees.CopyTo(plan.Trees);
            plan.Rocks = new int[rocks.Count];
            rocks.CopyTo(plan.Rocks);
        }
    }
}
