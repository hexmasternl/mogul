using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>One 10 m piece of a slope with its steepness and colour (slope-network "Difficulty from the steepest stretch").</summary>
    public readonly struct SlopeSegment
    {
        public SlopeSegment(float start, float end, float steepnessDegrees, PisteColour colour)
        {
            Start = start;
            End = end;
            SteepnessDegrees = steepnessDegrees;
            Colour = colour;
        }

        /// <summary>Distance along the centre line where the segment starts (m).</summary>
        public float Start { get; }

        public float End { get; }

        public float Middle => (Start + End) * 0.5f;

        /// <summary>Fall along the line over the 30 m window centred on the segment (degrees; negative uphill).</summary>
        public float SteepnessDegrees { get; }

        public PisteColour Colour { get; }
    }

    /// <summary>
    /// A centre line sampled every metre and draped on the ground, cut into 10 m segments with their steepness
    /// measured over a 30 m window (design §2, docs/slopes.md §3). The slope's colour is the colour of its steepest
    /// segment, so one short bump never decides it but one long pitch does.
    /// </summary>
    public sealed class SlopeProfile
    {
        private SlopeProfile(float2[] points, float[] heights, float[] distances, SlopeSegment[] segments)
        {
            Points = points;
            Heights = heights;
            Distances = distances;
            Segments = segments;
            Length = distances[distances.Length - 1];
            var steepest = 0;
            for (var i = 1; i < segments.Length; i++)
            {
                if (segments[i].SteepnessDegrees > segments[steepest].SteepnessDegrees)
                {
                    steepest = i;
                }
            }

            SteepestIndex = steepest;
        }

        /// <summary>Map positions about every metre along the line, first and last on the zone centres.</summary>
        public float2[] Points { get; }

        /// <summary>Ground altitude under each point.</summary>
        public float[] Heights { get; }

        /// <summary>Distance along the line of each point (m).</summary>
        public float[] Distances { get; }

        public SlopeSegment[] Segments { get; }

        public float Length { get; }

        public int SteepestIndex { get; }

        public SlopeSegment Steepest => Segments[SteepestIndex];

        /// <summary>The slope's colour: its steepest segment's.</summary>
        public PisteColour Colour => Steepest.Colour;

        /// <summary>Measures a centre line through <paramref name="controlPoints"/> on <paramref name="field"/>.</summary>
        public static SlopeProfile Measure(IReadOnlyList<float2> controlPoints, HeightField field, float step = SlopeLimits.SampleStep)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            var points = SlopeCentreLine.Sample(controlPoints, step);
            return FromPoints(points, SlopeCentreLine.Drape(points, field));
        }

        /// <summary>A profile from sampled points and heights (tests feed synthetic profiles through here).</summary>
        public static SlopeProfile FromPoints(float2[] points, float[] heights)
        {
            var distances = new float[points.Length];
            for (var i = 1; i < points.Length; i++)
            {
                distances[i] = distances[i - 1] + math.distance(points[i - 1], points[i]);
            }

            var length = distances[distances.Length - 1];
            var count = math.max(1, (int)math.ceil(length / SlopeLimits.SegmentLength - 1e-4f));
            var segments = new SlopeSegment[count];
            for (var s = 0; s < count; s++)
            {
                var start = s * SlopeLimits.SegmentLength;
                var end = math.min(length, start + SlopeLimits.SegmentLength);
                var steepness = WindowSteepness(distances, heights, (start + end) * 0.5f, SlopeLimits.SteepnessWindow);
                segments[s] = new SlopeSegment(start, end, steepness, Classify(steepness));
            }

            return new SlopeProfile(points, heights, distances, segments);
        }

        /// <summary>The colour of a steepness (degrees): green up to 12°, blue to 20°, red to 28°, black above.</summary>
        public static PisteColour Classify(float steepnessDegrees) =>
            steepnessDegrees <= SlopeLimits.GreenMax ? PisteColour.Green
            : steepnessDegrees <= SlopeLimits.BlueMax ? PisteColour.Blue
            : steepnessDegrees <= SlopeLimits.RedMax ? PisteColour.Red
            : PisteColour.Black;

        /// <summary>Ground altitude at a distance along the line (linear between samples, clamped).</summary>
        public float HeightAt(float distance) => Interpolate(Distances, Heights, distance);

        /// <summary>Map position at a distance along the line (linear between samples, clamped).</summary>
        public float2 PointAt(float distance)
        {
            var i = IndexAt(Distances, distance);
            if (i >= Points.Length - 1)
            {
                return Points[Points.Length - 1];
            }

            var span = Distances[i + 1] - Distances[i];
            var t = span > 1e-6f ? math.saturate((distance - Distances[i]) / span) : 0f;
            return math.lerp(Points[i], Points[i + 1], t);
        }

        /// <summary>
        /// The first distance where a <see cref="SlopeLimits.SteepnessWindow"/> window rises by more than the
        /// tolerance, or −1 when the line never climbs. Lines shorter than the window are tested end to end.
        /// </summary>
        public float FirstUphill()
        {
            var window = math.min(SlopeLimits.SteepnessWindow, Length);
            for (var s = 0f; s + window <= Length + 1e-3f; s += SlopeLimits.SampleStep)
            {
                if (HeightAt(s + window) - HeightAt(s) > SlopeLimits.UphillTolerance)
                {
                    return s;
                }
            }

            return -1f;
        }

        /// <summary>The first segment steeper than the limit, or −1.</summary>
        public int FirstTooSteep()
        {
            for (var i = 0; i < Segments.Length; i++)
            {
                if (Segments[i].SteepnessDegrees > SlopeLimits.MaxSteepness)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>The start of the first run of segments flatter than 3° covering at least 100 m, or −1.</summary>
        public float FirstLongFlat()
        {
            var runStart = -1f;
            foreach (var segment in Segments)
            {
                if (segment.SteepnessDegrees < SlopeLimits.FlatDegrees)
                {
                    if (runStart < 0f)
                    {
                        runStart = segment.Start;
                    }

                    if (segment.End - runStart >= SlopeLimits.FlatLength - 1e-3f)
                    {
                        return runStart;
                    }
                }
                else
                {
                    runStart = -1f;
                }
            }

            return -1f;
        }

        private static float WindowSteepness(float[] distances, float[] heights, float centre, float window)
        {
            var length = distances[distances.Length - 1];
            var a = math.max(0f, centre - window * 0.5f);
            var b = math.min(length, centre + window * 0.5f);
            if (b - a < 1e-3f)
            {
                return 0f;
            }

            var fall = Interpolate(distances, heights, a) - Interpolate(distances, heights, b);
            return math.degrees(math.atan(fall / (b - a)));
        }

        private static float Interpolate(float[] distances, float[] values, float distance)
        {
            var i = IndexAt(distances, distance);
            if (i >= distances.Length - 1)
            {
                return values[values.Length - 1];
            }

            var span = distances[i + 1] - distances[i];
            var t = span > 1e-6f ? math.saturate((distance - distances[i]) / span) : 0f;
            return math.lerp(values[i], values[i + 1], t);
        }

        /// <summary>The last sample index at or before <paramref name="distance"/>.</summary>
        private static int IndexAt(float[] distances, float distance)
        {
            if (distance <= 0f)
            {
                return 0;
            }

            var i = Array.BinarySearch(distances, distance);
            if (i < 0)
            {
                i = ~i - 1;
            }

            return math.clamp(i, 0, distances.Length - 1);
        }
    }
}
