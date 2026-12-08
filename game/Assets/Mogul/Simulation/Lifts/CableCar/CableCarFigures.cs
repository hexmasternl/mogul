using System;
using Mogul.Simulation.Terrain;

namespace Mogul.Simulation.Lifts.CableCar
{
    /// <summary>
    /// The derived figures of a cable car line (cable-car-catalogue "Derived line figures", design §2): length along
    /// the cabin path, rise, average and steepest gradient, towers, longest span, travel, trip and ride time and the
    /// capacity at a line speed, and whether the top station is a summit station. A plain value: computing it twice for
    /// the same line and speed gives equal results.
    /// </summary>
    public sealed class CableCarFigures : IEquatable<CableCarFigures>
    {
        public CableCarFigures(in CableCarType type, float pathLength, float horizontalLength, float rise, float steepestGradientDeg, int towers,
            float longestSpan, float topExitAltitude, float speed)
        {
            TypeId = type.Id;
            CabinSize = type.CabinSize;
            Length = pathLength;
            HorizontalLength = horizontalLength;
            Rise = rise;
            AverageGradientDeg = (float)(Math.Atan2(rise, Math.Max(horizontalLength, 1e-3f)) * 180.0 / Math.PI);
            SteepestGradientDeg = steepestGradientDeg;
            Towers = towers;
            LongestSpan = longestSpan;
            Speed = speed;
            var profile = new CableCarProfile(pathLength, speed, type.Acceleration);
            TravelTime = (float)profile.TravelTime;
            TripTime = TravelTime + type.DwellSeconds;
            RideTime = TravelTime;
            Capacity = (float)CableCarProfile.Capacity(type.CabinSize, pathLength, speed, type.DwellSeconds);
            TopExitAltitude = topExitAltitude;
            IsSummitStation = topExitAltitude >= MapAltitude.SummitBand;
        }

        public string TypeId { get; }

        public int CabinSize { get; }

        /// <summary>Length of the cabin path from platform to platform (m).</summary>
        public float Length { get; }

        /// <summary>Distance between the platforms seen from above (m).</summary>
        public float HorizontalLength { get; }

        /// <summary>Height of the top platform above the base platform (m).</summary>
        public float Rise { get; }

        public float AverageGradientDeg { get; }

        /// <summary>Steepest gradient of the cabin path, measured over 10 m (degrees).</summary>
        public float SteepestGradientDeg { get; }

        public int Towers { get; }

        /// <summary>Longest horizontal stretch between two neighbouring supports (m).</summary>
        public float LongestSpan { get; }

        /// <summary>The line speed the times and capacity are for (m/s).</summary>
        public float Speed { get; }

        /// <summary>From leaving one platform to stopping at the other (s).</summary>
        public float TravelTime { get; }

        /// <summary>Travel time plus one dwell (s).</summary>
        public float TripTime { get; }

        /// <summary>A rider's time in the cabin: the travel time (s).</summary>
        public float RideTime { get; }

        /// <summary>People per hour: cabin size × 3600 / trip time.</summary>
        public float Capacity { get; }

        /// <summary>Ground altitude at the top station's exit (m).</summary>
        public float TopExitAltitude { get; }

        /// <summary>Whether the top station's exit is in the summit band (2,600 m or higher).</summary>
        public bool IsSummitStation { get; }

        public bool Equals(CableCarFigures other) =>
            other != null && TypeId == other.TypeId && CabinSize == other.CabinSize && Length.Equals(other.Length)
            && HorizontalLength.Equals(other.HorizontalLength) && Rise.Equals(other.Rise) && AverageGradientDeg.Equals(other.AverageGradientDeg)
            && SteepestGradientDeg.Equals(other.SteepestGradientDeg) && Towers == other.Towers && LongestSpan.Equals(other.LongestSpan)
            && Speed.Equals(other.Speed) && TravelTime.Equals(other.TravelTime) && TripTime.Equals(other.TripTime)
            && RideTime.Equals(other.RideTime) && Capacity.Equals(other.Capacity) && TopExitAltitude.Equals(other.TopExitAltitude)
            && IsSummitStation == other.IsSummitStation;

        public override bool Equals(object obj) => obj is CableCarFigures f && Equals(f);

        public override int GetHashCode() => HashCode.Combine(TypeId, Length, Rise, Towers, Speed, Capacity, IsSummitStation);

        public override string ToString() =>
            $"{TypeId}: {Length:0} m, rise {Rise:0} m, {Towers} towers, travel {TravelTime:0.0} s, trip {TripTime:0.0} s, {Capacity:0} p/h";
    }
}
