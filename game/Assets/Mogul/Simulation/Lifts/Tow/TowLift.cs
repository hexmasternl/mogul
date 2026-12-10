using System.Collections;
using Mogul.Simulation.Lifts.Cable;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Tow
{
    /// <summary>
    /// A built tow lift (design §5): the solved line, the cable loop, the carriers spread evenly over it, and the
    /// state the <see cref="TowLiftSystem"/> advances. All carriers move with the one cable, so a single offset
    /// gives every carrier's place: carrier i is at arc length offset + i × spacing.
    /// </summary>
    public sealed class TowLift
    {
        private BitArray _ridden;
        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the riders' saved carriers on load (game-play-real-time-motion design §4); the pose is saved as Ridden.")]
        private byte[] _riders;

        public TowLift(int id, TowLinePlan plan, LiftModifiers? modifiers = null)
        {
            Id = id;
            Plan = plan;
            Path = new TowCablePath(plan);
            Modifiers = modifiers ?? LiftModifiers.None;
            Ring = new CarrierRing(Path.Length, Modifiers.Spacing(plan.Type.NominalSpacing));
            _ridden = new BitArray(CarrierCount);
            _riders = new byte[CarrierCount];
            State = CableDrive.StartedAt(MaxSpeed);
        }

        /// <summary>The fitted upgrades' figures (game-play-lift-upgrades design §1).</summary>
        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the saved fitted upgrades (LiftUpgrades) when the lift is restored.")]
        public LiftModifiers Modifiers { get; private set; }

        /// <summary>The maximum line speed: the type's, raised by a Stronger drive.</summary>
        public float MaxSpeed => Modifiers.MaxSpeed(Type.MaxSpeed);

        /// <summary>
        /// Applies new upgrade figures (lift-upgrades "Upgrade effects on the lift"): the carriers are spread again at the
        /// new spacing (only while the lift is stopped and empty, as at the end of works) and the speed setting keeps its
        /// share of the range.
        /// </summary>
        public void ApplyModifiers(LiftModifiers modifiers)
        {
            var oldMax = MaxSpeed;
            Modifiers = modifiers;
            var ring = new CarrierRing(Path.Length, modifiers.Spacing(Type.NominalSpacing));
            if (ring.Count != Ring.Count)
            {
                _ridden = new BitArray(ring.Count);
                _riders = new byte[ring.Count];
            }

            Ring = ring;
            State.TargetSpeed = LiftModifiers.KeepShare(State.TargetSpeed, Type.MinSpeed, oldMax, MaxSpeed);
        }

        public int Id { get; }

        public TowLinePlan Plan { get; }

        public TowLiftType Type => Plan.Type;

        public TowCablePath Path { get; }

        /// <summary>The carriers spread over the loop (chair design §2).</summary>
        public CarrierRing Ring { get; private set; }

        public int CarrierCount => Ring.Count;

        /// <summary>Actual spacing: the loop divided evenly, never below the type's nominal spacing.</summary>
        public double CarrierSpacing => Ring.Spacing;

        /// <summary>The shared cable drive (chair design §2).</summary>
        public CableDrive State;

        /// <summary>The cable offset before the last step, for smooth drawing between steps.</summary>
        public double PreviousOffset { get; internal set; }

        public float Capacity => TowLiftFigures.Capacity(Type, State.TargetSpeed, (float)CarrierSpacing);

        public float RideTimeSeconds => TowLiftFigures.RideTimeSeconds(Plan.Length, State.TargetSpeed);

        /// <summary>Sets the line speed, clamped to [0.5 m/s, the type's maximum]; the cable eases towards it.</summary>
        public void SetTargetSpeed(float speed) => State.SetTargetSpeed(speed, MaxSpeed);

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

        /// <summary>
        /// Whether a carrier shows the ridden pose: it carries riders (game-play-real-time-motion), or a tool set the
        /// pose on request. Both clear at the top wheel.
        /// </summary>
        public bool IsRidden(int index) => _ridden[index] || _riders[index] > 0;

        /// <summary>The riders on carrier <paramref name="index"/> (0 up to the type's riders per carrier).</summary>
        public int RidersOn(int index) => _riders[index];

        /// <summary>
        /// Puts a carrier on the up side into the ridden pose (or back to empty). Returns false, and changes
        /// nothing, for a carrier that is not on the up side. A carrier with riders stays ridden either way.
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

        /// <summary>
        /// Sets how many riders a carrier holds. Refused (false, nothing changes) for more than the type's riders per
        /// carrier, or for riders on a carrier that is not on the up side; 0 is always accepted.
        /// </summary>
        public bool SetRiders(int index, int riders)
        {
            if (riders < 0 || riders > Type.RidersPerCarrier)
            {
                return false;
            }

            if (riders > 0 && CarrierSide(index) != TowCableSide.Up)
            {
                return false;
            }

            _riders[index] = (byte)riders;
            return true;
        }

        // --- carriers and riders (game-play-real-time-motion design §2) --------------------------------------------

        /// <summary>Where riders board: arc length 0, where the up side leaves the base wheel.</summary>
        public double LoadPoint => 0.0;

        /// <summary>Where riders get off: the end of the up side at the top wheel.</summary>
        public double UnloadPoint => Path.UpEnd;

        /// <summary>The cable distance moved in the last step.</summary>
        public double LastStepMoved => Path.Wrap(State.CableOffset - PreviousOffset);

        /// <summary>Adds the carriers that crossed the loading point in the last step, in crossing order.</summary>
        public void CarriersCrossingLoad(System.Collections.Generic.List<int> into) => Ring.Crossing(PreviousOffset, LastStepMoved, LoadPoint, into);

        /// <summary>Whether carrier <paramref name="index"/> reached the unloading point in the last step.</summary>
        public bool PassedUnloading(int index) => Ring.Reached(index, PreviousOffset, LastStepMoved, UnloadPoint);

        public int FreePlaces(int index) => Type.RidersPerCarrier - _riders[index];

        /// <summary>Bullwheel rotation: the cable distance moved divided by the radius, wrapped to [0, 2π).</summary>
        public double WheelAngleRadians => Wrap2Pi(State.CableOffset / Path.Radius);

        public double WheelAngleRadiansAt(float alpha) => Wrap2Pi(InterpolatedOffset(alpha) / Path.Radius);

        /// <summary>Bullwheel turns per minute at the current cable speed.</summary>
        public float WheelRpm => State.Speed / (2f * math.PI * Path.Radius) * 60f;

        /// <summary>The carrier reached the top wheel: its riders got off and it shows the empty pose.</summary>
        internal void ClearRidden(int index)
        {
            _ridden[index] = false;
            _riders[index] = 0;
        }

        /// <summary>Sets a carrier's ridden flag as a save recorded it, without the up-side check.</summary>
        internal void RestoreRidden(int index, bool ridden) => _ridden[index] = ridden;

        private static double Wrap2Pi(double angle)
        {
            const double twoPi = 2.0 * math.PI_DBL;
            angle %= twoPi;
            return angle < 0 ? angle + twoPi : angle;
        }
    }
}
