using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>
    /// The piste area a slope prepares (game-play-piste-lift-connections design §4): its strip and the zone discs it
    /// builds itself, with the lift ground inside it that must keep its height. Trees, rocks and smoothing are
    /// evaluated over this area; a zone already built by another slope is left out so it is not cleared or charged twice.
    /// </summary>
    public sealed class SlopeArea
    {
        private readonly List<(float2 Centre, float Radius)> _zones = new List<(float2, float)>();
        private readonly List<OrientedRect> _fixed = new List<OrientedRect>();

        private readonly List<SlopeOutline> _excludedStrips = new List<SlopeOutline>();
        private readonly List<(float2 Centre, float Radius)> _excludedZones = new List<(float2, float)>();

        public SlopeArea(SlopeOutline strip, IEnumerable<(float2 Centre, float Radius)> zones = null, IEnumerable<OrientedRect> fixedGround = null,
            IEnumerable<SlopeOutline> excludedStrips = null, IEnumerable<(float2 Centre, float Radius)> excludedZones = null)
        {
            Strip = strip ?? throw new ArgumentNullException(nameof(strip));
            if (excludedStrips != null)
            {
                _excludedStrips.AddRange(excludedStrips);
            }

            if (excludedZones != null)
            {
                _excludedZones.AddRange(excludedZones);
            }
            var min = strip.Min;
            var max = strip.Max;
            if (zones != null)
            {
                foreach (var zone in zones)
                {
                    if (zone.Radius <= 0f)
                    {
                        continue;
                    }

                    _zones.Add(zone);
                    min = math.min(min, zone.Centre - zone.Radius);
                    max = math.max(max, zone.Centre + zone.Radius);
                }
            }

            if (fixedGround != null)
            {
                foreach (var rect in fixedGround)
                {
                    var (rMin, rMax) = rect.Bounds();
                    if (rMax.x >= min.x - BlendReach && rMax.y >= min.y - BlendReach && rMin.x <= max.x + BlendReach && rMin.y <= max.y + BlendReach)
                    {
                        _fixed.Add(rect);
                    }
                }
            }

            Min = min;
            Max = max;
        }

        /// <summary>How far beyond the area a lift footprint is still taken into account (the smoothing blend band).</summary>
        private const float BlendReach = SlopeSmoothing.BlendBand;

        /// <summary>The slope's strip.</summary>
        public SlopeOutline Strip { get; }

        /// <summary>The zone discs this slope builds (centre and radius).</summary>
        public IReadOnlyList<(float2 Centre, float Radius)> Zones => _zones;

        /// <summary>Lift station, tower and tow corridor footprints whose ground never changes.</summary>
        public IReadOnlyList<OrientedRect> FixedGround => _fixed;

        public float2 Min { get; }

        public float2 Max { get; }

        /// <summary>Whether a map point lies in the strip or one of the zones, and not on ground already built (<see cref="InExcluded"/>).</summary>
        public bool Contains(float2 p) => Beyond(p) <= 0f && !InExcluded(p);

        /// <summary>
        /// Whether a point lies on piste ground another slope already built (a merged slope's host and the other built
        /// slopes and zones; game-play-slope-merging design D5): it is neither cleared, charged nor smoothed again.
        /// </summary>
        public bool InExcluded(float2 p) => ExcludedDistance(p) <= 0f;

        /// <summary>How far a point lies outside the excluded ground (m; ≤ 0 inside, infinity without any).</summary>
        private float ExcludedDistance(float2 p)
        {
            var best = float.PositiveInfinity;
            foreach (var strip in _excludedStrips)
            {
                var reach = strip.HalfWidth + SlopeSmoothing.BlendBand;
                if (p.x < strip.Min.x - reach || p.y < strip.Min.y - reach || p.x > strip.Max.x + reach || p.y > strip.Max.y + reach)
                {
                    continue;
                }

                best = math.min(best, strip.Distance(p) - strip.HalfWidth);
            }

            foreach (var zone in _excludedZones)
            {
                best = math.min(best, math.distance(p, zone.Centre) - zone.Radius);
            }

            return best;
        }

        /// <summary>
        /// How far a point lies outside the area (m; ≤ 0 inside). Exact up to <see cref="SlopeOutline.ExactBeyond"/>
        /// beyond the strip; infinity far from everything.
        /// </summary>
        public float Beyond(float2 p)
        {
            var best = Strip.Distance(p) - Strip.HalfWidth;
            foreach (var zone in _zones)
            {
                best = math.min(best, math.distance(p, zone.Centre) - zone.Radius);
            }

            return best;
        }

        /// <summary>
        /// How much smoothing a point may take because of lift ground: 0 on a lift footprint, easing to 1 over the
        /// blend band around it, so a station never floats or sinks and no step forms at its edge.
        /// </summary>
        public float FixedWeight(float2 p)
        {
            var weight = 1f;
            if (_excludedStrips.Count > 0 || _excludedZones.Count > 0)
            {
                var d = ExcludedDistance(p);
                if (d < SlopeSmoothing.BlendBand)
                {
                    weight = d <= 0f ? 0f : math.smoothstep(0f, SlopeSmoothing.BlendBand, d);
                }
            }

            foreach (var rect in _fixed)
            {
                var l = rect.ToLocal(p);
                var q = math.max(math.abs(l) - new float2(rect.HalfWidth, rect.HalfLength), 0f);
                var d = math.length(q);
                if (d < SlopeSmoothing.BlendBand)
                {
                    weight = math.min(weight, math.smoothstep(0f, SlopeSmoothing.BlendBand, d));
                }
            }

            return weight;
        }
    }
}
