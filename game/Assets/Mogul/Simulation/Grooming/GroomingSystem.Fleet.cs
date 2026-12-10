using System.Collections.Generic;
using Mogul.Simulation.Services;

namespace Mogul.Simulation.Grooming
{
    /// <summary>The groomer fleet (design §3): 2 groomers per maintenance garage, pooled over all garages.</summary>
    public sealed partial class GroomingSystem
    {
        /// <summary>Groomer kinds that are not standard, by (garage id, index); a garage's groomers start standard.</summary>
        private readonly Dictionary<(int GarageId, int Index), GroomerKind> _kinds = new Dictionary<(int, int), GroomerKind>();

        /// <summary>Every groomer of every maintenance garage, in garage id then index order.</summary>
        public List<Groomer> Fleet()
        {
            var fleet = new List<Groomer>();
            var garages = new List<BuiltServiceBuilding>();
            foreach (var b in _session.ServiceBuildings.All)
            {
                if (b.Design.Kind == ServiceBuildingKind.MaintenanceGarage)
                {
                    garages.Add(b);
                }
            }

            garages.Sort((a, b) => a.Id.CompareTo(b.Id));
            foreach (var garage in garages)
            {
                fleet.AddRange(GroomersAt(garage));
            }

            return fleet;
        }

        /// <summary>The groomers of garage <paramref name="garageId"/> (empty when it is no maintenance garage).</summary>
        public List<Groomer> GroomersAt(int garageId)
        {
            var garage = _session.ServiceBuildings.Find(garageId);
            return garage == null || garage.Design.Kind != ServiceBuildingKind.MaintenanceGarage ? new List<Groomer>() : GroomersAt(garage);
        }

        /// <summary>The kind of groomer <paramref name="index"/> of garage <paramref name="garageId"/>.</summary>
        public GroomerKind KindOf(int garageId, int index) => _kinds.TryGetValue((garageId, index), out var k) ? k : GroomerKind.Standard;

        private List<Groomer> GroomersAt(BuiltServiceBuilding garage)
        {
            var list = new List<Groomer>();
            var index = 0;
            foreach (var v in garage.Vehicles)
            {
                if (v.Kind != ServiceVehicleKind.PisteGroomer)
                {
                    continue;
                }

                var home = garage.SpotPosition(v.ParkingSpot, out _);
                list.Add(new Groomer(garage.Id, index, v.Id, KindOf(garage.Id, index), home));
                index++;
            }

            return list;
        }
    }
}
