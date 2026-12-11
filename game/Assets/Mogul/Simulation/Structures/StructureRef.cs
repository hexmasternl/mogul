using System;

namespace Mogul.Simulation.Structures
{
    /// <summary>The kinds of built structure the details panel can show (structure-details spec).</summary>
    public enum StructureKind
    {
        Lift,
        Apartment,
        Hotel,
        Venue,
        ServiceBuilding,
        SkiGarden,
        SkiSchool,

        /// <summary>A ski rental or sports shop (game-play-ski-rental-and-shop design §1).</summary>
        Retail,

        /// <summary>A chalet, guesthouse or hostel (game-play-chalets-guesthouses-hostels design §1).</summary>
        Lodging,

        /// <summary>A lift pass office, locker room or toilet block (game-play-guest-amenities design §1).</summary>
        Amenity,

        /// <summary>A parking lot: its parking fee income (game-play-parking-lot-upgrade D7). Appended, so saved kinds keep their values.</summary>
        ParkingLot,

        /// <summary>A built slope (game-play-demolish-move-structures design §1). Appended, so saved kinds keep their values.</summary>
        Slope,
    }

    /// <summary>One built structure: its kind and its id in that kind's registry (lift ids are shared by every lift kind).</summary>
    public readonly struct StructureRef : IEquatable<StructureRef>, IComparable<StructureRef>
    {
        public StructureRef(StructureKind kind, int id)
        {
            Kind = kind;
            Id = id;
        }

        public StructureKind Kind { get; }

        public int Id { get; }

        public bool Equals(StructureRef other) => Kind == other.Kind && Id == other.Id;

        public override bool Equals(object obj) => obj is StructureRef other && Equals(other);

        public override int GetHashCode() => ((int)Kind * 397) ^ Id;

        public int CompareTo(StructureRef other) => Kind != other.Kind ? Kind.CompareTo(other.Kind) : Id.CompareTo(other.Id);

        public override string ToString() => Kind + " " + Id;
    }
}
