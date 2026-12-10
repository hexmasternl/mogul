using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Detachable;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Gondola
{
    /// <summary>A cabin's sliding doors: closed on the cable, open in the station slow zones.</summary>
    public enum GondolaDoorPose : byte
    {
        Closed,
        Open,
    }

    /// <summary>The six cabin colours (gondola-operation "Cabin colour setting"), palette rows of the shared atlas.</summary>
    public static class GondolaCabinColours
    {
        public const int Count = 6;

        public static readonly string[] Names = { "Red", "Blue", "Green", "Yellow", "White", "Graphite" };

        /// <summary>sRGB colours of the six cabin bodies: the palette swatches the cabin body is drawn with (signal-red, rental-blue, cabin-green, lift-yellow, snow, graphite), for the panel swatches.</summary>
        public static readonly float3[] Rgb =
        {
            new float3(0.824f, 0.165f, 0.118f),
            new float3(0.118f, 0.471f, 0.784f),
            new float3(0.161f, 0.498f, 0.278f),
            new float3(0.910f, 0.706f, 0.133f),
            new float3(1f, 1f, 1f),
            new float3(0.220f, 0.231f, 0.251f),
        };
    }

    /// <summary>
    /// A built gondola (gondola design §2–3, specs/gondola-operation): its line, cable path and station track through
    /// two or three stations, cabins spread evenly over the loop in virtual coordinates, the cable drive, the cabin
    /// colour and a shared swing of the cabins on the cable. Cabin i is at u = offset + i × spacing; its place on the
    /// loop is the track's x(u), so cabins never overtake, touch or stop on their own.
    /// </summary>
    public sealed partial class GondolaLift : ISpeedControlledLift
    {
        /// <summary>The maximum line speed: the type's, raised by a Stronger drive.</summary>
        public float MaxSpeed => Modifiers.MaxSpeed(Type.MaxSpeed);

        /// <summary>The fitted upgrades' figures (game-play-lift-upgrades design §1).</summary>
        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the saved fitted upgrades (LiftUpgrades) when the lift is restored.")]
        public LiftModifiers Modifiers { get; private set; }

        /// <summary>Applies new upgrade figures while the gondola is stopped and empty (see <c>TowLift.ApplyModifiers</c>).</summary>
        public void ApplyModifiers(LiftModifiers modifiers)
        {
            var oldMax = MaxSpeed;
            Modifiers = modifiers;
            var ring = new CarrierRing(Track.VirtualLength, modifiers.Spacing(Type.NominalSpacing));
            var recount = ring.Count != Ring.Count;
            Ring = ring;
            if (recount)
            {
                InitRiders();
            }

            State.TargetSpeed = LiftModifiers.KeepShare(State.TargetSpeed, Type.MinSpeed, oldMax, MaxSpeed);
        }

        public float TargetSpeed => State.TargetSpeed;

        /// <summary>Most a cabin on the cable swings along the line (radians).</summary>
        public static readonly float MaxSwing = math.radians(8f);

        /// <summary>Grip to cabin centre of mass, the pendulum length (m).</summary>
        public const float SwingLength = 3.0f;

        /// <summary>Swing damping (1/s): settles well within 10 s.</summary>
        public const float SwingDamping = 1.2f;

        public GondolaLift(int id, GondolaCablePath path, LiftModifiers? modifiers = null)
        {
            Id = id;
            Path = path;
            Modifiers = modifiers ?? LiftModifiers.None;
            Track = new DetachableTrack(path.Loop, path.TrackStations, path.Type.StationSpeedFactor, GondolaTrackLayout.RampLength);
            Ring = new CarrierRing(Track.VirtualLength, Modifiers.Spacing(path.Type.NominalSpacing));
            State = CableDrive.StartedAt(MaxSpeed);
            InitRiders();
        }

        public int Id { get; }

        public GondolaCablePath Path { get; }

        public GondolaLiftLine Line => Path.Line;

        public GondolaLiftType Type => Path.Type;

        public CableLoopPath Loop => Path.Loop;

        public DetachableTrack Track { get; }

        public CarrierRing Ring { get; private set; }

        public int CabinCount => Ring.Count;

        /// <summary>Cabin spacing on the cable: the virtual loop divided evenly.</summary>
        public double CabinSpacing => Ring.Spacing;

        public int StationCount => Line.StationCount;

        /// <summary>The station footprints and corridor it occupies, as built (other lifts keep clear of them).</summary>
        public IReadOnlyList<OrientedRect> Occupied { get; internal set; } = System.Array.Empty<OrientedRect>();

        public bool HasMidStation => Line.HasMidStation;

        /// <summary>The cable drive: the offset is in virtual coordinates and moves at the line speed.</summary>
        public CableDrive State;

        public double PreviousOffset { get; internal set; }

        /// <summary>Cable travelled, wrapped to one bullwheel turn (m); drives the wheel angle.</summary>
        public double CableTravel { get; internal set; }

        public double PreviousCableTravel { get; internal set; }

        /// <summary>Index into <see cref="GondolaCabinColours"/>; every cabin shows it.</summary>
        public int CabinColour { get; private set; }

        /// <summary>Changes the colour of every cabin at once, also while running; out-of-range indices are refused.</summary>
        public bool SetCabinColour(int colour)
        {
            if (colour < 0 || colour >= GondolaCabinColours.Count)
            {
                return false;
            }

            CabinColour = colour;
            return true;
        }

        /// <summary>Swing angle of a cabin on the cable (radians, positive forward), shared by every cabin on the cable.</summary>
        public float SwingTheta { get; internal set; }

        public float SwingOmega { get; internal set; }

        /// <summary>Sets the line speed, clamped to [1.0 m/s, 6.0 m/s]; the cable eases towards it at 0.5 m/s².</summary>
        public void SetTargetSpeed(float speed) => State.SetTargetSpeed(math.max(speed, Type.MinSpeed), MaxSpeed);

        public void Start() => State.Running = true;

        public void Stop() => State.Running = false;

        public double CabinU(int index) => Ring.PositionOf(index, State.CableOffset);

        public double CabinU(int index, float alpha) => Ring.PositionOf(index, InterpolatedOffset(alpha));

        /// <summary>Where cabin <paramref name="index"/> is on the loop (arc length).</summary>
        public double CabinX(int index) => Track.XOf(CabinU(index));

        public double CabinX(int index, float alpha) => Track.XOf(CabinU(index, alpha));

        public double InterpolatedOffset(float alpha)
        {
            var moved = Track.WrapU(State.CableOffset - PreviousOffset);
            return Track.WrapU(PreviousOffset + moved * alpha);
        }

        /// <summary>The cabin's own speed: the line speed times the track's factor where it is.</summary>
        public float CabinSpeed(int index) => State.Speed * Track.FactorAt(CabinX(index));

        public CableSide CabinSide(int index) => Loop.SideAt(CabinX(index));

        /// <summary>The swing of a cabin at <paramref name="x"/>: the shared swing on the cable, none on a station rail.</summary>
        public float SwingAt(double x) => SwingTheta * Track.SwingWeight(x);

        /// <summary>Bullwheel turns per minute at the current cable speed.</summary>
        public float WheelRpm => State.Speed / (2f * math.PI * Path.Radius) * 60f;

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

        public double LastStepMoved => Track.WrapU(State.CableOffset - PreviousOffset);

        /// <summary>People per hour in each direction at the set speed with the actual spacing.</summary>
        public float Capacity => GondolaLiftFigures.Capacity(Type, State.TargetSpeed, (float)CabinSpacing);

        public GondolaLineFigures Figures => new GondolaLineFigures(this, State.TargetSpeed);

        // --- stations and doors ---------------------------------------------------------------------------------

        /// <summary>The track's slow stretch of station <paramref name="station"/> on the up (or down) side; terminals have one, used both ways.</summary>
        private (double Start, double End) Stretch(int station, bool up)
        {
            var s = Track.Stations;
            if (station == 0)
            {
                return s[0];
            }

            if (station == StationCount - 1)
            {
                return HasMidStation ? s[2] : s[1];
            }

            return up ? s[1] : s[3];
        }

        /// <summary>
        /// Where riders board at <paramref name="station"/> riding up (or down): 2 m before the end of the boarding
        /// zone. Not defined for the top riding up or the base riding down (−1).
        /// </summary>
        public double BoardX(int station, bool up)
        {
            if ((up && station == StationCount - 1) || (!up && station == 0))
            {
                return -1;
            }

            return Stretch(station, up).End - GondolaTrackLayout.StationMark;
        }

        /// <summary>Where riders riding up (or down) get off at <paramref name="station"/>: 2 m into the unloading zone.</summary>
        public double UnloadX(int station, bool up)
        {
            if ((up && station == 0) || (!up && station == StationCount - 1))
            {
                return -1;
            }

            return Track.WrapX(Stretch(station, up).Start + GondolaTrackLayout.StationMark);
        }

        public double BoardU(int station, bool up) => Track.UOf(BoardX(station, up));

        public double UnloadU(int station, bool up) => Track.UOf(UnloadX(station, up));

        /// <summary>Whether x is inside a station slow stretch, at least the door margin from its ends.</summary>
        public bool InDoorZone(double x)
        {
            x = Track.WrapX(x);
            const double m = GondolaTrackLayout.DoorMargin;
            var stations = Track.Stations;
            var b = stations[0];
            if (x >= b.SlowStart + m || x <= b.SlowEnd - m)
            {
                return true;
            }

            for (var i = 1; i < stations.Count; i++)
            {
                if (x >= stations[i].SlowStart + m && x <= stations[i].SlowEnd - m)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The doors (derived): open in the station slow zones after slowing and before speeding up, else closed.</summary>
        public GondolaDoorPose DoorsOf(int index) => DoorsAt(CabinX(index));

        public GondolaDoorPose DoorsAt(double x) => InDoorZone(x) ? GondolaDoorPose.Open : GondolaDoorPose.Closed;

        /// <summary>
        /// Ride time from <paramref name="from"/> to <paramref name="to"/> at a steady <paramref name="speed"/>: from the
        /// cabin entering the origin's platform (a terminal's boarding zone, the whole mid-station rail) to leaving the
        /// destination's platform, slowing, slow zones and speeding up in every station passed included. Up when
        /// <paramref name="to"/> is above <paramref name="from"/>. Infinite for the same station or no speed.
        /// </summary>
        public float RideTime(int from, int to, float speed)
        {
            if (from == to || speed <= 0f || from < 0 || to < 0 || from >= StationCount || to >= StationCount)
            {
                return float.PositiveInfinity;
            }

            var up = to > from;
            double start, end;
            if (from == 0)
            {
                start = 0.0;
            }
            else if (from == StationCount - 1)
            {
                start = Loop.TopWheelEnd;
            }
            else
            {
                start = Stretch(from, up).Start;
            }

            if (to == StationCount - 1)
            {
                end = Loop.UpEnd;
            }
            else if (to == 0)
            {
                end = Loop.DownEnd;
            }
            else
            {
                end = Stretch(to, up).End;
            }

            return (float)(Track.WrapU(Track.UOf(end) - Track.UOf(start)) / speed);
        }
    }

    /// <summary>
    /// Advances gondolas by one fixed simulation step (gondola design §2–3): the drive eases the speed by at most
    /// 0.5 m/s², riders reaching their destination's unloading point get off, the shared cabin swing follows the
    /// cable acceleration, and the virtual offset and the cable move by speed × dt.
    /// </summary>
    public static class GondolaLiftSystem
    {
        public static void Step(IReadOnlyList<GondolaLift> lifts, float dt)
        {
            for (var i = 0; i < lifts.Count; i++)
            {
                Step(lifts[i], dt);
            }
        }

        public static void Step(GondolaLift lift, float dt)
        {
            ref var state = ref lift.State;
            var before = state.Speed;
            var moved = state.StepSpeed(dt);
            StepSwing(lift, dt > 0f ? (state.Speed - before) / dt : 0f, dt);
            lift.PreviousOffset = state.CableOffset;
            lift.PreviousCableTravel = lift.CableTravel;
            if (moved <= 0.0)
            {
                return;
            }

            lift.UnloadReached(moved);
            state.CableOffset = lift.Track.WrapU(state.CableOffset + moved);
            var turn = 2.0 * math.PI_DBL * lift.Path.Radius;
            var travel = lift.CableTravel + moved;
            lift.CableTravel = travel - math.floor(travel / turn) * turn;
        }

        /// <summary>A damped pendulum driven by the cable acceleration, clamped to ±8°, in substeps of at most 1/120 s.</summary>
        private static void StepSwing(GondolaLift lift, float acceleration, float dt)
        {
            if (dt <= 0f)
            {
                return;
            }

            const float g = 9.81f;
            const float length = GondolaLift.SwingLength;
            var steps = (int)math.ceil(dt * 120f);
            var h = dt / steps;
            var theta = lift.SwingTheta;
            var omega = lift.SwingOmega;
            for (var i = 0; i < steps; i++)
            {
                var alpha = -(g / length) * math.sin(theta) - (acceleration / length) * math.cos(theta) - GondolaLift.SwingDamping * omega;
                omega += alpha * h;
                theta += omega * h;
                if (math.abs(theta) > GondolaLift.MaxSwing)
                {
                    theta = math.clamp(theta, -GondolaLift.MaxSwing, GondolaLift.MaxSwing);
                    omega = 0f;
                }
            }

            lift.SwingTheta = theta;
            lift.SwingOmega = omega;
        }
    }
}
