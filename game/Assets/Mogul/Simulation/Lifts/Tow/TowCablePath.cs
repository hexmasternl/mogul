using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Tow
{
    /// <summary>Which part of the loop a point on the cable is on.</summary>
    public enum TowCableSide : byte
    {
        Up,
        TopWheel,
        Down,
        BaseWheel,
    }

    /// <summary>A point on the cable: world position (map X, altitude, map Z), unit tangent in the running direction, and side.</summary>
    public readonly struct TowCablePoint
    {
        public TowCablePoint(float3 position, float3 tangent, TowCableSide side)
        {
            Position = position;
            Tangent = tangent;
            Side = side;
        }

        public float3 Position { get; }

        public float3 Tangent { get; }

        public TowCableSide Side { get; }
    }

    /// <summary>
    /// The closed cable loop of a tow lift (design §4): up the right side (+gauge/2) through every pole's up sheave,
    /// half round the top bullwheel, down the left side through the down sheaves, and half round the base
    /// bullwheel. Spans sag as in the plan. Arc length s = 0 is where the up side leaves the base wheel; the
    /// cable runs towards increasing s. Stored as points at most 0.5 m apart with their arc lengths, so
    /// <see cref="Evaluate"/> is a binary search and a lerp.
    /// </summary>
    public sealed class TowCablePath
    {
        public const float MaxSampleSpacing = 0.5f;
        public const int WheelSegments = 32;

        private readonly float3[] _points;
        private readonly double[] _s;

        public TowCablePath(TowLinePlan plan)
        {
            Plan = plan;
            Radius = plan.Type.Gauge * 0.5f;
            var frame = plan.Frame;
            var supports = plan.Supports();
            var points = new List<float3>();
            var s = new List<double>();

            void Add(float2 local, float altitude)
            {
                var map = frame.ToMap(local);
                var p = new float3(map.x, altitude, map.y);
                if (points.Count > 0)
                {
                    var step = math.distance(points[points.Count - 1], p);
                    if (step < 1e-6f)
                    {
                        return;
                    }

                    s.Add(s[s.Count - 1] + step);
                }
                else
                {
                    s.Add(0.0);
                }

                points.Add(p);
            }

            void Side(float x, bool upwards)
            {
                for (var n = 0; n < supports.Length - 1; n++)
                {
                    var k = upwards ? n : supports.Length - 2 - n;
                    var (da, ca) = supports[k];
                    var (db, cb) = supports[k + 1];
                    var span = db - da;
                    var pieces = math.max(1, (int)math.ceil(math.length(new float2(span, cb - ca)) * 1.02f / MaxSampleSpacing)); // sag makes the arc a little longer than the chord
                    for (var i = 0; i <= pieces; i++)
                    {
                        var t = upwards ? (float)i / pieces : 1f - (float)i / pieces;
                        var altitude = ca + (cb - ca) * t - TowLineSolver.SagFraction * 4f * span * t * (1f - t);
                        Add(new float2(x, da + span * t), altitude);
                    }
                }
            }

            void Wheel(float centreAlong, float altitude, float fromAngle)
            {
                var pieces = math.max(WheelSegments, (int)math.ceil(math.PI * Radius / MaxSampleSpacing));
                for (var i = 0; i <= pieces; i++)
                {
                    var angle = fromAngle + math.PI * i / pieces;
                    Add(new float2(Radius * math.cos(angle), centreAlong + Radius * math.sin(angle)), altitude);
                }
            }

            Side(Radius, true);
            UpEnd = s[s.Count - 1];
            Wheel(plan.HorizontalLength, plan.TopWheel.y, 0f);
            TopWheelEnd = s[s.Count - 1];
            Side(-Radius, false);
            DownEnd = s[s.Count - 1];
            Wheel(0f, plan.BaseWheel.y, math.PI);
            Length = s[s.Count - 1];

            _points = points.ToArray();
            _s = s.ToArray();
        }

        public TowLinePlan Plan { get; }

        /// <summary>Bullwheel radius (half the gauge).</summary>
        public float Radius { get; }

        /// <summary>Total loop length (m).</summary>
        public double Length { get; }

        /// <summary>Arc length where the up side meets the top wheel.</summary>
        public double UpEnd { get; }

        public double TopWheelEnd { get; }

        public double DownEnd { get; }

        public int SampleCount => _points.Length;

        public float3 SampleAt(int index) => _points[index];

        public double ArcLengthAt(int index) => _s[index];

        /// <summary>The side of the loop at arc length <paramref name="s"/> (wrapped).</summary>
        public TowCableSide SideAt(double s)
        {
            s = Wrap(s);
            return s < UpEnd ? TowCableSide.Up : s < TopWheelEnd ? TowCableSide.TopWheel : s < DownEnd ? TowCableSide.Down : TowCableSide.BaseWheel;
        }

        /// <summary>Position, tangent and side at arc length <paramref name="s"/>, wrapped onto the loop.</summary>
        public TowCablePoint Evaluate(double s)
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
            var tangent = math.normalizesafe(b - a);
            return new TowCablePoint(math.lerp(a, b, t), tangent, SideAt(s));
        }

        public double Wrap(double s)
        {
            s %= Length;
            return s < 0 ? s + Length : s;
        }
    }
}
