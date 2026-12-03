using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Detachable
{
    /// <summary>
    /// The derived figures of a detachable line (detachable-lift-catalogue "Derived line figures"): length, rise,
    /// gradients, towers, chairs, capacity, ride time through the stations and whether covers are fitted. A plain
    /// value: computing it twice for the same lift and speed gives equal results.
    /// </summary>
    public readonly struct DetachableLineFigures
    {
        public DetachableLineFigures(DetachableLift lift, float speed)
        {
            var supports = lift.Path.Supports;
            var rise = supports[supports.Count - 1].Altitude - supports[0].Altitude;
            var horizontal = lift.Line.HorizontalLength;
            Length = math.sqrt(horizontal * horizontal + rise * rise);
            Rise = rise;
            AverageGradientDeg = math.degrees(math.atan2(rise, horizontal));
            var steepest = 0f;
            for (var i = 0; i < supports.Count - 1; i++)
            {
                var span = supports[i + 1].Along - supports[i].Along;
                steepest = math.max(steepest, math.degrees(math.atan2(math.abs(supports[i + 1].Altitude - supports[i].Altitude), span)));
            }

            SteepestGradientDeg = steepest;
            Towers = lift.Line.Towers.Count;
            Chairs = lift.ChairCount;
            Capacity = DetachableLiftFigures.Capacity(lift.Type, speed, (float)lift.ChairSpacing);
            RideTimeSeconds = RideTime(lift.Track, speed);
            HasCovers = lift.HasCovers;
        }

        /// <summary>Straight-line length between the bullwheel centres (m).</summary>
        public float Length { get; }

        public float Rise { get; }

        public float AverageGradientDeg { get; }

        /// <summary>Steepest span chord between two supports (degrees).</summary>
        public float SteepestGradientDeg { get; }

        public int Towers { get; }

        public int Chairs { get; }

        /// <summary>People per hour.</summary>
        public float Capacity { get; }

        /// <summary>Load line to unloading point, slowing and speeding up in the stations included (s).</summary>
        public float RideTimeSeconds { get; }

        public bool HasCovers { get; }

        /// <summary>
        /// Ride time at a steady line speed: the virtual distance from the load line to the unloading point over the
        /// speed, since chairs move one virtual metre per metre of cable (design §2).
        /// </summary>
        public static float RideTime(DetachableTrack track, float speed) =>
            speed > 0f ? (float)((track.UnloadU - track.LoadLineU) / speed) : float.PositiveInfinity;
    }
}
