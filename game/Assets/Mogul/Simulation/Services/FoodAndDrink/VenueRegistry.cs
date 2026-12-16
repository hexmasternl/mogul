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

        /// <summary>
        /// The centre of the venue's full footprint on the map (x, z), when it has one; guests walk to it. Venues added
        /// without a position (tests, older saves) have none.
        /// </summary>
        public Unity.Mathematics.float2? Position { get; internal set; }

        /// <summary>The venue's rotation about the vertical axis in degrees, clockwise seen from above (Unity Y rotation).</summary>
        public float YawDegrees { get; internal set; }

        /// <summary>The floor (deck) height of the venue in metres; 0 when unknown.</summary>
        public float FloorHeight { get; internal set; }

        /// <summary>The full footprint as a map rectangle; null without a position.</summary>
        public Mogul.Simulation.Lifts.OrientedRect? Footprint =>
            Position.HasValue ? VenueFootprint.Rect(Design, Position.Value, YawDegrees) : (Mogul.Simulation.Lifts.OrientedRect?)null;
    }

    /// <summary>The food and drink venues in one game, in build order.</summary>
    public sealed class VenueRegistry
    {
        private readonly List<BuiltVenue> _all = new List<BuiltVenue>();

        internal int NextId { get; set; } = 1;

        public IReadOnlyList<BuiltVenue> All => _all;

        /// <summary>The full footprints of the venues that have a position (other buildings may not overlap them).</summary>
        public IReadOnlyList<Mogul.Simulation.Buildings.BuildingFootprint> Footprints
        {
            get
            {
                var list = new List<Mogul.Simulation.Buildings.BuildingFootprint>(_all.Count);
                foreach (var v in _all)
                {
                    if (v.Position.HasValue)
                    {
                        list.Add(new Mogul.Simulation.Buildings.BuildingFootprint(v.Position.Value, v.YawDegrees, v.Design.FullFootprint));
                    }
                }

                return list;
            }
        }

        /// <summary>Moves a venue to a new spot (game-play-demolish-move-structures).</summary>
        internal void Relocate(int id, Unity.Mathematics.float2 centre, float yawDegrees, float floorHeight)
        {
            var v = Find(id);
            if (v == null)
            {
                return;
            }

            v.Position = centre;
            v.YawDegrees = yawDegrees;
            v.FloorHeight = floorHeight;
        }

        public int Count => _all.Count;

        public BuiltVenue Find(int id) => _all.Find(v => v.Id == id);

        /// <summary>Removes the entry with id <paramref name="id"/> (game-play-demolish-move-structures design §6); its id is not given out again.</summary>
        internal bool Remove(int id) => _all.RemoveAll(x => x.Id == id) > 0;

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
