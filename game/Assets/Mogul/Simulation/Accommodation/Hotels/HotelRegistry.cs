using System.Collections.Generic;

namespace Mogul.Simulation.Accommodation.Hotels
{
    /// <summary>
    /// A hotel standing in the game (game-play-structure-details): its design and number of rooms. There is no hotel
    /// build tool yet; <see cref="Session.GameSession.AddHotel"/> adds one, and a later build command will call it.
    /// </summary>
    public sealed class BuiltHotel
    {
        /// <summary>Guests per room (double rooms, hotel-catalogue spec).</summary>
        public const int GuestsPerRoom = 2;

        public BuiltHotel(int id, string designId, int rooms)
        {
            Id = id;
            DesignId = designId;
            Rooms = rooms;
        }

        public int Id { get; }

        public string DesignId { get; }

        public HotelDesign Design => HotelCatalogue.Get(DesignId);

        public int Rooms { get; }

        public int MaxGuests => Rooms * GuestsPerRoom;

        /// <summary>Where the hotel's entrance is on the map (x, z), when it has one (visitors walk from it).</summary>
        public Unity.Mathematics.float2? Position { get; internal set; }
    }

    /// <summary>The hotels in one game, in build order.</summary>
    public sealed class HotelRegistry
    {
        private readonly List<BuiltHotel> _all = new List<BuiltHotel>();

        internal int NextId { get; set; } = 1;

        public IReadOnlyList<BuiltHotel> All => _all;

        public int Count => _all.Count;

        public BuiltHotel Find(int id) => _all.Find(h => h.Id == id);

        /// <summary>Removes the entry with id <paramref name="id"/> (game-play-demolish-move-structures design §6); its id is not given out again.</summary>
        internal bool Remove(int id) => _all.RemoveAll(x => x.Id == id) > 0;

        internal BuiltHotel Add(string designId, int rooms)
        {
            HotelCatalogue.Get(designId);
            var hotel = new BuiltHotel(NextId++, designId, rooms);
            _all.Add(hotel);
            return hotel;
        }

        internal BuiltHotel Restore(int id, string designId, int rooms)
        {
            var hotel = new BuiltHotel(id, designId, rooms);
            _all.Add(hotel);
            NextId = System.Math.Max(NextId, id + 1);
            return hotel;
        }
    }
}
