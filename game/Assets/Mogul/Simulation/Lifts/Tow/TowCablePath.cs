using Mogul.Simulation.Lifts.Cable;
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
        public const float MaxSampleSpacing = CableLoopPath.MaxSampleSpacing;
        public const int WheelSegments = CableLoopPath.WheelSegments;

        public TowCablePath(TowLinePlan plan)
        {
            Plan = plan;
            Radius = plan.Type.Gauge * 0.5f;
            Loop = CableLoopBuilder.Loop(plan.Frame, plan.Supports(), Radius, TowLineSolver.SagFraction);
        }

        public TowLinePlan Plan { get; }

        /// <summary>The shared cable loop (chair design §2) this path wraps.</summary>
        public CableLoopPath Loop { get; }

        /// <summary>Bullwheel radius (half the gauge).</summary>
        public float Radius { get; }

        /// <summary>Total loop length (m).</summary>
        public double Length => Loop.Length;

        /// <summary>Arc length where the up side meets the top wheel.</summary>
        public double UpEnd => Loop.UpEnd;

        public double TopWheelEnd => Loop.TopWheelEnd;

        public double DownEnd => Loop.DownEnd;

        public int SampleCount => Loop.SampleCount;

        public float3 SampleAt(int index) => Loop.SampleAt(index);

        public double ArcLengthAt(int index) => Loop.ArcLengthAt(index);

        /// <summary>The side of the loop at arc length <paramref name="s"/> (wrapped).</summary>
        public TowCableSide SideAt(double s) => (TowCableSide)Loop.SideAt(s);

        /// <summary>Position, tangent and side at arc length <paramref name="s"/>, wrapped onto the loop.</summary>
        public TowCablePoint Evaluate(double s)
        {
            var p = Loop.Evaluate(s);
            return new TowCablePoint(p.Position, p.Tangent, (TowCableSide)p.Side);
        }

        public double Wrap(double s) => Loop.Wrap(s);
    }
}
