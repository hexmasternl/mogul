using System.Collections.Generic;

namespace Mogul.Simulation.Services.FoodAndDrink
{
    /// <summary>
    /// A restaurant, bar or dancing standing in the game (game-play-structure-details). There is no venue build tool
    /// yet; <see cref="Session.GameSession.AddVenue"/> adds one, and a later build command will call it.
    /// </summary>
    public sealed class BuiltVenue
    {
        public BuiltVenue(int id, string designId)
        {
            Id = id;
            DesignId = designId;
        }

        public int Id { get; }

        public string DesignId { get; }

        public VenueDesign Design => VenueCatalogue.Get(DesignId);

        /// <summary>Indoor places plus terrace places.</summary>
        public int Seats => Design.IndoorPlaces + Design.TerracePlaces;
    }

    /// <summary>The food and drink venues in one game, in build order.</summary>
    public sealed class VenueRegistry
    {
        private readonly List<BuiltVenue> _all = new List<BuiltVenue>();

        internal int NextId { get; set; } = 1;

        public IReadOnlyList<BuiltVenue> All => _all;

        public int Count => _all.Count;

        public BuiltVenue Find(int id) => _all.Find(v => v.Id == id);

        internal BuiltVenue Add(string designId)
        {
            VenueCatalogue.Get(designId);
            var venue = new BuiltVenue(NextId++, designId);
            _all.Add(venue);
            return venue;
        }

        internal BuiltVenue Restore(int id, string designId)
        {
            var venue = new BuiltVenue(id, designId);
            _all.Add(venue);
            NextId = System.Math.Max(NextId, id + 1);
            return venue;
        }
    }
}
