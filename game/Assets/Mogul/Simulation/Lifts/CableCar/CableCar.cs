using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.CableCar
{
    /// <summary>Where a cable car is in its trip cycle: cabins travelling between the stations, or standing at the platforms.</summary>
    public enum CableCarPhase : byte
    {
        Dwell,
        Travel,
    }

    /// <summary>
    /// The running state of a cable car (cable car design §2), everything a save needs to continue the motion exactly:
    /// the phase, the trip number (cabin A rides up on even trips), the time within the phase, the speed of the trip in
    /// progress and the latched line speed, the start of the current motion profile and the stop ramp.
    /// </summary>
    public sealed class CableCarState
    {
        /// <summary>Switched on (the player's run / stop command).</summary>
        public bool Running = true;

        public CableCarPhase Phase = CableCarPhase.Dwell;

        /// <summary>The trip in progress, or the next one while dwelling. Cabin A rides up on even trips.</summary>
        public long Trip;

        /// <summary>Seconds into the dwell, or into the current motion profile while travelling.</summary>
        public double TimeInPhase;

        /// <summary>The line speed setting (m/s); takes effect from the next trip.</summary>
        public float LineSpeed = CableCarCatalogue.MaxSpeed;

        /// <summary>The cruise speed of the trip in progress (m/s).</summary>
        public float TripSpeed = CableCarCatalogue.MaxSpeed;

        /// <summary>Where along the cabin path (in the trip's direction) the current motion profile started (m): 0, or where the cabins stood after a stop.</summary>
        public double ProfileStart;

        /// <summary>Distance covered in the trip's direction (m), from the start platform.</summary>
        public double Progress;

        /// <summary>Speed of the cabins (m/s) at the end of the last step.</summary>
        public double Speed;

        /// <summary>Whether the cabins are slowing down on the stop ramp (or stand still after it) while travelling.</summary>
        public bool Halted;
    }

    /// <summary>
    /// A built cable car (aerial tramway; cable-car-operation): two cabins on one haul rope shuttling between the base
    /// and top platform on their own tracks, a closed-form trip profile with a 120 s dwell, doors open only in the
    /// stations, a swing along the line driven by the acceleration, riders per cabin and the line speed setting.
    /// </summary>
    public sealed class CableCar : ISpeedControlledLift
    {
        /// <summary>Most a cabin swings along the line (radians).</summary>
        public static readonly float MaxSwing = math.radians(5f);

        /// <summary>Carriage to cabin centre of mass, the pendulum length (m).</summary>
        public const float SwingLength = 6f;

        /// <summary>Swing damping (1/s): a swing from the acceleration settles well within 10 s.</summary>
        public const float SwingDamping = 0.9f;

        private readonly int[] _riders = new int[2];

        public CableCar(int id, CableCarPath path, LiftModifiers? modifiers = null)
        {
            Id = id;
            Path = path ?? throw new ArgumentNullException(nameof(path));
            Modifiers = modifiers ?? LiftModifiers.None;
            State.LineSpeed = State.TripSpeed = MaxSpeed;
        }

        public int Id { get; }

        public CableCarPath Path { get; }

        public CableCarLine Line => Path.Line;

        public CableCarType Type => Path.Type;

        public CableCarState State { get; } = new CableCarState();

        /// <summary>Ground the cable car occupies (station and tower footprints and the approaches), for other lifts' checks.</summary>
        public IReadOnlyList<OrientedRect> Occupied { get; internal set; } = Array.Empty<OrientedRect>();

        /// <summary>Length of the cabin path (m).</summary>
        public double Length => Path.Length;

        // --- speed setting (lift-speed-control) --------------------------------------------------------------------

        /// <summary>The maximum line speed: the type's, raised by a Stronger drive.</summary>
        public float MaxSpeed => Modifiers.MaxSpeed(Type.MaxSpeed);

        /// <summary>The fitted upgrades' figures (game-play-lift-upgrades design §1).</summary>
        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the saved fitted upgrades (LiftUpgrades) when the lift is restored.")]
        public LiftModifiers Modifiers { get; private set; }

        /// <summary>Applies new upgrade figures; the line speed setting keeps its share of the range.</summary>
        public void ApplyModifiers(LiftModifiers modifiers)
        {
            var oldMax = MaxSpeed;
            Modifiers = modifiers;
            State.LineSpeed = LiftModifiers.KeepShare(State.LineSpeed, Type.MinSpeed, oldMax, MaxSpeed);
        }

        public float TargetSpeed => State.LineSpeed;

        /// <summary>People per hour at the set line speed.</summary>
        public float Capacity => (float)CableCarProfile.Capacity(Type.CabinSize, Length, State.LineSpeed);

        /// <summary>Sets the line speed (clamped to 2.0 m/s – the maximum); it takes effect from the next trip.</summary>
        public void SetTargetSpeed(float speed) => State.LineSpeed = math.clamp(speed, Type.MinSpeed, MaxSpeed);

        /// <summary>The figures at the set line speed.</summary>
        public CableCarFigures Figures => Path.Figures(State.LineSpeed);

        // --- running -----------------------------------------------------------------------------------------------

        /// <summary>Switches the cable car on or off: off, the cabins slow down at 1.0 m/s² and stand; on, they finish what they were doing.</summary>
        public void SetRunning(bool running) => State.Running = running;

        /// <summary>The motion profile of the current trip from where it (re)started.</summary>
        public CableCarProfile Profile => new CableCarProfile(Length - State.ProfileStart, State.TripSpeed, Type.Acceleration);

        /// <summary>Whether cabin A rides up in the trip in progress (or the next one while dwelling).</summary>
        public bool CabinAUp => (State.Trip & 1) == 0;

        /// <summary>Distance of cabin <paramref name="cabin"/> (0 = A, 1 = B) along the cabin path from the base platform (m).</summary>
        public double CabinDistance(int cabin)
        {
            double a;
            if (State.Phase == CableCarPhase.Dwell)
            {
                a = CabinAUp ? 0.0 : Length;
            }
            else
            {
                a = CabinAUp ? State.Progress : Length - State.Progress;
            }

            return cabin == 0 ? a : Length - a;
        }

        /// <summary>Map position (x, altitude, z) of a cabin's floor.</summary>
        public float3 CabinPosition(int cabin) => Path.Position(CabinDistance(cabin), CableCarLine.TrackSide(cabin));

        /// <summary>Whether cabin <paramref name="cabin"/> is the one at (or leaving from, or heading to) the base for boarding: it rides up this trip.</summary>
        public bool RidesUp(int cabin) => (cabin == 0) == CabinAUp;

        /// <summary>Doors open: in the stations during the dwell, closed whenever the cabins move.</summary>
        public bool DoorsOpen => State.Phase == CableCarPhase.Dwell;

        /// <summary>Whether cabin <paramref name="cabin"/> stands at the base platform with its doors open.</summary>
        public bool AtBaseWithDoorsOpen(int cabin) => DoorsOpen && CabinDistance(cabin) <= 1e-6;

        /// <summary>Speed of the cabins (m/s).</summary>
        public double Speed => State.Speed;

        /// <summary>Haul rope travel: cabin A's distance from the base; the bullwheel turns by this over its radius.</summary>
        public double HaulRopeOffset => CabinDistance(0);

        /// <summary>Bullwheel angle (radians).</summary>
        public double BullwheelAngle => HaulRopeOffset / (CableCarLayout.BullwheelDiameter * 0.5);

        /// <summary>Bullwheel turn rate (rad/s), signed: positive while cabin A rides up.</summary>
        public double BullwheelRate => (State.Phase == CableCarPhase.Travel ? (CabinAUp ? 1.0 : -1.0) : 0.0) * State.Speed / (CableCarLayout.BullwheelDiameter * 0.5);

        /// <summary>Swing of each cabin along the line (radians, positive towards the top).</summary>
        public float[] Swing { get; } = new float[2];

        public float[] SwingRate { get; } = new float[2];

        // --- riders ------------------------------------------------------------------------------------------------

        public int RidersOn(int cabin) => _riders[cabin];

        public int FreePlaces(int cabin) => Type.CabinSize - _riders[cabin];

        /// <summary>Sets a cabin's riders; refused beyond the cabin size.</summary>
        public bool SetRiders(int cabin, int riders)
        {
            if (riders < 0 || riders > Type.CabinSize)
            {
                return false;
            }

            _riders[cabin] = riders;
            return true;
        }

        /// <summary>Set in the step a cabin reached the top platform (riders get off); cleared at the next step.</summary>
        public bool[] ArrivedAtTop { get; } = new bool[2];
    }

    /// <summary>
    /// Moves the cable cars (cable car design §2). Travel positions come from the closed-form profile of the current
    /// trip, so the step size never changes where the cabins are; a stop slows them at 1.0 m/s² (more only to stop at a
    /// platform they are about to reach) and a restart runs a new profile over the rest of the trip.
    /// </summary>
    public static class CableCarSystem
    {
        public static void Step(IReadOnlyList<CableCar> cars, float dt)
        {
            for (var i = 0; i < cars.Count; i++)
            {
                Step(cars[i], dt);
            }
        }

        public static void Step(CableCar car, double dt)
        {
            car.ArrivedAtTop[0] = car.ArrivedAtTop[1] = false;
            var before = new[] { CabinVelocity(car, 0), CabinVelocity(car, 1) };
            Advance(car, dt);
            for (var c = 0; c < 2; c++)
            {
                var a = dt > 0.0 ? (float)((CabinVelocity(car, c) - before[c]) / dt) : 0f;
                StepSwing(car, c, a, (float)dt);
            }
        }

        /// <summary>Cabin <paramref name="cabin"/>'s velocity along the line (m/s, positive towards the top).</summary>
        private static double CabinVelocity(CableCar car, int cabin)
        {
            if (car.State.Phase != CableCarPhase.Travel)
            {
                return 0.0;
            }

            var up = car.RidesUp(cabin);
            return (up ? 1.0 : -1.0) * car.State.Speed;
        }

        private static void Advance(CableCar car, double dt)
        {
            var s = car.State;
            var left = dt;
            for (var guard = 0; guard < 8 && left > 1e-12; guard++)
            {
                if (s.Phase == CableCarPhase.Dwell)
                {
                    s.Speed = 0.0;
                    if (!s.Running)
                    {
                        return;
                    }

                    var need = car.Type.DwellSeconds - s.TimeInPhase;
                    if (left < need)
                    {
                        s.TimeInPhase += left;
                        return;
                    }

                    left -= need;
                    s.Phase = CableCarPhase.Travel;
                    s.TimeInPhase = 0.0;
                    s.TripSpeed = s.LineSpeed;
                    s.ProfileStart = 0.0;
                    s.Progress = 0.0;
                    s.Halted = false;
                    continue;
                }

                // Travelling.
                if (!s.Running || s.Halted)
                {
                    if (s.Running)
                    {
                        // Restart after a halt: a new profile over the rest of the trip.
                        s.Halted = false;
                        s.ProfileStart = s.Progress;
                        s.TimeInPhase = 0.0;
                        continue;
                    }

                    StopRamp(car, left);
                    return;
                }

                var profile = car.Profile;
                var remaining = profile.TravelTime - s.TimeInPhase;
                if (left < remaining)
                {
                    s.TimeInPhase += left;
                    s.Progress = s.ProfileStart + profile.Position(s.TimeInPhase);
                    s.Speed = profile.Speed(s.TimeInPhase);
                    return;
                }

                left -= remaining;
                Arrive(car);
            }
        }

        /// <summary>The cabins reach the platforms: the dwell for the next trip starts.</summary>
        private static void Arrive(CableCar car)
        {
            var s = car.State;
            var upCabin = car.CabinAUp ? 0 : 1;
            car.ArrivedAtTop[upCabin] = true;
            s.Phase = CableCarPhase.Dwell;
            s.Trip++;
            s.TimeInPhase = 0.0;
            s.Progress = 0.0;
            s.ProfileStart = 0.0;
            s.Speed = 0.0;
            s.Halted = false;
        }

        /// <summary>Slows the cabins at 1.0 m/s² (or harder to stop exactly at a platform just ahead) for <paramref name="dt"/> seconds.</summary>
        private static void StopRamp(CableCar car, double dt)
        {
            var s = car.State;
            if (!s.Halted)
            {
                s.Halted = true;
            }

            var v = s.Speed;
            if (v <= 0.0)
            {
                s.Speed = 0.0;
                return;
            }

            var toGo = car.Length - s.Progress;
            var decel = Math.Max(CableCarCatalogue.StopDeceleration, toGo > 1e-9 ? v * v / (2.0 * toGo) : double.MaxValue);
            var stopTime = v / decel;
            if (dt >= stopTime)
            {
                s.Progress = Math.Min(car.Length, s.Progress + v * v / (2.0 * decel));
                s.Speed = 0.0;
                if (car.Length - s.Progress < 1e-6)
                {
                    Arrive(car);
                    s.Running = false;
                }

                return;
            }

            s.Progress += v * dt - 0.5 * decel * dt * dt;
            s.Speed = v - decel * dt;
        }

        /// <summary>A damped pendulum driven by the cabin's acceleration along the line, clamped to ±5°, in substeps of at most 1/120 s.</summary>
        private static void StepSwing(CableCar car, int cabin, float acceleration, float dt)
        {
            const float g = 9.81f;
            var n = math.max(1, (int)math.ceil(dt * 120f));
            var h = dt / n;
            var theta = car.Swing[cabin];
            var omega = car.SwingRate[cabin];
            for (var i = 0; i < n; i++)
            {
                // The cabin lags behind the carriage when it speeds up: it swings against the acceleration.
                var alpha = -(g / CableCar.SwingLength) * math.sin(theta) - acceleration / CableCar.SwingLength * math.cos(theta) - CableCar.SwingDamping * omega;
                omega += alpha * h;
                theta += omega * h;
                if (math.abs(theta) > CableCar.MaxSwing)
                {
                    theta = math.clamp(theta, -CableCar.MaxSwing, CableCar.MaxSwing);
                    omega = 0f;
                }
            }

            car.Swing[cabin] = theta;
            car.SwingRate[cabin] = omega;
        }
    }
}
