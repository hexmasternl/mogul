using System;
using Mogul.Simulation.Services.Amenities;

namespace Mogul.Simulation.Viewing
{
    /// <summary>
    /// Between an amenity's details panel and the coverage view in the world (game-play-guest-amenities task 8.1): the
    /// panel's Show coverage toggle calls <see cref="Show"/> with a kind (or null to hide); the presentation sets it.
    /// </summary>
    public static class AmenityCoverageLink
    {
        /// <summary>Shows the coverage of a kind, or hides it with null. Null when no presenter listens.</summary>
        public static Action<AmenityKind?> Show;

        /// <summary>The kind shown through the link, or null.</summary>
        public static AmenityKind? Shown { get; private set; }

        public static void Request(AmenityKind? kind)
        {
            Shown = kind;
            Show?.Invoke(kind);
        }
    }
}
