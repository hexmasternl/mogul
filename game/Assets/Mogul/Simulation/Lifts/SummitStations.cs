using System;
using System.Collections.Generic;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts
{
    /// <summary>
    /// Which lifts reach the summit (summit-stations, cable car design §6): a lift of any type is a summit lift when the
    /// ground at its top station's exit is at the map's <see cref="MapProfile.SummitBand"/> (2,600 m on the base map) or higher; and the Summit
    /// view mark of a Panorama restaurant whose footprint lies within 200 m of a summit station's exit, seen from above.
    /// Pure functions over the built lifts; the session derives both on demand, so they follow every build and load.
    /// </summary>
    public static class SummitStations
    {
        /// <summary>A Panorama restaurant this close to a summit station's exit (m, seen from above) has a Summit view.</summary>
        public const float ViewDistance = 200f;

        /// <summary>The restaurant design that can get the Summit view mark.</summary>
        public const string PanoramaRestaurantId = "venue.restaurant.panorama";

        /// <summary>Whether a top station exit at <paramref name="exitAltitude"/> is in the summit band of <paramref name="profile"/>.</summary>
        public static bool IsSummitAltitude(float exitAltitude, MapProfile profile) => exitAltitude >= profile.SummitBand;

        /// <summary>Each built lift's top station exit (one per lift, the first end <see cref="LiftEnds.Of"/> lists for it).</summary>
        public static List<(int LiftId, float2 Exit)> TopExits(LiftRegistry lifts)
        {
            var exits = new List<(int, float2)>();
            var seen = new HashSet<int>();
            foreach (var end in LiftEnds.Of(lifts))
            {
                if (seen.Add(end.LiftId))
                {
                    exits.Add((end.LiftId, end.Exit));
                }
            }

            return exits;
        }

        /// <summary>The summit lifts among <paramref name="exits"/>, with the ground altitude from <paramref name="altitude"/>, in build order.</summary>
        public static List<(int LiftId, float2 Exit)> Summits(IEnumerable<(int LiftId, float2 Exit)> exits, Func<float2, float> altitude,
            MapProfile profile)
        {
            var summits = new List<(int, float2)>();
            foreach (var e in exits)
            {
                if (IsSummitAltitude(altitude(e.Exit), profile))
                {
                    summits.Add(e);
                }
            }

            return summits;
        }

        /// <summary>
        /// Whether <paramref name="venue"/> is a Panorama restaurant whose footprint (its design's size around its
        /// position; venues are placed without a turn) lies within 200 m of one of <paramref name="summitExits"/>.
        /// </summary>
        public static bool HasSummitView(BuiltVenue venue, IEnumerable<float2> summitExits)
        {
            if (venue == null || venue.DesignId != PanoramaRestaurantId || !venue.Position.HasValue)
            {
                return false;
            }

            var half = venue.Design.FullFootprint * 0.5f;
            var centre = venue.Position.Value;
            foreach (var exit in summitExits)
            {
                var d = math.max(math.abs(exit - centre) - half, 0f);
                if (math.length(d) <= ViewDistance + 1e-3f)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
