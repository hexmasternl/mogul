using System.Collections.Generic;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// The provisional numbers of the guest amenities (game-play-guest-amenities): one tuning place for rates, limits,
    /// radii and prices. Kept as constants beside the visitor tuning rather than in the settings asset, like the rental
    /// and lesson constants.
    /// </summary>
    public static class AmenityTuning
    {
        /// <summary>Passes a base-station ticket window sells per game hour.</summary>
        public const int WindowSalesPerHour = 30;

        /// <summary>How long a visitor waits in a pass line before giving up (game seconds).</summary>
        public const double PassWaitLimitSeconds = 45 * 60;

        /// <summary>Expected wait (game minutes) at which the "Long queue for lift passes" warning is raised.</summary>
        public const double PassQueueWarningMinutes = 20;

        /// <summary>Metres between places in a pass or toilet line.</summary>
        public const float LineSpacing = 1f;

        /// <summary>Straight-line reach of every amenity kind (coverage and toilet search), metres.</summary>
        public const float CoverageRadiusM = 300f;

        /// <summary>Comfort lost per game hour out, drawn once per visitor between these.</summary>
        public const float ComfortDropMin = 9f;

        public const float ComfortDropMax = 15f;

        /// <summary>Below this a visitor looks for a toilet at the next lift top or slope end.</summary>
        public const float ComfortToiletThreshold = 35f;

        /// <summary>Places a food and drink venue offers as a toilet.</summary>
        public const int VenueToiletPlaces = 4;

        /// <summary>How long a visitor waits in a toilet line before moving on (game seconds).</summary>
        public const double ToiletWaitLimitSeconds = 15 * 60;

        /// <summary>Minutes inside a toilet, seeded between these.</summary>
        public const float ToiletMinMinutes = 3f;

        public const float ToiletMaxMinutes = 5f;

        /// <summary>A locker room must stand within this straight-line distance of the lift base a visitor sets out for.</summary>
        public const float LockerReachM = 200f;

        /// <summary>A stay guest living farther than this from the nearest lift base wants a locker.</summary>
        public const float LockerHomeDistanceM = 300f;

        /// <summary>What a visitor expects to pay for a locker per day, before group tolerance.</summary>
        public static int LockerExpectedPrice => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Visitors.LockerExpectedTaler;

        public static int LockerDefaultPrice => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.PlayerPrices.Lockers.DefaultTaler;

        public static int LockerMaxPrice => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.PlayerPrices.Lockers.MaxTaler;

        /// <summary>Mood changes (game-play-visitor-inspect): giving up on a pass, comfort running out, a rented locker.</summary>
        public const float GaveUpPassMood = 12f;

        public const float NoToiletMood = 10f;

        public const float LockerMood = 2f;
    }

    /// <summary>A built amenity as the visitors see it: id, kind, entrance, the direction out of its front and capacity.</summary>
    public readonly struct VisitorAmenity
    {
        public VisitorAmenity(int id, AmenityKind kind, float2 entrance, float2 front, int capacity, string name)
        {
            Id = id;
            Kind = kind;
            Entrance = entrance;
            Front = front;
            Capacity = capacity;
            Name = name;
        }

        public int Id { get; }

        public AmenityKind Kind { get; }

        public float2 Entrance { get; }

        /// <summary>Unit direction out of the front, along which a line stands.</summary>
        public float2 Front { get; }

        /// <summary>Sales per hour, lockers or toilet places (<see cref="AmenityDesign.Capacity"/>).</summary>
        public int Capacity { get; }

        public string Name { get; }

        public StructureRef Structure => new StructureRef(StructureKind.Amenity, Id);

        public static VisitorAmenity Of(BuiltAmenity a)
        {
            var d = a.Design;
            var front = Services.ServiceBuildingPlacement.ToWorld(float2.zero, a.YawDegrees, new float2(0f, 1f));
            return new VisitorAmenity(a.Id, d.Kind, a.EntrancePosition, math.normalizesafe(front, new float2(0f, 1f)), d.Capacity, d.Name);
        }
    }

    /// <summary>
    /// The amenities a world offers (game-play-guest-amenities). A separate interface, read with <c>world as
    /// IAmenityWorld</c>, so worlds without amenities need no change.
    /// </summary>
    public interface IAmenityWorld
    {
        /// <summary>The built amenities, in id order.</summary>
        IReadOnlyList<VisitorAmenity> Amenities { get; }

        /// <summary>
        /// True: visitors buy their passes at sales points before the first lift (the game). False: the old rule of paying
        /// on arrival, which the visitor test worlds keep unless a test turns it on.
        /// </summary>
        bool SellsPassesAtSalesPoints { get; }
    }
}
