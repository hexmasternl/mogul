using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Editing
{
    /// <summary>Why a station levelling is refused (lift-station-levelling "Ground too steep to level", "What a levelling may not touch"), in check order.</summary>
    public enum LevellingIssue : byte
    {
        /// <summary>Some ground would be raised or lowered by more than 8 m.</summary>
        TooSteepToLevel,

        /// <summary>The area or band reaches past the map or the revealed play area.</summary>
        OutsideArea,

        /// <summary>A built lift's footprint or corridor lies under the area or band.</summary>
        LiftInTheWay,

        /// <summary>A building, shack or parking lot lies under the area or band.</summary>
        BuildingInTheWay,

        /// <summary>The road crosses the area or band.</summary>
        RoadInTheWay,

        /// <summary>A built slope lies under the area or band.</summary>
        SlopeInTheWay,
    }

    /// <summary>The world a levelling must keep clear of; the session supplies it, tests their own.</summary>
    public sealed class LevellingSite
    {
        public static readonly LevellingSite None = new LevellingSite();

        /// <summary>Built lifts' footprints and corridors.</summary>
        public ILiftOccupancy Lifts { get; set; }

        /// <summary>Built buildings and parking lots.</summary>
        public IReadOnlyList<BuildingFootprint> Buildings { get; set; }

        /// <summary>Whether a map point is in the revealed play area; null: everywhere.</summary>
        public Func<float2, bool> InPlayArea { get; set; }

        /// <summary>Whether a rectangle touches a built slope's outline; null: never.</summary>
        public Func<OrientedRect, bool> OnSlope { get; set; }

        /// <summary>The limits (depth, band) levellings follow.</summary>
        public FlattenLimits Limits { get; set; } = FlattenLimits.Default;
    }

    /// <summary>The validity of a planned station levelling.</summary>
    public static class StationLevellingCheck
    {
        /// <summary>Road probes are this far apart across the area plus band (m).</summary>
        private const float RoadProbeStep = 4f;

        /// <summary>The issues of <paramref name="plan"/> in check order (empty: the levelling may go ahead).</summary>
        public static List<LevellingIssue> Issues(StationLevellingPlan plan, ITowTerrain terrain, LevellingSite site)
        {
            site ??= LevellingSite.None;
            var issues = new List<LevellingIssue>();
            if (plan.DeepestChange > site.Limits.MaxDepth)
            {
                issues.Add(LevellingIssue.TooSteepToLevel);
            }

            var outer = plan.Outer;
            if (plan.OutsideMap || !InPlayArea(outer, site.InPlayArea))
            {
                issues.Add(LevellingIssue.OutsideArea);
            }

            if (site.Lifts != null)
            {
                foreach (var rect in site.Lifts.Occupied)
                {
                    if (outer.Overlaps(rect))
                    {
                        issues.Add(LevellingIssue.LiftInTheWay);
                        break;
                    }
                }
            }

            if (BuildingInTheWay(plan, outer, terrain, site.Buildings))
            {
                issues.Add(LevellingIssue.BuildingInTheWay);
            }

            if (terrain != null && RoadInTheWay(outer, terrain))
            {
                issues.Add(LevellingIssue.RoadInTheWay);
            }

            if (site.OnSlope != null && site.OnSlope(outer))
            {
                issues.Add(LevellingIssue.SlopeInTheWay);
            }

            return issues;
        }

        private static bool InPlayArea(in OrientedRect outer, Func<float2, bool> inPlayArea)
        {
            if (inPlayArea == null)
            {
                return true;
            }

            if (!inPlayArea(outer.Centre))
            {
                return false;
            }

            for (var i = 0; i < 4; i++)
            {
                if (!inPlayArea(outer.Corner(i)))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool BuildingInTheWay(StationLevellingPlan plan, in OrientedRect outer, ITowTerrain terrain, IReadOnlyList<BuildingFootprint> buildings)
        {
            if (buildings != null)
            {
                foreach (var b in buildings)
                {
                    if (outer.Overlaps(Mogul.Simulation.Lifts.Gondola.GondolaLineChecker.AsRect(b)))
                    {
                        return true;
                    }
                }
            }

            if (terrain == null)
            {
                return false;
            }

            var (min, max) = outer.Bounds();
            var found = new List<TowObstacle>();
            terrain.QueryObstacles(min, max, found);
            foreach (var o in found)
            {
                if (o.Kind == TowObstacleKind.Shack && plan.DistanceToArea(o.Position) <= plan.Band + o.Radius)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool RoadInTheWay(in OrientedRect outer, ITowTerrain terrain)
        {
            var nx = math.max(1, (int)math.ceil(outer.HalfWidth * 2f / RoadProbeStep));
            var nz = math.max(1, (int)math.ceil(outer.HalfLength * 2f / RoadProbeStep));
            var cell = new float2(outer.HalfWidth * 2f / nx, outer.HalfLength * 2f / nz);
            var radius = math.length(cell) * 0.5f;
            for (var j = 0; j < nz; j++)
            {
                for (var i = 0; i < nx; i++)
                {
                    var local = new float2(-outer.HalfWidth + cell.x * (i + 0.5f), -outer.HalfLength + cell.y * (j + 0.5f));
                    var p = outer.Centre + outer.AxisX * local.x + outer.AxisZ * local.y;
                    if (terrain.RoadWithin(p, radius))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
