using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.Retail
{
    /// <summary>A retail building built in the game (game-play-ski-rental-and-shop design §1).</summary>
    public sealed class BuiltRetail
    {
        public BuiltRetail(int id, string designId, float2 centre, float yawDegrees, float floorAltitude)
        {
            Id = id;
            DesignId = designId;
            Centre = centre;
            YawDegrees = yawDegrees;
            FloorAltitude = floorAltitude;
        }

        public int Id { get; }

        public string DesignId { get; }

        public RetailDesign Design => RetailCatalogue.Get(DesignId);

        public float2 Centre { get; }

        public float YawDegrees { get; }

        /// <summary>Altitude of the floor and forecourt.</summary>
        public float FloorAltitude { get; }

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, Design.FootprintM);

        /// <summary>The entrance on the map: the middle of the footprint's front edge.</summary>
        public float2 EntrancePosition => ServiceBuildingPlacement.ToWorld(Centre, YawDegrees, Design.Entrance);
    }

    /// <summary>The retail buildings built in one game, in build order, and their footprints for the overlap checks.</summary>
    public sealed class RetailRegistry
    {
        private readonly List<BuiltRetail> _all = new List<BuiltRetail>();
        private readonly List<BuildingFootprint> _footprints = new List<BuildingFootprint>();
        private int _nextId = 1;

        /// <summary>The id the next building gets.</summary>
        internal int NextId
        {
            get => _nextId;
            set => _nextId = value;
        }

        public IReadOnlyList<BuiltRetail> All => _all;

        public IReadOnlyList<BuildingFootprint> Footprints => _footprints;

        public int Count => _all.Count;

        /// <summary>Adds a building from a valid placement.</summary>
        public BuiltRetail Add(string designId, float2 centre, float yawDegrees, in ServiceBuildingPlacementResult placement)
        {
            RetailCatalogue.Get(designId);
            return Insert(new BuiltRetail(_nextId++, designId, centre, yawDegrees, placement.FloorAltitude));
        }

        /// <summary>Adds a building as it was saved, keeping its id; the next id continues after the highest seen.</summary>
        internal BuiltRetail Restore(int id, string designId, float2 centre, float yawDegrees, float floorAltitude)
        {
            RetailCatalogue.Get(designId); // an unknown design fails here, not later in a presenter
            _nextId = Math.Max(_nextId, id + 1);
            return Insert(new BuiltRetail(id, designId, centre, yawDegrees, floorAltitude));
        }

        /// <summary>The building with id <paramref name="id"/>; null when there is none.</summary>
        public BuiltRetail Find(int id) => _all.Find(b => b.Id == id);

        private BuiltRetail Insert(BuiltRetail building)
        {
            _all.Add(building);
            _footprints.Add(building.Footprint);
            return building;
        }
    }
}
