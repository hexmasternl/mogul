using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Services;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Editing
{
    /// <summary>Why a flatten is refused (game-play-terrain-editor spec "Spots that cannot be flattened"), in check order.</summary>
    public enum FlattenIssue
    {
        /// <summary>The square or its band reaches past the map or the revealed play area.</summary>
        OutsideArea,

        /// <summary>A lift's station, tower or line corridor lies under the square or its band.</summary>
        LiftInTheWay,

        /// <summary>A shack, a built apartment or a built service building lies under the square or its band.</summary>
        BuildingInTheWay,

        /// <summary>The flatten would raise or lower some ground by more than the depth limit.</summary>
        TooDeep,
    }

    /// <summary>What can stand in a flatten's way; the session implements it, tests substitute their own.</summary>
    public interface IFlattenObstacles
    {
        bool LiftInTheWay(FlattenPlan plan);

        bool BuildingInTheWay(FlattenPlan plan);
    }

    /// <summary>The validity of a planned flatten (design §2).</summary>
    public static class FlattenCheck
    {
        /// <summary>
        /// The issues of <paramref name="plan"/> in the spec's order: outside the map or play area, lift, building, depth.
        /// <paramref name="inPlayArea"/> may be null (no play area: the whole map). The play area is checked at the
        /// band's bounding-box corners and the square's centre (the areas are near-convex).
        /// </summary>
        public static IReadOnlyList<FlattenIssue> Issues(FlattenPlan plan, IFlattenObstacles obstacles, Func<float2, bool> inPlayArea, FlattenLimits limits)
        {
            var issues = new List<FlattenIssue>();
            if (plan.OutsideMap || (inPlayArea != null && !InPlayArea(plan, inPlayArea)))
            {
                issues.Add(FlattenIssue.OutsideArea);
            }

            if (obstacles != null && obstacles.LiftInTheWay(plan))
            {
                issues.Add(FlattenIssue.LiftInTheWay);
            }

            if (obstacles != null && obstacles.BuildingInTheWay(plan))
            {
                issues.Add(FlattenIssue.BuildingInTheWay);
            }

            if (plan.DeepestChange > limits.MaxDepth)
            {
                issues.Add(FlattenIssue.TooDeep);
            }

            return issues;
        }

        private static bool InPlayArea(FlattenPlan plan, Func<float2, bool> inPlayArea)
        {
            plan.Bounds(out var min, out var max);
            return inPlayArea(plan.Centre) && inPlayArea(min) && inPlayArea(max)
                   && inPlayArea(new float2(min.x, max.y)) && inPlayArea(new float2(max.x, min.y));
        }
    }

    /// <summary>
    /// The obstacles of a running game (design §2): the built lifts' occupied rectangles (stations, towers and line
    /// corridor), the map's shacks (as discs of <see cref="ShackRadius"/>) and the built buildings' footprints.
    /// The affected area is taken as the square plus band's bounding box.
    /// </summary>
    public sealed class SessionFlattenObstacles : IFlattenObstacles
    {
        /// <summary>Same as the tow solver's shack radius (MapTowTerrain.ShackRadius).</summary>
        public const float ShackRadius = 6f;

        private readonly LiftRegistry _lifts;
        private readonly IReadOnlyList<float2> _shacks;
        private readonly ApartmentRegistry _apartments;
        private readonly ServiceBuildingRegistry _services;
        private readonly IReadOnlyList<BuildingFootprint> _buildings;

        public SessionFlattenObstacles(LiftRegistry lifts, IReadOnlyList<float2> shacks, ApartmentRegistry apartments,
            ServiceBuildingRegistry services = null)
        {
            _lifts = lifts;
            _shacks = shacks ?? Array.Empty<float2>();
            _apartments = apartments;
            _services = services;
        }

        /// <summary>
        /// With every built building's footprint at once (<c>GameSession.BuildingFootprints()</c>: apartments, service
        /// buildings, ski gardens and ski schools), so the flatten check sees the same set as the building checks.
        /// </summary>
        public SessionFlattenObstacles(LiftRegistry lifts, IReadOnlyList<float2> shacks, IReadOnlyList<BuildingFootprint> buildings)
        {
            _lifts = lifts;
            _shacks = shacks ?? Array.Empty<float2>();
            _buildings = buildings;
        }

        public bool LiftInTheWay(FlattenPlan plan)
        {
            if (_lifts == null)
            {
                return false;
            }

            var area = Area(plan);
            foreach (var rect in _lifts.Occupied)
            {
                if (area.Overlaps(rect))
                {
                    return true;
                }
            }

            return false;
        }

        public bool BuildingInTheWay(FlattenPlan plan)
        {
            foreach (var shack in _shacks)
            {
                if (plan.DistanceToSquare(shack) <= plan.Band + ShackRadius)
                {
                    return true;
                }
            }

            var reach = plan.HalfSide + plan.Band;
            var area = new BuildingFootprint(plan.Centre, 0f, new float2(reach * 2f));
            return area.OverlapsAny(_buildings)
                   || (_apartments != null && area.OverlapsAny(_apartments.Footprints))
                   || (_services != null && area.OverlapsAny(_services.Footprints));
        }

        private static OrientedRect Area(FlattenPlan plan)
        {
            var reach = plan.HalfSide + plan.Band;
            return new OrientedRect(plan.Centre, new float2(0f, 1f), reach, reach);
        }
    }
}
