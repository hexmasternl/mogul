using System;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Gondola
{
    /// <summary>
    /// The derived figures of a gondola line (gondola-catalogue "Derived line figures"): total and section lengths,
    /// rise, gradients, towers, mid-station, cabins, capacity and the ride time between every pair of stations in both
    /// directions. Lengths are straight lines between the station centres (bullwheel centres at the ends). A plain
    /// value: computing it twice for the same lift and speed gives equal results.
    /// </summary>
    public sealed class GondolaLineFigures : IEquatable<GondolaLineFigures>
    {
        public GondolaLineFigures(GondolaLift lift, float speed)
        {
            var path = lift.Path;
            var line = lift.Line;
            var supports = path.Supports;
            var baseAlt = supports[0].Altitude;
            var topAlt = supports[supports.Count - 1].Altitude;
            Rise = topAlt - baseAlt;
            var horizontal = line.HorizontalLength;
            Length = math.sqrt(horizontal * horizontal + Rise * Rise);
            AverageGradientDeg = math.degrees(math.atan2(Rise, horizontal));
            var steepest = 0f;
            for (var i = 0; i < supports.Count - 1; i++)
            {
                var span = supports[i + 1].Along - supports[i].Along;
                steepest = math.max(steepest, math.degrees(math.atan2(math.abs(supports[i + 1].Altitude - supports[i].Altitude), span)));
            }

            SteepestGradientDeg = steepest;
            Towers = line.Towers.Count;
            HasMidStation = line.HasMidStation;
            if (HasMidStation)
            {
                var midAlt = path.MidGroundAltitude + GondolaLiftCatalogue.StationCableHeight;
                var a = line.MidStationAlong;
                var b = horizontal - a;
                Sections = new[] { math.sqrt(a * a + (midAlt - baseAlt) * (midAlt - baseAlt)), math.sqrt(b * b + (topAlt - midAlt) * (topAlt - midAlt)) };
            }
            else
            {
                Sections = new[] { Length };
            }

            Cabins = lift.CabinCount;
            Capacity = GondolaLiftFigures.Capacity(lift.Type, speed, (float)lift.CabinSpacing);
            var n = lift.StationCount;
            RideTimes = new float[n, n];
            for (var from = 0; from < n; from++)
            {
                for (var to = 0; to < n; to++)
                {
                    RideTimes[from, to] = lift.RideTime(from, to, speed);
                }
            }
        }

        /// <summary>Straight-line length between the bullwheel centres (m).</summary>
        public float Length { get; }

        /// <summary>Length of each section between two stations (m), base first.</summary>
        public float[] Sections { get; }

        public float Rise { get; }

        public float AverageGradientDeg { get; }

        /// <summary>Steepest span chord between two supports (degrees).</summary>
        public float SteepestGradientDeg { get; }

        public int Towers { get; }

        public bool HasMidStation { get; }

        public int Cabins { get; }

        /// <summary>People per hour in each direction.</summary>
        public float Capacity { get; }

        /// <summary>Ride time from station [from] to station [to] (s); infinite on the diagonal.</summary>
        public float[,] RideTimes { get; }

        public float RideTime(int from, int to) => RideTimes[from, to];

        public bool Equals(GondolaLineFigures other)
        {
            if (other == null || Length != other.Length || Rise != other.Rise || AverageGradientDeg != other.AverageGradientDeg
                || SteepestGradientDeg != other.SteepestGradientDeg || Towers != other.Towers || HasMidStation != other.HasMidStation
                || Cabins != other.Cabins || Capacity != other.Capacity || Sections.Length != other.Sections.Length
                || RideTimes.Length != other.RideTimes.Length)
            {
                return false;
            }

            for (var i = 0; i < Sections.Length; i++)
            {
                if (Sections[i] != other.Sections[i])
                {
                    return false;
                }
            }

            var n = RideTimes.GetLength(0);
            for (var a = 0; a < n; a++)
            {
                for (var b = 0; b < n; b++)
                {
                    if (!RideTimes[a, b].Equals(other.RideTimes[a, b]))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        public override bool Equals(object obj) => Equals(obj as GondolaLineFigures);

        public override int GetHashCode() => HashCode.Combine(Length, Rise, Towers, Cabins, Capacity, HasMidStation);
    }
}
