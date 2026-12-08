using System;

namespace Mogul.Simulation.Lifts.CableCar
{
    /// <summary>
    /// One cable car trip as a closed-form motion profile (cable car design §2): from rest, speed up at the
    /// acceleration to the line speed, cruise, slow down at the same rate and stop exactly after <see cref="Length"/>
    /// metres. When the path is too short to reach the line speed the profile is triangular: speed up to halfway, slow
    /// down from there, peaking at sqrt(a·L). Positions and speeds are functions of the time since the start, so the
    /// simulation step size never changes where a cabin is.
    /// </summary>
    public readonly struct CableCarProfile
    {
        public CableCarProfile(double length, double speed, double acceleration = CableCarCatalogue.Acceleration)
        {
            if (acceleration <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(acceleration));
            }

            Length = Math.Max(0.0, length);
            Acceleration = acceleration;
            var v = Math.Max(1e-6, speed);
            var accelerationDistance = v * v / (2.0 * acceleration);
            if (2.0 * accelerationDistance > Length)
            {
                Triangular = true;
                PeakSpeed = Math.Sqrt(acceleration * Length);
                AccelerationTime = PeakSpeed / acceleration;
                AccelerationDistance = Length * 0.5;
                CruiseTime = 0.0;
            }
            else
            {
                Triangular = false;
                PeakSpeed = v;
                AccelerationTime = v / acceleration;
                AccelerationDistance = accelerationDistance;
                CruiseTime = (Length - 2.0 * accelerationDistance) / v;
            }

            TravelTime = 2.0 * AccelerationTime + CruiseTime;
        }

        /// <summary>Distance from platform to platform (m).</summary>
        public double Length { get; }

        public double Acceleration { get; }

        /// <summary>Whether the path is too short to reach the line speed.</summary>
        public bool Triangular { get; }

        /// <summary>The highest speed reached: the line speed, or sqrt(a·L) on a triangular profile (m/s).</summary>
        public double PeakSpeed { get; }

        /// <summary>Time to speed up (and to slow down) (s).</summary>
        public double AccelerationTime { get; }

        /// <summary>Distance covered while speeding up (and while slowing down) (m).</summary>
        public double AccelerationDistance { get; }

        public double CruiseTime { get; }

        /// <summary>From leaving one platform to stopping at the other (s).</summary>
        public double TravelTime { get; }

        /// <summary>Distance from the start platform at <paramref name="t"/> seconds into the trip (m), clamped to [0, L].</summary>
        public double Position(double t)
        {
            if (t <= 0.0)
            {
                return 0.0;
            }

            if (t >= TravelTime)
            {
                return Length;
            }

            var a = Acceleration;
            if (t < AccelerationTime)
            {
                return 0.5 * a * t * t;
            }

            if (t < AccelerationTime + CruiseTime)
            {
                return AccelerationDistance + PeakSpeed * (t - AccelerationTime);
            }

            var left = TravelTime - t;
            return Length - 0.5 * a * left * left;
        }

        /// <summary>Speed at <paramref name="t"/> seconds into the trip (m/s).</summary>
        public double Speed(double t)
        {
            if (t <= 0.0 || t >= TravelTime)
            {
                return 0.0;
            }

            if (t < AccelerationTime)
            {
                return Acceleration * t;
            }

            if (t < AccelerationTime + CruiseTime)
            {
                return PeakSpeed;
            }

            return Acceleration * (TravelTime - t);
        }

        /// <summary>Acceleration along the path at <paramref name="t"/> seconds into the trip (m/s²).</summary>
        public double AccelerationAt(double t)
        {
            if (t <= 0.0 || t >= TravelTime)
            {
                return 0.0;
            }

            if (t < AccelerationTime)
            {
                return Acceleration;
            }

            return t < AccelerationTime + CruiseTime ? 0.0 : -Acceleration;
        }

        /// <summary>Travel time of a <paramref name="length"/> m path at <paramref name="speed"/> m/s.</summary>
        public static double TravelTimeOf(double length, double speed) => new CableCarProfile(length, speed).TravelTime;

        /// <summary>Trip time: travel time plus one dwell (s).</summary>
        public static double TripTime(double length, double speed, double dwell = CableCarCatalogue.DwellSeconds) =>
            TravelTimeOf(length, speed) + dwell;

        /// <summary>People per hour: cabin size × 3600 / trip time.</summary>
        public static double Capacity(int cabinSize, double length, double speed, double dwell = CableCarCatalogue.DwellSeconds) =>
            cabinSize * 3600.0 / TripTime(length, speed, dwell);
    }
}
