using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Chair
{
    /// <summary>
    /// A built fixed-grip chairlift (design §4): its line and cable path, the chairs spread evenly over the loop,
    /// riders per chair and the cable drive the <see cref="ChairLiftSystem"/> advances. All chairs ride the one
    /// cable, so a single offset gives every chair's place: chair i is at offset + i × spacing.
    /// </summary>
    public sealed class ChairLift
    {
        /// <summary>The bar goes down this far past the load line (m).</summary>
        public const float BarDownAfterLoad = 10f;

        /// <summary>The bar goes up this far before the unloading point (m).</summary>
        public const float BarUpBeforeUnload = 30f;

        private byte[] _riders;

        public ChairLift(int id, ChairCablePath path, LiftModifiers? modifiers = null)
        {
            Id = id;
            Path = path;
            Modifiers = modifiers ?? LiftModifiers.None;
            Ring = new CarrierRing(path.Loop.Length, Modifiers.Spacing(path.Type.NominalSpacing));
            _riders = new byte[Ring.Count];
            State = CableDrive.StartedAt(MaxSpeed);
        }

        /// <summary>The fitted upgrades' figures (game-play-lift-upgrades design §1).</summary>
        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the saved fitted upgrades (LiftUpgrades) when the lift is restored.")]
        public LiftModifiers Modifiers { get; private set; }

        /// <summary>The maximum line speed: the type's, raised by a Stronger drive.</summary>
        public float MaxSpeed => Modifiers.MaxSpeed(Type.MaxSpeed);

        /// <summary>Applies new upgrade figures while the lift is stopped and empty (see <c>TowLift.ApplyModifiers</c>).</summary>
        public void ApplyModifiers(LiftModifiers modifiers)
        {
            var oldMax = MaxSpeed;
            Modifiers = modifiers;
            var ring = new CarrierRing(Path.Loop.Length, modifiers.Spacing(Type.NominalSpacing));
            if (ring.Count != Ring.Count)
            {
                _riders = new byte[ring.Count];
            }

            Ring = ring;
            State.TargetSpeed = LiftModifiers.KeepShare(State.TargetSpeed, CableDrive.MinSpeed, oldMax, MaxSpeed);
        }

        public int Id { get; }

        public ChairCablePath Path { get; }

        public ChairLiftLine Line => Path.Line;

        public ChairLiftType Type => Path.Type;

        public CableLoopPath Loop => Path.Loop;

        public CarrierRing Ring { get; private set; }

        public int ChairCount => Ring.Count;

        /// <summary>Actual chair spacing: the loop divided evenly.</summary>
        public double ChairSpacing => Ring.Spacing;

        /// <summary>The cable drive; the state of a running chairlift (design §4).</summary>
        public CableDrive State;

        /// <summary>The cable offset before the last step, for smooth drawing between steps.</summary>
        public double PreviousOffset { get; internal set; }

        public ChairLineFigures Figures => new ChairLineFigures(Path, State.TargetSpeed);

        public float Capacity => ChairLiftFigures.Capacity(Type, State.TargetSpeed, (float)ChairSpacing);

        public float RideTimeSeconds => Figures.RideTimeSeconds;

        /// <summary>Sets the line speed, clamped to [0.5 m/s, the type's maximum]; the cable eases towards it.</summary>
        public void SetTargetSpeed(float speed) => State.SetTargetSpeed(speed, MaxSpeed);

        public void Start() => State.Running = true;

        public void Stop() => State.Running = false;

        public double ChairArcLength(int index) => Ring.PositionOf(index, State.CableOffset);

        /// <summary>Arc length of a chair between the previous and the current step (alpha 0..1).</summary>
        public double ChairArcLength(int index, float alpha) => Ring.PositionOf(index, InterpolatedOffset(alpha));

        /// <summary>The cable offset between the previous and the current step, following the cable across the wrap.</summary>
        public double InterpolatedOffset(float alpha)
        {
            var moved = Loop.Wrap(State.CableOffset - PreviousOffset);
            return Loop.Wrap(PreviousOffset + moved * alpha);
        }

        public CableSide ChairSide(int index) => Loop.SideAt(ChairArcLength(index));

        public int RidersOn(int index) => _riders[index];

        /// <summary>Whether a chair at arc length <paramref name="s"/> is between the load line and the unloading point.</summary>
        public bool IsLoadedStretch(double s) => s >= Path.LoadLine && s < Path.UnloadPoint;

        /// <summary>
        /// Sets how many places of a chair are taken. Refused (false, nothing changes) for a chair that is not on the
        /// up side between the load line and the unloading point, or for more riders than seats; 0 is always accepted.
        /// </summary>
        public bool SetRiders(int index, int riders)
        {
            if (riders < 0 || riders > Type.Seats)
            {
                return false;
            }

            if (riders > 0 && !IsLoadedStretch(ChairArcLength(index)))
            {
                return false;
            }

            _riders[index] = (byte)riders;
            return true;
        }

        /// <summary>The restraint bar pose (derived): down with riders from load + 10 m to unload − 30 m, else up.</summary>
        public bool IsBarDown(int index) => IsBarDown(index, ChairArcLength(index));

        public bool IsBarDown(int index, double arcLength) =>
            _riders[index] > 0 && arcLength >= Path.LoadLine + BarDownAfterLoad && arcLength < Path.UnloadPoint - BarUpBeforeUnload;

        // --- carriers and riders (game-play-real-time-motion design §2) --------------------------------------------

        /// <summary>The cable distance moved in the last step.</summary>
        public double LastStepMoved => Loop.Wrap(State.CableOffset - PreviousOffset);

        /// <summary>Adds the chairs that crossed the load line in the last step, in crossing order.</summary>
        public void ChairsCrossingLoad(List<int> into) => Ring.Crossing(PreviousOffset, LastStepMoved, Path.LoadLine, into);

        /// <summary>Whether chair <paramref name="index"/> reached the unloading point in the last step.</summary>
        public bool PassedUnloading(int index) => Ring.Reached(index, PreviousOffset, LastStepMoved, Path.UnloadPoint);

        public int FreePlaces(int index) => Type.Seats - _riders[index];

        /// <summary>Bullwheel rotation: the cable distance moved divided by the radius, wrapped to [0, 2π).</summary>
        public double WheelAngleRadians => Wrap2Pi(State.CableOffset / Path.Radius);

        public double WheelAngleRadiansAt(float alpha) => Wrap2Pi(InterpolatedOffset(alpha) / Path.Radius);

        /// <summary>Bullwheel turns per minute at the current cable speed.</summary>
        public float WheelRpm => State.Speed / (2f * math.PI * Path.Radius) * 60f;

        internal void ClearRiders(int index) => _riders[index] = 0;

        /// <summary>The riders per chair, for a save.</summary>
        internal System.ReadOnlySpan<byte> RiderBytes => _riders;

        /// <summary>Puts the riders back as a save recorded them (one byte per chair).</summary>
        internal void RestoreRiders(byte[] riders)
        {
            if (riders == null || riders.Length != _riders.Length)
            {
                throw new System.ArgumentException($"Expected {_riders.Length} chairs, the save has {riders?.Length ?? 0}.", nameof(riders));
            }

            System.Array.Copy(riders, _riders, riders.Length);
        }

        private static double Wrap2Pi(double angle)
        {
            const double twoPi = 2.0 * math.PI_DBL;
            angle %= twoPi;
            return angle < 0 ? angle + twoPi : angle;
        }
    }

    /// <summary>
    /// Advances chairlifts by one fixed simulation step (design §4): the drive eases the speed by at most 0.5 m/s²,
    /// chairs that reach the unloading point in this step drop their riders, and the cable moves by speed × dt.
    /// </summary>
    public static class ChairLiftSystem
    {
        public static void Step(IReadOnlyList<ChairLift> lifts, float dt)
        {
            for (var i = 0; i < lifts.Count; i++)
            {
                Step(lifts[i], dt);
            }
        }

        public static void Step(ChairLift lift, float dt)
        {
            ref var state = ref lift.State;
            var moved = state.StepSpeed(dt);
            lift.PreviousOffset = state.CableOffset;
            if (moved <= 0.0)
            {
                return;
            }

            var loop = lift.Loop;
            var unload = lift.Path.UnloadPoint;
            for (var i = 0; i < lift.ChairCount; i++)
            {
                if (lift.RidersOn(i) > 0 && loop.Ahead(lift.ChairArcLength(i), unload) <= moved)
                {
                    lift.ClearRiders(i);
                }
            }

            state.CableOffset = loop.Wrap(state.CableOffset + moved);
        }
    }
}
