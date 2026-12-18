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

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        /// <summary>Altitude of the floor and forecourt.</summary>
        public float FloorAltitude { get; private set; }

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, Design.FootprintM);

        /// <summary>Puts the building at a new spot, keeping its id and state (game-play-demolish-move-structures design §8).</summary>
        internal void MoveTo(float2 centre, float yawDegrees, float floorAltitude)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            FloorAltitude = floorAltitude;
        }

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
