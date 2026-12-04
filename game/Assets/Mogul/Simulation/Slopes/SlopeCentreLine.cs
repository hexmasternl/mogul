using System;
using System.Collections.Generic;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>
    /// A slope's centre line (game-play-slope-creator design §2): a centripetal Catmull-Rom spline through the start
    /// zone centre, the bend points and the end zone centre, evaluated in map space (X/Z). It passes through every
    /// control point, so "drag the line here" puts the line there. Pure maths, no Unity object types.
    /// </summary>
    public static class SlopeCentreLine
    {
        /// <summary>Centripetal parameterisation (alpha 0.5): no cusps or self-intersections inside a span.</summary>
        public const float Alpha = 0.5f;

        /// <summary>
        /// Points along the curve about every <paramref name="step"/> metres (curve length), from the first to the
        /// last control point inclusive. Two control points give the straight line between them.
        /// </summary>
        public static float2[] Sample(IReadOnlyList<float2> controlPoints, float step)
        {
            if (controlPoints == null)
            {
                throw new ArgumentNullException(nameof(controlPoints));
            }

            if (controlPoints.Count < 2)
            {
                throw new ArgumentException("A centre line needs at least two control points.", nameof(controlPoints));
            }

            if (step <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(step));
            }

            // A dense polyline per span, then resampled at even arc length so samples are `step` apart along the curve.
            var dense = new List<float2> { controlPoints[0] };
            for (var i = 0; i < controlPoints.Count - 1; i++)
            {
                var p0 = i > 0 ? controlPoints[i - 1] : 2f * controlPoints[0] - controlPoints[1];
                var p1 = controlPoints[i];
                var p2 = controlPoints[i + 1];
                var p3 = i + 2 < controlPoints.Count ? controlPoints[i + 2] : 2f * p2 - p1;
                var chord = math.distance(p1, p2);
                var n = math.max(2, (int)math.ceil(chord / math.max(0.25f, step * 0.25f)));
                for (var k = 1; k <= n; k++)
                {
                    dense.Add(k == n ? p2 : Evaluate(p0, p1, p2, p3, k / (float)n));
                }
            }

            return Resample(dense, step);
        }

        /// <summary>The curve's length in metres (map space).</summary>
        public static float Length(IReadOnlyList<float2> controlPoints)
        {
            var points = Sample(controlPoints, 0.5f);
            return PolylineLength(points);
        }

        /// <summary>The length of a polyline (metres).</summary>
        public static float PolylineLength(IReadOnlyList<float2> points)
        {
            var length = 0f;
            for (var i = 1; i < points.Count; i++)
            {
                length += math.distance(points[i - 1], points[i]);
            }

            return length;
        }

        /// <summary>Heights under <paramref name="points"/>: the line draped on the ground.</summary>
        public static float[] Drape(IReadOnlyList<float2> points, HeightField field)
        {
            var heights = new float[points.Count];
            for (var i = 0; i < points.Count; i++)
            {
                heights[i] = field.AltitudeAt(points[i].x, points[i].y);
            }

            return heights;
        }

        /// <summary>One centripetal Catmull-Rom span from <paramref name="p1"/> (t = 0) to <paramref name="p2"/> (t = 1).</summary>
        public static float2 Evaluate(float2 p0, float2 p1, float2 p2, float2 p3, float t)
        {
            var t0 = 0f;
            var t1 = t0 + Knot(p0, p1);
            var t2 = t1 + Knot(p1, p2);
            var t3 = t2 + Knot(p2, p3);
            if (t2 - t1 < 1e-5f)
            {
                return math.lerp(p1, p2, t);
            }

            var u = math.lerp(t1, t2, t);
            var a1 = Blend(p0, p1, t0, t1, u);
            var a2 = Blend(p1, p2, t1, t2, u);
            var a3 = Blend(p2, p3, t2, t3, u);
            var b1 = Blend(a1, a2, t0, t2, u);
            var b2 = Blend(a2, a3, t1, t3, u);
            return Blend(b1, b2, t1, t2, u);
        }

        private static float Knot(float2 a, float2 b) => math.max(math.pow(math.distance(a, b), Alpha), 1e-4f);

        private static float2 Blend(float2 a, float2 b, float ta, float tb, float u) =>
            tb - ta < 1e-6f ? a : (tb - u) / (tb - ta) * a + (u - ta) / (tb - ta) * b;

        private static float2[] Resample(List<float2> dense, float step)
        {
            var total = PolylineLength(dense);
            var count = math.max(1, (int)math.ceil(total / step - 0.01f));
            var spacing = total / count;
            var result = new float2[count + 1];
            result[0] = dense[0];
            var segment = 1;
            var walked = 0f;
            for (var k = 1; k < count; k++)
            {
                var target = k * spacing;
                while (segment < dense.Count - 1 && walked + math.distance(dense[segment - 1], dense[segment]) < target)
                {
                    walked += math.distance(dense[segment - 1], dense[segment]);
                    segment++;
                }

                var len = math.distance(dense[segment - 1], dense[segment]);
                var t = len > 1e-6f ? (target - walked) / len : 0f;
                result[k] = math.lerp(dense[segment - 1], dense[segment], math.saturate(t));
            }

            result[count] = dense[dense.Count - 1];
            return result;
        }
    }
}
