using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.Amenities
{
    /// <summary>An amenity built in the game (game-play-guest-amenities design §1).</summary>
    public sealed class BuiltAmenity
    {
        public BuiltAmenity(int id, string designId, float2 centre, float yawDegrees, float floorAltitude)
        {
            Id = id;
            DesignId = designId;
            Centre = centre;
            YawDegrees = yawDegrees;
            FloorAltitude = floorAltitude;
        }

        public int Id { get; }

        public string DesignId { get; }

        public AmenityDesign Design => AmenityCatalogue.Get(DesignId);

        public AmenityKind Kind => Design.Kind;

        public float2 Centre { get; }

        public float YawDegrees { get; }

        /// <summary>Altitude of the floor (the plinth top).</summary>
        public float FloorAltitude { get; }

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, Design.FootprintM);

        /// <summary>The entrance on the map: the middle of the footprint's front edge.</summary>
        public float2 EntrancePosition => ServiceBuildingPlacement.ToWorld(Centre, YawDegrees, Design.Entrance);
    }

    /// <summary>The amenities built in one game, in build order, and their footprints for the overlap checks.</summary>
    public sealed class AmenityRegistry
    {
        private readonly List<BuiltAmenity> _all = new List<BuiltAmenity>();
        private readonly List<BuildingFootprint> _footprints = new List<BuildingFootprint>();
        private int _nextId = 1;

        /// <summary>The id the next amenity gets.</summary>
        internal int NextId
        {
            get => _nextId;
            set => _nextId = value;
        }

        public IReadOnlyList<BuiltAmenity> All => _all;

        public IReadOnlyList<BuildingFootprint> Footprints => _footprints;

        public int Count => _all.Count;

        /// <summary>Raised after an amenity is added or restored.</summary>
        public event Action Changed;

        /// <summary>Adds an amenity from a valid placement.</summary>
        public BuiltAmenity Add(string designId, float2 centre, float yawDegrees, in ServiceBuildingPlacementResult placement)
        {
            AmenityCatalogue.Get(designId);
            return Insert(new BuiltAmenity(_nextId++, designId, centre, yawDegrees, placement.FloorAltitude));
        }

        /// <summary>Adds an amenity as it was saved, keeping its id; the next id continues after the highest seen.</summary>
        internal BuiltAmenity Restore(int id, string designId, float2 centre, float yawDegrees, float floorAltitude)
        {
            AmenityCatalogue.Get(designId);
            _nextId = Math.Max(_nextId, id + 1);
            return Insert(new BuiltAmenity(id, designId, centre, yawDegrees, floorAltitude));
        }

        /// <summary>The amenity with id <paramref name="id"/>; null when there is none.</summary>
        public BuiltAmenity Find(int id) => _all.Find(b => b.Id == id);

        /// <summary>How many amenities of <paramref name="kind"/> are built.</summary>
        public int CountOf(AmenityKind kind)
        {
            var n = 0;
            for (var i = 0; i < _all.Count; i++)
            {
                if (_all[i].Kind == kind)
                {
                    n++;
                }
            }

            return n;
        }

        private BuiltAmenity Insert(BuiltAmenity amenity)
        {
            _all.Add(amenity);
            _footprints.Add(amenity.Footprint);
            Changed?.Invoke();
            return amenity;
        }
    }
}
