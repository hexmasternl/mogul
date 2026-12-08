using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Lodging
{
    /// <summary>A chalet, guesthouse or hostel built in the game, with the placement it was built from (design §1).</summary>
    public sealed class BuiltLodging
    {
        public BuiltLodging(int id, string designId, float2 centre, float yawDegrees, float floorAltitude, PoleSpec[] poles)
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

        public LodgingDesign Design => LodgingCatalogue.Get(DesignId);

        public float2 Centre { get; }

        public float YawDegrees { get; }

        /// <summary>Altitude of the bottom of the lowest level.</summary>
        public float FloorAltitude { get; }

        public PoleSpec[] Poles { get; }

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, Design.FootprintM);
    }

    /// <summary>The lodging buildings of one game (all three types), in build order, and their footprints.</summary>
    public sealed class LodgingRegistry
    {
        private readonly List<BuiltLodging> _all = new List<BuiltLodging>();
        private readonly List<BuildingFootprint> _footprints = new List<BuildingFootprint>();
        private int _nextId = 1;

        /// <summary>The id the next building gets; a restored game sets it so ids continue where the save left them.</summary>
        internal int NextId
        {
            get => _nextId;
            set => _nextId = value;
        }

        public IReadOnlyList<BuiltLodging> All => _all;

        public IReadOnlyList<BuildingFootprint> Footprints => _footprints;

        public int Count => _all.Count;

        /// <summary>The building with id <paramref name="id"/>; null when none.</summary>
        public BuiltLodging Find(int id) => _all.Find(a => a.Id == id);

        /// <summary>Adds a building from a valid placement and gives it the next id.</summary>
        public BuiltLodging Add(string designId, float2 centre, float yawDegrees, in ApartmentPlacementResult placement) =>
            Restore(_nextId, designId, centre, yawDegrees, placement.FloorAltitude, placement.Poles);

        /// <summary>Adds a building with a known id (loading a save); later ids continue after the highest.</summary>
        internal BuiltLodging Restore(int id, string designId, float2 centre, float yawDegrees, float floorAltitude, PoleSpec[] poles)
        {
            var lodging = new BuiltLodging(id, designId, centre, yawDegrees, floorAltitude, poles);
            _all.Add(lodging);
            _footprints.Add(lodging.Footprint);
            if (id >= _nextId)
            {
                _nextId = id + 1;
            }

            return lodging;
        }
    }
}
