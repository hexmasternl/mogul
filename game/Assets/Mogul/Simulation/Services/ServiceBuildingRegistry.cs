using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Unity.Mathematics;

namespace Mogul.Simulation.Services
{
    /// <summary>
    /// A vehicle that came with a service building (design §5). Its id is unique in the game, so later systems
    /// (grooming, rescue) can address one vehicle; it is parked at <see cref="ParkingSpot"/> of its building.
    /// </summary>
    public sealed class BuiltVehicle
    {
        public BuiltVehicle(int id, ServiceVehicleKind kind, int parkingSpot)
        {
            Id = id;
            Kind = kind;
            ParkingSpot = parkingSpot;
        }

        public int Id { get; }

        public ServiceVehicleKind Kind { get; }

        /// <summary>Index into the building design's <see cref="ServiceBuildingDesign.Vehicles"/>.</summary>
        public int ParkingSpot { get; }
    }

    /// <summary>A service building built in the game, with its vehicles.</summary>
    public sealed class BuiltServiceBuilding
    {
        private readonly List<BuiltVehicle> _vehicles;

        public BuiltServiceBuilding(int id, string designId, float2 centre, float yawDegrees, float floorAltitude, BuiltVehicle[] vehicles)
        {
            Id = id;
            DesignId = designId;
            Centre = centre;
            YawDegrees = yawDegrees;
            FloorAltitude = floorAltitude;
            _vehicles = new List<BuiltVehicle>(vehicles ?? Array.Empty<BuiltVehicle>());
        }

        public int Id { get; }

        public string DesignId { get; }

        public ServiceBuildingDesign Design => ServiceBuildingCatalogue.Get(DesignId);

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        /// <summary>Altitude of the floor and forecourt.</summary>
        public float FloorAltitude { get; private set; }

        /// <summary>The included vehicles in parking-spot order, then the vehicles added later (hired mechanics' snowmobiles).</summary>
        public IReadOnlyList<BuiltVehicle> Vehicles => _vehicles;

        public BuildingFootprint Footprint => new BuildingFootprint(Centre, YawDegrees, Design.FootprintM);

        /// <summary>Puts the building at a new spot, keeping its id and state (game-play-demolish-move-structures design §8).</summary>
        internal void MoveTo(float2 centre, float yawDegrees, float floorAltitude)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            FloorAltitude = floorAltitude;
        }

        /// <summary>The vehicle with id <paramref name="vehicleId"/>; null when the building has none.</summary>
        public BuiltVehicle FindVehicle(int vehicleId) => _vehicles.Find(v => v.Id == vehicleId);

        /// <summary>Where parking spot <paramref name="spot"/> lies on the map, and the heading parked there (degrees clockwise from +Z).</summary>
        public float2 SpotPosition(int spot, out float headingDegrees)
        {
            var local = ServiceBuildingCatalogue.SpotOf(Design, spot);
            headingDegrees = YawDegrees + local.YawDegrees;
            math.sincos(math.radians(YawDegrees), out var s, out var c);
            var p = local.Position;
            return Centre + new float2(p.x * c + p.y * s, -p.x * s + p.y * c);
        }

        internal void AddVehicle(BuiltVehicle vehicle) => _vehicles.Add(vehicle);

        internal bool RemoveVehicle(int vehicleId) => _vehicles.RemoveAll(v => v.Id == vehicleId) > 0;
    }

    /// <summary>The service buildings built in one game, in build order, and their footprints for the overlap checks.</summary>
    public sealed class ServiceBuildingRegistry
    {
        private readonly List<BuiltServiceBuilding> _all = new List<BuiltServiceBuilding>();
        private readonly List<BuildingFootprint> _footprints = new List<BuildingFootprint>();
        private int _nextId = 1;
        private int _nextVehicleId = 1;

        /// <summary>The id the next building gets.</summary>
        internal int NextId
        {
            get => _nextId;
            set => _nextId = value;
        }

        /// <summary>The id the next vehicle gets; ids are unique across all buildings of the game.</summary>
        internal int NextVehicleId
        {
            get => _nextVehicleId;
            set => _nextVehicleId = value;
        }

        public IReadOnlyList<BuiltServiceBuilding> All => _all;

        public IReadOnlyList<BuildingFootprint> Footprints => _footprints;

        public int Count => _all.Count;

        /// <summary>Every vehicle of every building, in build order.</summary>
        public IEnumerable<BuiltVehicle> Vehicles
        {
            get
            {
                foreach (var building in _all)
                {
                    foreach (var vehicle in building.Vehicles)
                    {
                        yield return vehicle;
                    }
                }
            }
        }

        /// <summary>Adds a building from a valid placement, with one vehicle per parking spot of its design.</summary>
        public BuiltServiceBuilding Add(string designId, float2 centre, float yawDegrees, in ServiceBuildingPlacementResult placement)
        {
            var design = ServiceBuildingCatalogue.Get(designId);
            var vehicles = new BuiltVehicle[design.Vehicles.Count];
            for (var i = 0; i < vehicles.Length; i++)
            {
                vehicles[i] = new BuiltVehicle(_nextVehicleId++, design.Vehicles[i].Kind, i);
            }

            return Insert(new BuiltServiceBuilding(_nextId++, designId, centre, yawDegrees, placement.FloorAltitude, vehicles));
        }

        /// <summary>Adds a building as it was saved, keeping its ids; the next ids continue after the highest seen.</summary>
        internal BuiltServiceBuilding Restore(int id, string designId, float2 centre, float yawDegrees, float floorAltitude, BuiltVehicle[] vehicles)
        {
            ServiceBuildingCatalogue.Get(designId); // an unknown design fails here, not later in a presenter
            _nextId = Math.Max(_nextId, id + 1);
            foreach (var v in vehicles)
            {
                _nextVehicleId = Math.Max(_nextVehicleId, v.Id + 1);
            }

            return Insert(new BuiltServiceBuilding(id, designId, centre, yawDegrees, floorAltitude, vehicles));
        }

        /// <summary>Adds a vehicle (a hired mechanic's snowmobile) to <paramref name="building"/> at <paramref name="spot"/>, with a new id.</summary>
        internal BuiltVehicle AddVehicle(BuiltServiceBuilding building, ServiceVehicleKind kind, int spot)
        {
            var vehicle = new BuiltVehicle(_nextVehicleId++, kind, spot);
            building.AddVehicle(vehicle);
            return vehicle;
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
        public BuiltServiceBuilding Find(int id) => _all.Find(b => b.Id == id);

        private BuiltServiceBuilding Insert(BuiltServiceBuilding building)
        {
            _all.Add(building);
            _footprints.Add(building.Footprint);
            return building;
        }
    }
}
