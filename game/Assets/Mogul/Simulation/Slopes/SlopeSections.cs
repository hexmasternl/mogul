using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>Which part of a slope a distance along its centre line lies in (slope-network "End sections and middle section").</summary>
    public enum SlopeSection
    {
        /// <summary>Inside the start or end zone: before the official start point or after the official end point.</summary>
        Zone,

        /// <summary>The first or last stretch of the run (50 m, or a quarter of a run shorter than 200 m): lifts may cross here.</summary>
        End,

        /// <summary>The rest of the run: lifts must keep their clearance.</summary>
        Middle,
    }

    /// <summary>
    /// A slope's official start and end points and its end and middle sections (game-play-piste-lift-connections
    /// design §1). The official start is where the centre line last leaves the start zone, the official end where it
    /// first enters the end zone after that. Computed from the centre line and the zones, never saved, so previews,
    /// built slopes and old saves all agree.
    /// </summary>
    public sealed class SlopeSections
    {
        public SlopeSections(float length, float officialStart, float officialEnd)
        {
            Length = math.max(0f, length);
            OfficialStart = math.clamp(officialStart, 0f, Length);
            OfficialEnd = math.clamp(officialEnd, OfficialStart, Length);
            EndLength = math.min(SlopeLimits.EndSectionLength, Run * 0.25f);
        }

        /// <summary>The centre line's whole length (zone centre to zone centre, m).</summary>
        public float Length { get; }

        /// <summary>Distance along the centre line of the official start point (m).</summary>
        public float OfficialStart { get; }

        /// <summary>Distance along the centre line of the official end point (m).</summary>
        public float OfficialEnd { get; }

        /// <summary>The run: the centre line between the official points (m).</summary>
        public float Run => OfficialEnd - OfficialStart;

        /// <summary>The length of each end section: 50 m, or a quarter of a run shorter than 200 m.</summary>
        public float EndLength { get; }

        /// <summary>Where the middle section starts (m along).</summary>
        public float MiddleStart => OfficialStart + EndLength;

        /// <summary>Where the middle section ends (m along).</summary>
        public float MiddleEnd => OfficialEnd - EndLength;

        public float MiddleLength => math.max(0f, MiddleEnd - MiddleStart);

        /// <summary>The section at a distance along the centre line.</summary>
        public SlopeSection SectionAt(float along)
        {
            if (along < OfficialStart || along > OfficialEnd)
            {
                return SlopeSection.Zone;
            }

            return along < MiddleStart || along > MiddleEnd ? SlopeSection.End : SlopeSection.Middle;
        }

        public bool InMiddle(float along) => SectionAt(along) == SlopeSection.Middle;

        /// <summary>The sections of a sampled centre line between a start zone and an end zone.</summary>
        public static SlopeSections Of(IReadOnlyList<float2> points, float2 startCentre, float startRadius, float2 endCentre, float endRadius)
        {
            if (points == null || points.Count < 2)
            {
                throw new ArgumentException("Sections need a centre line of at least two points.", nameof(points));
            }

            var distances = new float[points.Count];
            for (var i = 1; i < points.Count; i++)
            {
                distances[i] = distances[i - 1] + math.distance(points[i - 1], points[i]);
            }

            var length = distances[distances.Length - 1];

            // Official start: the last place the line goes from inside the start zone to outside it.
            var start = Inside(points[0], startCentre, startRadius) ? -1f : 0f;
            for (var i = 0; i < points.Count - 1; i++)
            {
                if (Inside(points[i], startCentre, startRadius) && !Inside(points[i + 1], startCentre, startRadius))
                {
                    start = Crossing(points[i], points[i + 1], distances[i], distances[i + 1], startCentre, startRadius, true);
                }
            }

            if (start < 0f)
            {
                start = length; // the line never leaves the start zone
            }

            // Official end: the first place after the official start where the line enters the end zone.
            var end = length;
            for (var i = 0; i < points.Count - 1; i++)
            {
                if (distances[i + 1] <= start)
                {
                    continue;
                }

                var from = points[i];
                if (distances[i] < start)
                {
                    var span = math.max(1e-6f, distances[i + 1] - distances[i]);
                    from = math.lerp(points[i], points[i + 1], (start - distances[i]) / span);
                }

                if (Inside(from, endCentre, endRadius))
                {
                    end = math.max(start, distances[i]); // the zones overlap where the line leaves the start zone
                    break;
                }

                if (Inside(points[i + 1], endCentre, endRadius))
                {
                    end = Crossing(points[i], points[i + 1], distances[i], distances[i + 1], endCentre, endRadius, false);
                    break;
                }
            }

            return new SlopeSections(length, start, math.max(start, end));
        }

        /// <summary>The sections of a profile between two zones.</summary>
        public static SlopeSections Of(SlopeProfile profile, float2 startCentre, float startDiameter, float2 endCentre, float endDiameter) =>
            Of(profile.Points, startCentre, startDiameter * 0.5f, endCentre, endDiameter * 0.5f);

        private static bool Inside(float2 p, float2 centre, float radius) => math.distancesq(p, centre) <= radius * radius;

        /// <summary>The distance along the line where the piece a→b leaves (<paramref name="leaving"/>) or enters the circle.</summary>
        private static float Crossing(float2 a, float2 b, float da, float db, float2 centre, float radius, bool leaving)
        {
            var ab = b - a;
            var ac = a - centre;
            var qa = math.dot(ab, ab);
            if (qa < 1e-9f)
            {
                return da;
            }

            var qb = 2f * math.dot(ac, ab);
            var qc = math.dot(ac, ac) - radius * radius;
            var root = math.sqrt(math.max(0f, qb * qb - 4f * qa * qc));
            var t = leaving ? (-qb + root) / (2f * qa) : (-qb - root) / (2f * qa);
            return math.lerp(da, db, math.saturate(t));
        }
    }
}
