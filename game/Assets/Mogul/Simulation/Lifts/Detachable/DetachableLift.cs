using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Detachable
{
    /// <summary>
    /// A built detachable chairlift (design §4): its line, cable path and station track, the chairs spread evenly over
    /// the loop in virtual coordinates (so evenly on the cable, closer in the slow zones), riders and cover wishes per
    /// chair, whether covers are fitted, and the cable drive. Chair i is at u = offset + i × spacing; its place on the
    /// loop is the track's x(u), so chairs can never overtake.
    /// </summary>
    public sealed partial class DetachableLift : ISpeedControlledLift
    {
        /// <summary>The maximum line speed: the type's, raised by a Stronger drive.</summary>
        public float MaxSpeed => Modifiers.MaxSpeed(Type.MaxSpeed);

        public float TargetSpeed => State.TargetSpeed;

        private byte[] _riders;
        private bool[] _wantsCover;

        public DetachableLift(int id, DetachableCablePath path, LiftModifiers? modifiers = null)
        {
            Id = id;
            Path = path;
            Modifiers = modifiers ?? LiftModifiers.None;
            Track = new DetachableTrack(path.Loop, path.Type.StationSpeedFactor);
            Ring = new CarrierRing(Track.VirtualLength, Modifiers.Spacing(path.Type.NominalSpacing));
            _riders = new byte[Ring.Count];
            _wantsCover = new bool[Ring.Count];
            State = CableDrive.StartedAt(MaxSpeed);
            if (Modifiers.Covers)
            {
                HasCovers = true;
            }
        }

        /// <summary>The fitted upgrades' figures (game-play-lift-upgrades design §1).</summary>
        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the saved fitted upgrades (LiftUpgrades) when the lift is restored.")]
        public LiftModifiers Modifiers { get; private set; }

        /// <summary>
        /// Applies new upgrade figures while the lift is stopped and empty (see <c>TowLift.ApplyModifiers</c>); Weather
        /// covers are fitted through <see cref="SetCovers"/>.
        /// </summary>
        public void ApplyModifiers(LiftModifiers modifiers)
        {
            var oldMax = MaxSpeed;
            Modifiers = modifiers;
            var ring = new CarrierRing(Track.VirtualLength, modifiers.Spacing(Type.NominalSpacing));
            if (ring.Count != Ring.Count)
            {
                _riders = new byte[ring.Count];
                _wantsCover = new bool[ring.Count];
            }

            Ring = ring;
            State.TargetSpeed = LiftModifiers.KeepShare(State.TargetSpeed, Type.MinSpeed, oldMax, MaxSpeed);
            if (modifiers.Covers && !HasCovers)
            {
                SetCovers(true);
            }
        }

        public int Id { get; }

        public DetachableCablePath Path { get; }

        public DetachableLiftLine Line => Path.Line;

        public DetachableLiftType Type => Path.Type;

        public CableLoopPath Loop => Path.Loop;

        public DetachableTrack Track { get; }

        public CarrierRing Ring { get; private set; }

        public int ChairCount => Ring.Count;

        /// <summary>Chair spacing on the cable: the virtual loop divided evenly.</summary>
        public double ChairSpacing => Ring.Spacing;

        /// <summary>The cable drive (design §4): the offset is in virtual coordinates and moves at the line speed.</summary>
        public CableDrive State;

        /// <summary>The offset before the last step, for smooth drawing between steps.</summary>
        public double PreviousOffset { get; internal set; }

        /// <summary>Cable travelled, wrapped to one bullwheel turn (m); drives the wheel angle.</summary>
        public double CableTravel { get; internal set; }

        public double PreviousCableTravel { get; internal set; }

        /// <summary>Sets the line speed, clamped to [1.0 m/s, the type's maximum]; the cable eases towards it.</summary>
        public void SetTargetSpeed(float speed) => State.SetTargetSpeed(math.max(speed, Type.MinSpeed), MaxSpeed);

        public void Start() => State.Running = true;

        public void Stop() => State.Running = false;

        public double ChairU(int index) => Ring.PositionOf(index, State.CableOffset);

        public double ChairU(int index, float alpha) => Ring.PositionOf(index, InterpolatedOffset(alpha));

        /// <summary>Where chair <paramref name="index"/> is on the loop (arc length).</summary>
        public double ChairX(int index) => Track.XOf(ChairU(index));

        public double ChairX(int index, float alpha) => Track.XOf(ChairU(index, alpha));

        /// <summary>The offset between the previous and the current step, following the loop across the wrap.</summary>
        public double InterpolatedOffset(float alpha)
        {
            var moved = Track.WrapU(State.CableOffset - PreviousOffset);
            return Track.WrapU(PreviousOffset + moved * alpha);
        }

        /// <summary>The chair's own speed along its path: the line speed times the track's factor where it is.</summary>
        public float ChairSpeed(int index) => State.Speed * Track.FactorAt(ChairX(index));

        public CableSide ChairSide(int index) => Loop.SideAt(ChairX(index));

        /// <summary>Whether the chairs have weather covers (a player choice; see <c>SetCovers</c>).</summary>
        public bool HasCovers { get; private set; }

        public int RidersOn(int index) => _riders[index];

        public bool WantsCover(int index) => _wantsCover[index];

        /// <summary>Whether a chair at <paramref name="x"/> is between the load line and the unloading point.</summary>
        public bool IsLoadedStretch(double x) => x >= Track.LoadLineX && x < Track.UnloadX;

        /// <summary>
        /// Sets how many places of a chair are taken and whether they want the cover. Refused (false, nothing changes)
        /// off the up side between the load line and the unloading point, or for more riders than seats; 0 is always accepted.
        /// </summary>
        public bool SetRiders(int index, int riders, bool wantsCover = true)
        {
            if (riders < 0 || riders > Type.Seats)
            {
                return false;
            }

            if (riders > 0 && !IsLoadedStretch(ChairX(index)))
            {
                return false;
            }

            _riders[index] = (byte)riders;
            _wantsCover[index] = riders > 0 && wantsCover;
            return true;
        }

        internal void ClearRiders(int index)
        {
            _riders[index] = 0;
            _wantsCover[index] = false;
        }

        /// <summary>The riders per chair, for a save.</summary>
        internal System.ReadOnlySpan<byte> RiderBytes => _riders;

        /// <summary>Puts the riders and their cover wishes back as a save recorded them.</summary>
        internal void RestoreRiders(byte[] riders, System.Func<int, bool> wantsCover)
        {
            if (riders == null || riders.Length != _riders.Length)
            {
                throw new System.ArgumentException($"Expected {_riders.Length} chairs, the save has {riders?.Length ?? 0}.", nameof(riders));
            }

            for (var i = 0; i < riders.Length; i++)
            {
                _riders[i] = riders[i];
                _wantsCover[i] = riders[i] > 0 && wantsCover(i);
            }
        }

        // --- carriers and riders (game-play-real-time-motion design §2) --------------------------------------------

        /// <summary>The virtual distance moved in the last step.</summary>
        public double LastStepMoved => Track.WrapU(State.CableOffset - PreviousOffset);

        /// <summary>Adds the chairs that crossed the load line in the terminal in the last step, in crossing order.</summary>
        public void ChairsCrossingLoad(List<int> into) => Ring.Crossing(PreviousOffset, LastStepMoved, Track.LoadLineU, into);

        /// <summary>Whether chair <paramref name="index"/> reached the unloading point in the last step.</summary>
        public bool PassedUnloading(int index) => Ring.Reached(index, PreviousOffset, LastStepMoved, Track.UnloadU);

        public int FreePlaces(int index) => Type.Seats - _riders[index];

        /// <summary>Bullwheel rotation: the cable travelled divided by the radius, in [0, 2π).</summary>
        public double WheelAngleRadians => CableTravel / Path.Radius;

        public double WheelAngleRadiansAt(float alpha)
        {
            var turn = 2.0 * math.PI_DBL * Path.Radius;
            var moved = CableTravel - PreviousCableTravel;
            if (moved < 0)
            {
                moved += turn;
            }

            var travel = PreviousCableTravel + moved * alpha;
            return (travel >= turn ? travel - turn : travel) / Path.Radius;
        }

        /// <summary>Bullwheel turns per minute at the current cable speed.</summary>
        public float WheelRpm => State.Speed / (2f * math.PI * Path.Radius) * 60f;

        public DetachableLineFigures Figures => new DetachableLineFigures(this, State.TargetSpeed);

        /// <summary>People per hour at the set speed with the actual spacing.</summary>
        public float Capacity => DetachableLiftFigures.Capacity(Type, State.TargetSpeed, (float)ChairSpacing);
    }

    /// <summary>
    /// Advances detachable lifts by one fixed simulation step (design §4): the drive eases the speed by at most
    /// 0.5 m/s², chairs reaching the unloading point drop their riders, and the virtual offset and the cable move by
    /// speed × dt. Every chair, on the cable and in the stations, follows from the one offset.
    /// </summary>
    public static class DetachableLiftSystem
    {
        public static void Step(IReadOnlyList<DetachableLift> lifts, float dt)
        {
            for (var i = 0; i < lifts.Count; i++)
            {
                Step(lifts[i], dt);
            }
        }

        public static void Step(DetachableLift lift, float dt)
        {
            ref var state = ref lift.State;
            var moved = state.StepSpeed(dt);
            lift.PreviousOffset = state.CableOffset;
            lift.PreviousCableTravel = lift.CableTravel;
            if (moved <= 0.0)
            {
                return;
            }

            var track = lift.Track;
            var unload = track.UnloadU;
            for (var i = 0; i < lift.ChairCount; i++)
            {
                if (lift.RidersOn(i) > 0 && track.WrapU(unload - lift.ChairU(i)) <= moved)
                {
                    lift.ClearRiders(i);
                }
            }

            state.CableOffset = track.WrapU(state.CableOffset + moved);
            var turn = 2.0 * math.PI_DBL * lift.Path.Radius;
            var travel = lift.CableTravel + moved;
            lift.CableTravel = travel - math.floor(travel / turn) * turn;
        }
    }
}
