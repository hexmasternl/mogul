using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Cable
{
    /// <summary>Which part of a cable loop a point is on, in running order.</summary>
    public enum CableSide : byte
    {
        Up,
        TopWheel,
        Down,
        BaseWheel,
    }

    /// <summary>A point on a cable loop: world position (map X, altitude, map Z), unit tangent in the running direction, side.</summary>
    public readonly struct CablePoint
    {
        public CablePoint(float3 position, float3 tangent, CableSide side)
        {
            Position = position;
            Tangent = tangent;
            Side = side;
        }

        public float3 Position { get; }

        public float3 Tangent { get; }

        public CableSide Side { get; }
    }

    /// <summary>
    /// Builds a closed cable loop (chair design §2) in a line frame: up the up side through its supports, half round
    /// the top wheel, down the other side and half round the base wheel. Spans hang with a parabolic sag; points are
    /// at most <see cref="CableLoopPath.MaxSampleSpacing"/> apart.
    /// </summary>
    public sealed class CableLoopBuilder
    {
        private readonly LineFrame _frame;
        private readonly List<float3> _points = new List<float3>();
        private readonly List<double> _s = new List<double>();
        private double _upEnd;
        private double _topWheelEnd;
        private double _downEnd;

        public CableLoopBuilder(in LineFrame frame) => _frame = frame;

        /// <summary>Arc length so far.</summary>
        public double Length => _s.Count == 0 ? 0.0 : _s[_s.Count - 1];

        /// <summary>Adds a point given in the line frame (x across, along) at an altitude; duplicates are skipped.</summary>
        public void Add(float2 local, float altitude)
        {
            var map = _frame.ToMap(local);
            var p = new float3(map.x, altitude, map.y);
            if (_points.Count > 0)
            {
                var step = math.distance(_points[_points.Count - 1], p);
                if (step < 1e-6f)
                {
                    return;
                }

                _s.Add(_s[_s.Count - 1] + step);
            }
            else
            {
                _s.Add(0.0);
            }

            _points.Add(p);
        }

        /// <summary>
        /// One side through supports (distance along, cable altitude) in order of travel: upwards from the first to the
        /// last, or downwards from the last to the first. Each span sags by <paramref name="sagFraction"/> of its length at mid-span.
        /// </summary>
        public void Side(float x, IReadOnlyList<(float Along, float Altitude)> supports, bool upwards, float sagFraction) =>
            Side(x, supports, upwards, sagFraction, null);

        /// <summary>The same with a sag fraction per span (index = span from the first support); null uses <paramref name="sagFraction"/> everywhere.</summary>
        public void Side(float x, IReadOnlyList<(float Along, float Altitude)> supports, bool upwards, float sagFraction, IReadOnlyList<float> spanSag)
        {
            for (var n = 0; n < supports.Count - 1; n++)
            {
                var k = upwards ? n : supports.Count - 2 - n;
                var (da, ca) = supports[k];
                var (db, cb) = supports[k + 1];
                var span = db - da;
                var sag = spanSag != null ? spanSag[k] : sagFraction;
                var pieces = math.max(1, (int)math.ceil(math.length(new float2(span, cb - ca)) * 1.02f / CableLoopPath.MaxSampleSpacing));
                for (var i = 0; i <= pieces; i++)
                {
                    var t = upwards ? (float)i / pieces : 1f - (float)i / pieces;
                    var altitude = ca + (cb - ca) * t - sag * 4f * span * t * (1f - t);
                    Add(new float2(x, da + span * t), altitude);
                }
            }
        }

        /// <summary>Half a bullwheel of <paramref name="radius"/> centred on the line at <paramref name="centreAlong"/>, from <paramref name="fromAngle"/> through π.</summary>
        public void HalfWheel(float centreAlong, float altitude, float radius, float fromAngle)
        {
            var pieces = math.max(CableLoopPath.WheelSegments, (int)math.ceil(math.PI * radius / CableLoopPath.MaxSampleSpacing));
            for (var i = 0; i <= pieces; i++)
            {
                var angle = fromAngle + math.PI * i / pieces;
                Add(new float2(radius * math.cos(angle), centreAlong + radius * math.sin(angle)), altitude);
            }
        }

        public void EndUpSide() => _upEnd = Length;

        public void EndTopWheel() => _topWheelEnd = Length;

        public void EndDownSide() => _downEnd = Length;

        public CableLoopPath Build() => new CableLoopPath(_points.ToArray(), _s.ToArray(), _upEnd, _topWheelEnd, _downEnd);

        /// <summary>
        /// The standard loop: up side at +radius through <paramref name="supports"/> (base wheel first, top wheel last),
        /// top wheel, down side at −radius, base wheel. Arc length 0 is where the up side leaves the base wheel.
        /// </summary>
        public static CableLoopPath Loop(in LineFrame frame, IReadOnlyList<(float Along, float Altitude)> supports, float radius, float sagFraction)
        {
            var builder = new CableLoopBuilder(frame);
            builder.Side(radius, supports, true, sagFraction);
            builder.EndUpSide();
            var top = supports[supports.Count - 1];
            builder.HalfWheel(top.Along, top.Altitude, radius, 0f);
            builder.EndTopWheel();
            builder.Side(-radius, supports, false, sagFraction);
            builder.EndDownSide();
            var bottom = supports[0];
            builder.HalfWheel(bottom.Along, bottom.Altitude, radius, math.PI);
            return builder.Build();
        }
    }

    /// <summary>
    /// A closed cable loop (chair design §2), shared by tow lifts and chairlifts: points at most 0.5 m apart with
    /// their arc lengths, the side boundaries, and <see cref="Evaluate"/> as a binary search and a lerp. The cable
    /// runs towards increasing arc length.
    /// </summary>
    public sealed class CableLoopPath
    {
        public const float MaxSampleSpacing = 0.5f;
        public const int WheelSegments = 32;

        private readonly float3[] _points;
        private readonly double[] _s;

        public CableLoopPath(float3[] points, double[] arcLengths, double upEnd, double topWheelEnd, double downEnd)
        {
            if (points == null || arcLengths == null || points.Length < 2 || points.Length != arcLengths.Length)
            {
                throw new ArgumentException("A loop needs at least two points with their arc lengths.");
            }

            _points = points;
            _s = arcLengths;
            UpEnd = upEnd;
            TopWheelEnd = topWheelEnd;
            DownEnd = downEnd;
            Length = arcLengths[arcLengths.Length - 1];
        }

        /// <summary>Total loop length (m); the last point is the first one again.</summary>
        public double Length { get; }

        /// <summary>Arc length where the up side meets the top wheel.</summary>
        public double UpEnd { get; }

        public double TopWheelEnd { get; }

        public double DownEnd { get; }

        public int SampleCount => _points.Length;

        public float3 SampleAt(int index) => _points[index];

        public double ArcLengthAt(int index) => _s[index];

        public CableSide SideAt(double s)
        {
            s = Wrap(s);
            return s < UpEnd ? CableSide.Up : s < TopWheelEnd ? CableSide.TopWheel : s < DownEnd ? CableSide.Down : CableSide.BaseWheel;
        }

        /// <summary>Position, tangent and side at arc length <paramref name="s"/>, wrapped onto the loop.</summary>
        public CablePoint Evaluate(double s)
        {
            s = Wrap(s);
            var i = Array.BinarySearch(_s, s);
            if (i < 0)
            {
                i = ~i - 1;
            }

            i = math.clamp(i, 0, _s.Length - 2);
            var a = _points[i];
            var b = _points[i + 1];
            var t = (float)((s - _s[i]) / math.max(_s[i + 1] - _s[i], 1e-9));
            return new CablePoint(math.lerp(a, b, t), math.normalizesafe(b - a), SideAt(s));
        }

        public double Wrap(double s)
        {
            s %= Length;
            return s < 0 ? s + Length : s;
        }

        /// <summary>The cable distance from <paramref name="from"/> forward to <paramref name="to"/>, in [0, Length).</summary>
        public double Ahead(double from, double to) => Wrap(to - from);
    }
}
