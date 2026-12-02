using System;

namespace Mogul.Simulation.Accommodation.Hotels
{
    /// <summary>A side of the hotel, seen from the front: the left wing, the entrance block or the right wing.</summary>
    public enum HotelSide
    {
        Left,
        Centre,
        Right,
    }

    /// <summary>
    /// A hotel's layout (design §2): design, shape and sections per wing. A value type with no stories field, so
    /// the stories always come from the design. Built hotels keep their layout; nothing on a built hotel calls
    /// <see cref="WithSections"/>.
    /// </summary>
    public readonly struct HotelLayout : IEquatable<HotelLayout>
    {
        public HotelLayout(string designId, HotelShape shape, int leftSections = 0, int rightSections = 0)
        {
            var design = HotelCatalogue.Get(designId);
            if (leftSections < 0 || leftSections > design.MaxSectionsPerWing || rightSections < 0 || rightSections > design.MaxSectionsPerWing)
            {
                throw new ArgumentOutOfRangeException(nameof(leftSections),
                    $"{designId} takes 0 to {design.MaxSectionsPerWing} sections per wing, not {leftSections} / {rightSections}.");
            }

            DesignId = designId;
            Shape = shape;
            LeftSections = leftSections;
            RightSections = rightSections;
        }

        public HotelLayout(in HotelDesign design, HotelShape shape, int leftSections = 0, int rightSections = 0)
            : this(design.Id, shape, leftSections, rightSections)
        {
        }

        public string DesignId { get; }

        public HotelDesign Design => HotelCatalogue.Get(DesignId);

        public HotelShape Shape { get; }

        public int LeftSections { get; }

        public int RightSections { get; }

        public int SectionsOn(HotelSide side) => side == HotelSide.Left ? LeftSections : side == HotelSide.Right ? RightSections : 0;

        /// <summary>
        /// The layout with <paramref name="delta"/> sections added to (or removed from) one wing, clamped to
        /// [0, MaxSectionsPerWing]. <paramref name="changed"/> is false when the wing was already at the limit,
        /// so the build tool can grey out the button.
        /// </summary>
        public HotelLayout WithSections(HotelSide side, int delta, out bool changed)
        {
            if (side == HotelSide.Centre)
            {
                changed = false;
                return this;
            }

            var max = Design.MaxSectionsPerWing;
            var current = SectionsOn(side);
            var next = Math.Max(0, Math.Min(max, current + delta));
            changed = next != current;
            if (!changed)
            {
                return this;
            }

            return side == HotelSide.Left
                ? new HotelLayout(DesignId, Shape, next, RightSections)
                : new HotelLayout(DesignId, Shape, LeftSections, next);
        }

        /// <summary>The same sections in the other shape.</summary>
        public HotelLayout WithShape(HotelShape shape) => new HotelLayout(DesignId, shape, LeftSections, RightSections);

        public bool Equals(HotelLayout other) =>
            DesignId == other.DesignId && Shape == other.Shape && LeftSections == other.LeftSections && RightSections == other.RightSections;

        public override bool Equals(object obj) => obj is HotelLayout other && Equals(other);

        public override int GetHashCode() => (DesignId?.GetHashCode() ?? 0) ^ ((int)Shape << 20) ^ (LeftSections << 10) ^ RightSections;

        public override string ToString() => $"{DesignId} {Shape} {LeftSections}+{RightSections}";
    }

    /// <summary>Rooms and guests from a layout (design §2); shape, variant and add-ons do not count.</summary>
    public static class HotelCapacity
    {
        public const int EndCapRooms = 2;
        public const int EntranceRooms = 2;
        public const int SectionRooms = 4;
        public const int GuestsPerRoom = 2;

        public static int RoomsPerGuestFloor(in HotelLayout layout) =>
            2 * EndCapRooms + EntranceRooms + SectionRooms * (layout.LeftSections + layout.RightSections);

        public static int Rooms(in HotelLayout layout) => layout.Design.GuestFloors * RoomsPerGuestFloor(layout);

        public static int Guests(in HotelLayout layout) => GuestsPerRoom * Rooms(layout);
    }
}
