using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>
    /// Turns a planned route into a track: smooths the line, fits an altitude profile with a maximum
    /// gradient, and cuts and fills the ground with a level cross-section and blended embankments.
    /// </summary>
    public static class TrackCarver
    {
        /// <summary>Chaikin corner cutting; the end points stay where they are.</summary>
        public static List<float2> Smooth(IReadOnlyList<float2> points, int iterations)
        {
            var current = new List<float2>(points);
            for (var it = 0; it < iterations && current.Count > 2; it++)
            {
                var next = new List<float2>(current.Count * 2) { current[0] };
                for (var i = 0; i < current.Count - 1; i++)
                {
                    var a = current[i];
                    var b = current[i + 1];
                    if (i > 0)
                    {
                        next.Add(math.lerp(a, b, 0.25f));
                    }

                    if (i < current.Count - 2)
                    {
                        next.Add(math.lerp(a, b, 0.75f));
                    }
                }

                next.Add(current[current.Count - 1]);
                current = next;
            }

            return current;
        }

        /// <summary>Evenly spaced points along the line, including both ends.</summary>
        public static List<float2> Resample(IReadOnlyList<float2> points, float step)
        {
            var result = new List<float2>();
            if (points.Count == 0)
            {
                return result;
            }

            result.Add(points[0]);
            var carry = 0f;
            for (var i = 0; i < points.Count - 1; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                var len = math.distance(a, b);
                var t = step - carry;
                while (t <= len)
                {
                    result.Add(math.lerp(a, b, t / len));
                    t += step;
                }

                carry = len - (t - step);
            }

            if (math.distance(result[result.Count - 1], points[points.Count - 1]) > step * 0.25f)
            {
                result.Add(points[points.Count - 1]);
            }

            return result;
        }

        public static float Length(IReadOnlyList<float2> points)
        {
            var total = 0f;
            for (var i = 0; i < points.Count - 1; i++)
            {
                total += math.distance(points[i], points[i + 1]);
            }

            return total;
        }

        /// <summary>
        /// Altitudes along evenly spaced <paramref name="points"/>: the ground smoothed over
        /// <paramref name="smoothRadius"/> metres, then bent so no step is steeper than
        /// <paramref name="maxGrade"/> (rise over run). The first point keeps its ground altitude; the
        /// last keeps at least <paramref name="minEndAltitude"/>.
        /// </summary>
        public static float[] Profile(HeightField field, IReadOnlyList<float2> points, float maxGrade, float smoothRadius, float minEndAltitude = float.MinValue, float[] gradeScale = null)
        {
            var n = points.Count;
            var ground = new float[n];
            for (var i = 0; i < n; i++)
            {
                ground[i] = field.AltitudeAt(points[i].x, points[i].y);
            }

            var profile = new float[n];
            var reach = math.max(1, (int)math.round(smoothRadius / math.max(1e-3f, AverageStep(points))));
            for (var i = 0; i < n; i++)
            {
                var sum = 0f;
                var count = 0;
                for (var j = math.max(0, i - reach); j <= math.min(n - 1, i + reach); j++)
                {
                    sum += ground[j];
                    count++;
                }

                profile[i] = sum / count;
            }

            profile[0] = ground[0];
            profile[n - 1] = math.max(ground[n - 1], minEndAltitude);

            for (var pass = 0; pass < 400; pass++)
            {
                var changed = false;
                for (var i = 1; i < n - 1; i++)
                {
                    changed |= Limit(profile, i, i - 1, GradeAt(i, i - 1) * math.distance(points[i], points[i - 1]));
                }

                for (var i = n - 2; i > 0; i--)
                {
                    changed |= Limit(profile, i, i + 1, GradeAt(i, i + 1) * math.distance(points[i], points[i + 1]));
                }

                if (!changed)
                {
                    break;
                }
            }

            return profile;

            float GradeAt(int a, int b) => gradeScale == null ? maxGrade : maxGrade * math.min(gradeScale[a], gradeScale[b]);
        }

        /// <summary>
        /// Per point, 1 on straight stretches falling to <paramref name="landing"/> where the line turns
        /// back on itself within <paramref name="window"/> metres, so hairpins get near-level landings
        /// and the two legs of a hairpin do not sit at very different heights side by side.
        /// </summary>
        public static float[] TurnLandings(IReadOnlyList<float2> points, float window, float landing)
        {
            var n = points.Count;
            var scale = new float[n];
            var step = math.max(1e-3f, AverageStep(points));
            var reach = math.max(1, (int)math.round(window / step));
            for (var i = 0; i < n; i++)
            {
                var a = points[math.max(0, i - reach)];
                var b = points[i];
                var c = points[math.min(n - 1, i + reach)];
                var inDir = b - a;
                var outDir = c - b;
                var turn = 0f;
                if (math.lengthsq(inDir) > 1e-6f && math.lengthsq(outDir) > 1e-6f)
                {
                    turn = math.degrees(math.acos(math.clamp(math.dot(math.normalize(inDir), math.normalize(outDir)), -1f, 1f)));
                }

                scale[i] = math.lerp(1f, landing, math.smoothstep(50f, 140f, turn));
            }

            // Spread each landing over the window so the legs leave it gently.
            var spread = new float[n];
            for (var i = 0; i < n; i++)
            {
                var m = scale[i];
                for (var j = math.max(0, i - reach); j <= math.min(n - 1, i + reach); j++)
                {
                    m = math.min(m, scale[j]);
                }

                spread[i] = m;
            }

            return spread;
        }

        private static bool Limit(float[] profile, int i, int neighbour, float maxRise)
        {
            var clamped = math.clamp(profile[i], profile[neighbour] - maxRise, profile[neighbour] + maxRise);
            if (math.abs(clamped - profile[i]) < 1e-4f)
            {
                return false;
            }

            profile[i] = clamped;
            return true;
        }

        private static float AverageStep(IReadOnlyList<float2> points) =>
            points.Count < 2 ? 1f : Length(points) / (points.Count - 1);

        /// <summary>
        /// Cuts and fills the ground to the profile: level across within <paramref name="halfWidth"/>,
        /// blending back to the original ground over <paramref name="blend"/> metres. Cells marked in
        /// <paramref name="locked"/> keep their height. <paramref name="footprint"/>, when given, receives
        /// the blend weight (1 on the level part) where it is larger than what is already there.
        /// </summary>
        public static void Carve(
            HeightField field,
            IReadOnlyList<float2> points,
            float[] profile,
            float halfWidth,
            float blend,
            bool[] locked = null,
            float[] footprint = null)
        {
            var reach = halfWidth + blend;
            var nearest = new Dictionary<int, (float distance, float altitude)>();
            for (var s = 0; s < points.Count - 1; s++)
            {
                var a = points[s];
                var b = points[s + 1];
                var min = math.min(a, b) - reach;
                var max = math.max(a, b) + reach;
                var x0 = math.max(0, (int)math.floor(min.x / field.Spacing));
                var z0 = math.max(0, (int)math.floor(min.y / field.Spacing));
                var x1 = math.min(field.SizeX - 1, (int)math.ceil(max.x / field.Spacing));
                var z1 = math.min(field.SizeZ - 1, (int)math.ceil(max.y / field.Spacing));
                var ab = b - a;
                var lenSq = math.max(math.lengthsq(ab), 1e-6f);
                for (var z = z0; z <= z1; z++)
                {
                    for (var x = x0; x <= x1; x++)
                    {
                        var p = new float2(x, z) * field.Spacing;
                        var t = math.saturate(math.dot(p - a, ab) / lenSq);
                        var d = math.distance(p, a + ab * t);
                        if (d > reach)
                        {
                            continue;
                        }

                        var index = z * field.SizeX + x;
                        if (!nearest.TryGetValue(index, out var current) || d < current.distance)
                        {
                            nearest[index] = (d, math.lerp(profile[s], profile[s + 1], t));
                        }
                    }
                }
            }

            var keys = new List<int>(nearest.Keys);
            keys.Sort();
            foreach (var index in keys)
            {
                if (locked != null && locked[index])
                {
                    continue;
                }

                var (distance, altitude) = nearest[index];
                var w = distance <= halfWidth ? 1f : 1f - math.smoothstep(halfWidth, reach, distance);
                field.Heights[index] = math.lerp(field.Heights[index], altitude, w);
                if (footprint != null && w > footprint[index])
                {
                    footprint[index] = w;
                }
            }
        }

        /// <summary>The largest gradient (rise over run) over any stretch of <paramref name="stretch"/> metres.</summary>
        public static float MaxGrade(HeightField field, IReadOnlyList<float2> points, float stretch) => SteepestStretch(field, points, stretch).grade;

        /// <summary>The steepest stretch of <paramref name="stretch"/> metres and where it starts.</summary>
        public static (float grade, float2 at) SteepestStretch(HeightField field, IReadOnlyList<float2> points, float stretch)
        {
            var even = Resample(points, 1f);
            var steps = math.max(1, (int)math.round(stretch));
            var worst = 0f;
            var at = even.Count > 0 ? even[0] : float2.zero;
            for (var i = 0; i + steps < even.Count; i++)
            {
                var a = field.AltitudeAt(even[i].x, even[i].y);
                var b = field.AltitudeAt(even[i + steps].x, even[i + steps].y);
                var grade = math.abs(b - a) / steps;
                if (grade > worst)
                {
                    worst = grade;
                    at = even[i];
                }
            }

            return (worst, at);
        }
    }
}
