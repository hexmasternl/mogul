using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Hotels
{
    /// <summary>
    /// A hotel standing in the game: its design, layout (shape and sections per wing), rooms, entrance position and
    /// rotation (game-play-hotel-build-tool design D2). The layout never changes while the hotel stands (hotel-layout).
    /// </summary>
    public sealed class BuiltHotel
    {
        /// <summary>Guests per room (double rooms, hotel-catalogue spec).</summary>
        public const int GuestsPerRoom = 2;

        public BuiltHotel(int id, string designId, int rooms)
            : this(id, HotelLayouts.Derive(designId, rooms), rooms, null, 0f)
        {
        }

        public BuiltHotel(int id, in HotelLayout layout, int rooms, float2? position, float yawDegrees, float floorAltitude = 0f)
        {
            Id = id;
            DesignId = layout.DesignId;
            Layout = layout;
            Rooms = rooms;
            Position = position;
            YawDegrees = yawDegrees;
            FloorAltitude = floorAltitude;
        }

        public int Id { get; }

        public string DesignId { get; }

        public HotelDesign Design => HotelCatalogue.Get(DesignId);

        /// <summary>Design, shape and sections per wing, as built.</summary>
        public HotelLayout Layout { get; }

        public HotelShape Shape => Layout.Shape;

        public int LeftSections => Layout.LeftSections;

        public int RightSections => Layout.RightSections;

        /// <summary>The rooms; the layout's rooms, or the saved count of an old record (hotel-build-tool "Old save").</summary>
        public int Rooms { get; }

        public int MaxGuests => Rooms * GuestsPerRoom;

        /// <summary>Where the hotel's entrance is on the map (x, z), when it has one (visitors walk from it).</summary>
        public float2? Position { get; internal set; }

        /// <summary>Turn about Y, clockwise seen from above (Unity Y rotation), around the entrance block.</summary>
        public float YawDegrees { get; internal set; }

        /// <summary>Altitude of the ground floor (the highest ground under the footprint when built); 0 when unknown.</summary>
        public float FloorAltitude { get; internal set; }

        /// <summary>One rectangle per module on the map; empty for a hotel without a position.</summary>
        public BuildingFootprint[] Footprint =>
            Position.HasValue ? HotelFootprint.For(Layout, Position.Value, YawDegrees) : System.Array.Empty<BuildingFootprint>();
    }

    /// <summary>Layouts for hotels that were added without one (design D6).</summary>
    public static class HotelLayouts
    {
        /// <summary>
        /// The Straight layout whose rooms are closest to <paramref name="rooms"/> without going over: total sections =
        /// (rooms ÷ guest floors − 6) ÷ 4 rounded down, clamped to the limit, split as evenly as possible with the extra
        /// one on the right.
        /// </summary>
        public static HotelLayout Derive(string designId, int rooms)
        {
            var design = HotelCatalogue.Get(designId);
            var floors = System.Math.Max(1, design.GuestFloors);
            var perFloor = rooms / floors - (2 * HotelCapacity.EndCapRooms + HotelCapacity.EntranceRooms);
            var total = System.Math.Max(0, System.Math.Min(2 * design.MaxSectionsPerWing, perFloor / HotelCapacity.SectionRooms));
            var left = total / 2;
            return new HotelLayout(designId, HotelShape.Straight, left, total - left);
        }
    }

    /// <summary>The hotels in one game, in build order, and their module footprints.</summary>
    public sealed class HotelRegistry
    {
        private readonly List<BuiltHotel> _all = new List<BuiltHotel>();
        private readonly List<BuildingFootprint> _footprints = new List<BuildingFootprint>();

        internal int NextId { get; set; } = 1;

        public IReadOnlyList<BuiltHotel> All => _all;

        public int Count => _all.Count;

        /// <summary>Every module rectangle of every standing hotel with a position (the occupancy set reads it).</summary>
        public IReadOnlyList<BuildingFootprint> Footprints => _footprints;

        public BuiltHotel Find(int id) => _all.Find(h => h.Id == id);

        /// <summary>Removes the entry with id <paramref name="id"/> (game-play-demolish-move-structures design §6); its id is not given out again.</summary>
        internal bool Remove(int id)
        {
            var removed = _all.RemoveAll(x => x.Id == id) > 0;
            if (removed)
            {
                RebuildFootprints();
            }

            return removed;
        }

        /// <summary>Moves hotel <paramref name="id"/> to a new entrance position and rotation, keeping its layout and state.</summary>
        internal bool Relocate(int id, float2 position, float yawDegrees, float floorAltitude)
        {
            var hotel = Find(id);
            if (hotel == null)
            {
                return false;
            }

            hotel.Position = position;
            hotel.YawDegrees = yawDegrees;
            hotel.FloorAltitude = floorAltitude;
            RebuildFootprints();
            return true;
        }

        /// <summary>Adds a hotel with a derived Straight layout (profilers and old code paths).</summary>
        internal BuiltHotel Add(string designId, int rooms)
        {
            HotelCatalogue.Get(designId);
            var hotel = new BuiltHotel(NextId++, designId, rooms);
            _all.Add(hotel);
            return hotel;
        }

        /// <summary>Adds a hotel built with <paramref name="layout"/> at an entrance position and rotation.</summary>
        internal BuiltHotel Add(in HotelLayout layout, float2 position, float yawDegrees, float floorAltitude) =>
            Restore(NextId, layout, HotelCapacity.Rooms(layout), position, yawDegrees, floorAltitude);

        internal BuiltHotel Restore(int id, string designId, int rooms) => Restore(id, HotelLayouts.Derive(designId, rooms), rooms, null, 0f, 0f);

        /// <summary>Adds a hotel with a known id (loading a save); later ids continue after the highest.</summary>
        internal BuiltHotel Restore(int id, in HotelLayout layout, int rooms, float2? position, float yawDegrees, float floorAltitude)
        {
            var hotel = new BuiltHotel(id, layout, rooms, position, yawDegrees, floorAltitude);
            _all.Add(hotel);
            NextId = System.Math.Max(NextId, id + 1);
            _footprints.AddRange(hotel.Footprint);
            return hotel;
        }

        /// <summary>Recomputes <see cref="Footprints"/> after a hotel was added without a position, moved or removed.</summary>
        internal void RebuildFootprints()
        {
            _footprints.Clear();
            foreach (var h in _all)
            {
                _footprints.AddRange(h.Footprint);
            }
        }
    }
}
