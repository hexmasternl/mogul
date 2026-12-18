using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Apartments
{
    /// <summary>An apartment built in the game, with the placement it was built from (game-play-build-appartments design §1).</summary>
    public sealed class BuiltApartment
    {
        public BuiltApartment(int id, string designId, float2 centre, float yawDegrees, float floorAltitude, PoleSpec[] poles)
        {
            Id = id;
            DesignId = designId;
            Centre = centre;
            YawDegrees = yawDegrees;
            FloorAltitude = floorAltitude;
            Poles = poles ?? System.Array.Empty<PoleSpec>();
        }

        public int Id { get; }

        public string DesignId { get; }

        public ApartmentDesign Design => ApartmentCatalogue.Get(DesignId);

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        public float FloorAltitude { get; private set; }

        public PoleSpec[] Poles { get; }

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, Design.FootprintM);

        /// <summary>Puts the building at a new spot, keeping its id and state (game-play-demolish-move-structures design §8).</summary>
        internal void MoveTo(float2 centre, float yawDegrees, float floorAltitude)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            FloorAltitude = floorAltitude;
        }
    }

    /// <summary>The apartments built in one game, in build order, and their footprints for the overlap check.</summary>
    public sealed class ApartmentRegistry
    {
        private readonly List<BuiltApartment> _all = new List<BuiltApartment>();
        private readonly List<BuildingFootprint> _footprints = new List<BuildingFootprint>();
        private int _nextId = 1;

        /// <summary>The id the next apartment gets; a restored game sets it so ids continue where the save left them.</summary>
        internal int NextId
        {
            get => _nextId;
            set => _nextId = value;
        }

        public IReadOnlyList<BuiltApartment> All => _all;

        public IReadOnlyList<BuildingFootprint> Footprints => _footprints;

        public int Count => _all.Count;

        /// <summary>Removes the entry with id <paramref name="id"/> and its footprint (game-play-demolish-move-structures design §6); its id is not given out again.</summary>
        internal bool Remove(int id)
        {
            var i = _all.FindIndex(x => x.Id == id);
            if (i < 0)
            {
                return false;
            }

            _all.RemoveAt(i);
            _footprints.RemoveAt(i);
            return true;
        }

        /// <summary>Moves entry <paramref name="id"/> to a new spot and updates its footprint, keeping its id and state (design §8).</summary>
        internal bool Relocate(int id, float2 centre, float yawDegrees, float floorAltitude)
        {
            var i = _all.FindIndex(x => x.Id == id);
            if (i < 0)
            {
                return false;
            }

            _all[i].MoveTo(centre, yawDegrees, floorAltitude);
            _footprints[i] = _all[i].Footprint;
            return true;
        }

        /// <summary>The apartment with id <paramref name="id"/>; null when none.</summary>
        public BuiltApartment Find(int id) => _all.Find(a => a.Id == id);

        /// <summary>Adds an apartment from a valid placement and gives it the next id.</summary>
        public BuiltApartment Add(string designId, float2 centre, float yawDegrees, in ApartmentPlacementResult placement)
        {
            var apartment = new BuiltApartment(_nextId++, designId, centre, yawDegrees, placement.FloorAltitude, placement.Poles);
            _all.Add(apartment);
            _footprints.Add(apartment.Footprint);
            return apartment;
        }
    }
}
