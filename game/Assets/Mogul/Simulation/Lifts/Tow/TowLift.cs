using System.Collections;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Tow
{
    /// <summary>What changes every step on a running tow lift (design §5).</summary>
    public struct TowLiftState
    {
        /// <summary>How far the cable has moved round the loop, wrapped to [0, loop length) (m).</summary>
        public double CableOffset;

        /// <summary>Current cable speed (m/s, never negative).</summary>
        public float Speed;

        /// <summary>The line speed setting, [0.5 m/s, type maximum].</summary>
        public float TargetSpeed;

        /// <summary>Whether the lift is switched on; a stopped lift slows to 0.</summary>
        public bool Running;
    }

    /// <summary>
    /// A built tow lift (design §5): the solved line, the cable loop, the carriers spread evenly over it, and the
    /// state the <see cref="TowLiftSystem"/> advances. All carriers move with the one cable, so a single offset
    /// gives every carrier's place: carrier i is at arc length offset + i × spacing.
    /// </summary>
    public sealed class TowLift
    {
        private readonly BitArray _ridden;

        public TowLift(int id, TowLinePlan plan)
        {
            Id = id;
            Plan = plan;
            Path = new TowCablePath(plan);
            CarrierCount = math.max(1, (int)math.floor(Path.Length / plan.Type.NominalSpacing));
            CarrierSpacing = Path.Length / CarrierCount;
            _ridden = new BitArray(CarrierCount);
            State = new TowLiftState { Running = true, TargetSpeed = plan.Type.MaxSpeed };
        }

        public int Id { get; }

        public TowLinePlan Plan { get; }

        public TowLiftType Type => Plan.Type;

        public TowCablePath Path { get; }

        public int CarrierCount { get; }

        /// <summary>Actual spacing: the loop divided evenly, never below the type's nominal spacing.</summary>
        public double CarrierSpacing { get; }

        public TowLiftState State;

        /// <summary>The cable offset before the last step, for smooth drawing between steps.</summary>
        public double PreviousOffset { get; internal set; }

        public float Capacity => TowLiftFigures.Capacity(Type, State.TargetSpeed, (float)CarrierSpacing);

        public float RideTimeSeconds => TowLiftFigures.RideTimeSeconds(Plan.Length, State.TargetSpeed);

        /// <summary>Sets the line speed, clamped to [0.5 m/s, the type's maximum]; the cable eases towards it.</summary>
        public void SetTargetSpeed(float speed) => State.TargetSpeed = math.clamp(speed, Type.MinSpeed, Type.MaxSpeed);

        public void Start() => State.Running = true;

        public void Stop() => State.Running = false;

        /// <summary>Arc length of carrier <paramref name="index"/> on the loop.</summary>
        public double CarrierArcLength(int index) => Path.Wrap(State.CableOffset + index * CarrierSpacing);

        /// <summary>Arc length of a carrier between the previous and the current step (alpha 0..1).</summary>
        public double CarrierArcLength(int index, float alpha) => Path.Wrap(InterpolatedOffset(alpha) + index * CarrierSpacing);

        /// <summary>The cable offset between the previous and the current step, following the cable across the wrap.</summary>
        public double InterpolatedOffset(float alpha)
        {
            var moved = Path.Wrap(State.CableOffset - PreviousOffset);
            return Path.Wrap(PreviousOffset + moved * alpha);
        }

        public TowCableSide CarrierSide(int index) => Path.SideAt(CarrierArcLength(index));

        public bool IsRidden(int index) => _ridden[index];

        /// <summary>
        /// Puts a carrier on the up side into the ridden pose (or back to empty). Returns false, and changes
        /// nothing, for a carrier that is not on the up side.
        /// </summary>
        public bool SetRidden(int index, bool ridden)
        {
            if (ridden && CarrierSide(index) != TowCableSide.Up)
            {
                return false;
            }

            _ridden[index] = ridden;
            return true;
        }

        /// <summary>Bullwheel rotation: the cable distance moved divided by the radius, wrapped to [0, 2π).</summary>
        public double WheelAngleRadians => Wrap2Pi(State.CableOffset / Path.Radius);

        public double WheelAngleRadiansAt(float alpha) => Wrap2Pi(InterpolatedOffset(alpha) / Path.Radius);

        /// <summary>Bullwheel turns per minute at the current cable speed.</summary>
        public float WheelRpm => State.Speed / (2f * math.PI * Path.Radius) * 60f;

        internal void ClearRidden(int index) => _ridden[index] = false;

        private static double Wrap2Pi(double angle)
        {
            const double twoPi = 2.0 * math.PI_DBL;
            angle %= twoPi;
            return angle < 0 ? angle + twoPi : angle;
        }
    }
}
