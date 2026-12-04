using System;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Session;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>
    /// Everything the Draw slope preview shows and the build does (design "the preview and the built slope agree"):
    /// the plan, the trees and rocks inside the outline, the smoothing and the price.
    /// </summary>
    public sealed class SlopeEstimate
    {
        public SlopeEstimate(SlopePlan plan, int[] trees, int[] rocks, SlopeSmoothingPlan smoothing, Quote quote)
        {
            Plan = plan ?? throw new ArgumentNullException(nameof(plan));
            Trees = trees ?? Array.Empty<int>();
            Rocks = rocks ?? Array.Empty<int>();
            Smoothing = smoothing ?? SlopeSmoothingPlan.None;
            Quote = quote ?? throw new ArgumentNullException(nameof(quote));
        }

        public SlopePlan Plan { get; }

        /// <summary>Tree indices (ascending) inside the outline: building removes them.</summary>
        public int[] Trees { get; }

        /// <summary>Rock indices (ascending) inside the outline: building removes them.</summary>
        public int[] Rocks { get; }

        public SlopeSmoothingPlan Smoothing { get; }

        public Quote Quote { get; }
    }

    /// <summary>The outcome of <see cref="GameSession.BuildSlope"/>.</summary>
    public sealed class SlopeBuildResult
    {
        public SlopeBuildResult(SlopeEstimate estimate, Slope slope, Affordability paid)
        {
            Estimate = estimate;
            Slope = slope;
            Paid = paid;
        }

        public SlopeEstimate Estimate { get; }

        /// <summary>The built slope, or null when nothing was built.</summary>
        public Slope Slope { get; }

        public Affordability Paid { get; }

        public bool Built => Slope != null;
    }

    /// <summary>
    /// The obstacles of a running game for slopes (design §3): the map's shacks and every built building footprint,
    /// the lift stations and towers, and the tow lifts' tracks. Chair lift cables are not obstacles.
    /// </summary>
    public sealed class SessionSlopeObstacles : ISlopeObstacles
    {
        /// <summary>Half the side of the square a shack takes (same reach as the flatten check's shack radius).</summary>
        public const float ShackHalfSide = 6f;

        /// <summary>Half the length and width of a chair or detachable station footprint (m).</summary>
        public const float CableStationHalfLength = 10f;
        public const float CableStationHalfWidth = 6f;

        /// <summary>Half the side of a chair lift tower's footprint (m).</summary>
        public const float TowerHalfSide = 2f;

        private readonly GameSession _session;

        public SessionSlopeObstacles(GameSession session) => _session = session ?? throw new ArgumentNullException(nameof(session));

        public float BuildingInTheWay(SlopeOutline outline)
        {
            var first = -1f;
            if (_session.Cover != null)
            {
                foreach (var shack in _session.Cover.Shacks)
                {
                    first = Earliest(first, outline.FirstOverlap(new OrientedRect(shack.Position, new float2(0f, 1f), ShackHalfSide, ShackHalfSide)));
                }
            }

            foreach (var footprint in _session.BuildingFootprints())
            {
                first = Earliest(first, outline.FirstOverlap(footprint));
            }

            return first;
        }

        public float LiftInTheWay(SlopeOutline outline)
        {
            var first = -1f;
            foreach (var tow in _session.Lifts.TowLifts)
            {
                first = Earliest(first, outline.FirstOverlap(tow.Plan.BaseFootprint));
                first = Earliest(first, outline.FirstOverlap(tow.Plan.TopFootprint));
            }

            foreach (var chair in _session.Lifts.ChairLifts)
            {
                first = Earliest(first, CableLift(outline, chair.Line));
            }

            foreach (var lift in _session.Lifts.DetachableLifts)
            {
                first = Earliest(first, CableLift(outline, lift.Line));
            }

            return first;
        }

        public float TowTrackInTheWay(SlopeOutline outline)
        {
            var first = -1f;
            foreach (var tow in _session.Lifts.TowLifts)
            {
                first = Earliest(first, outline.FirstOverlap(tow.Plan.Corridor));
            }

            return first;
        }

        public bool HasLiftEntrance(float2 centre, float diameter)
        {
            var radius = diameter * 0.5f;
            foreach (var ends in _session.LiftEnds())
            {
                if (math.distancesq(ends.Entrance, centre) <= radius * radius)
                {
                    return true;
                }
            }

            return false;
        }

        private static float CableLift(SlopeOutline outline, Mogul.Simulation.Lifts.Cable.CableLiftLine line)
        {
            var frame = line.Frame;
            var first = Earliest(-1f, outline.FirstOverlap(new OrientedRect(line.BaseGround, frame.Forward, CableStationHalfLength, CableStationHalfWidth)));
            first = Earliest(first, outline.FirstOverlap(new OrientedRect(line.TopGround, frame.Forward, CableStationHalfLength, CableStationHalfWidth)));
            foreach (var tower in line.Towers)
            {
                var at = frame.ToMap(new float2(0f, tower.DistanceAlong));
                first = Earliest(first, outline.FirstOverlap(new OrientedRect(at, frame.Forward, TowerHalfSide, TowerHalfSide)));
            }

            return first;
        }

        private static float Earliest(float a, float b) => a < 0f ? b : b < 0f ? a : math.min(a, b);
    }
}
