using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Services
{
    /// <summary>
    /// The 3 service buildings (game-play-build-service-buildings design §1). Footprints include the forecourt, which
    /// lies toward +Z (the front) and holds the parked vehicles.
    /// </summary>
    public static class ServiceBuildingCatalogue
    {
        public const string MaintenanceGarageId = "service.maintenance-garage";
        public const string RescueStationId = "service.rescue-station";
        public const string MedicalCentreId = "service.medical-centre";

        private static readonly ServiceBuildingDesign[] Designs =
        {
            // 16 × 14 m hall at the back (z −13 … 1), 12 m forecourt (z 1 … 13). The two 6 m doors are centred at
            // x = ±4; a groomer stands in front of each, facing out.
            new ServiceBuildingDesign(MaintenanceGarageId, ServiceBuildingKind.MaintenanceGarage, "Maintenance garage",
                new float2(16f, 26f), false, new[]
                {
                    new ParkingSpot(ServiceVehicleKind.PisteGroomer, new float2(-4f, 7f), 0f),
                    new ParkingSpot(ServiceVehicleKind.PisteGroomer, new float2(4f, 7f), 0f),
                }),

            // 12 × 10 m building (z −8 … 2), 6 m forecourt (z 2 … 8). The sled combination is longer than the
            // forecourt is deep, so both stand side by side along the front, facing +X.
            new ServiceBuildingDesign(RescueStationId, ServiceBuildingKind.RescueStation, "Rescue station",
                new float2(12f, 16f), false, new[]
                {
                    new ParkingSpot(ServiceVehicleKind.Snowmobile, new float2(0f, 3.6f), 90f),
                    new ParkingSpot(ServiceVehicleKind.SnowmobileWithRescueSled, new float2(0f, 6.2f), 90f),
                }),

            // 20 × 12 m clinic (z −8 … 4), 4 m drop-off strip (z 4 … 8); no vehicles.
            new ServiceBuildingDesign(MedicalCentreId, ServiceBuildingKind.MedicalCentre, "Medical centre",
                new float2(20f, 16f), true, null),
        };

        /// <summary>
        /// The garage's four extra spots for hired mechanics' snowmobiles (game-play-lift-maintenance design §4), in the
        /// building frame, numbered after the design's own spots. Three stand nose-out in the lane between the two
        /// groomers (x = 0); the fourth stands at the forecourt's east edge beside the east groomer.
        /// </summary>
        public static readonly ParkingSpot[] MechanicSpots =
        {
            new ParkingSpot(ServiceVehicleKind.Snowmobile, new float2(0f, 2.9f), 0f),
            new ParkingSpot(ServiceVehicleKind.Snowmobile, new float2(0f, 7.0f), 0f),
            new ParkingSpot(ServiceVehicleKind.Snowmobile, new float2(0f, 11.1f), 0f),
            new ParkingSpot(ServiceVehicleKind.Snowmobile, new float2(7.35f, 7.0f), 0f),
        };

        /// <summary>
        /// Parking spot <paramref name="index"/> of <paramref name="design"/>: its own spots first, then (for the
        /// maintenance garage) <see cref="MechanicSpots"/>.
        /// </summary>
        public static ParkingSpot SpotOf(in ServiceBuildingDesign design, int index)
        {
            var own = design.Vehicles.Count;
            if (index < own)
            {
                return design.Vehicles[index];
            }

            if (design.Kind == ServiceBuildingKind.MaintenanceGarage && index - own < MechanicSpots.Length)
            {
                return MechanicSpots[index - own];
            }

            throw new System.ArgumentOutOfRangeException(nameof(index), index, design.Id + " has no parking spot " + index);
        }

        private static readonly Dictionary<string, ServiceBuildingDesign> ById = Index();

        /// <summary>Every design, in catalogue order: Maintenance garage, Rescue station, Medical centre.</summary>
        public static IReadOnlyList<ServiceBuildingDesign> All => Designs;

        public static ServiceBuildingDesign Get(string id) =>
            TryGet(id, out var design) ? design : throw new KeyNotFoundException($"No service building design '{id}'.");

        public static ServiceBuildingDesign Get(ServiceBuildingKind kind) => Designs[(int)kind];

        public static bool TryGet(string id, out ServiceBuildingDesign design)
        {
            if (id != null && ById.TryGetValue(id, out design))
            {
                return true;
            }

            design = default;
            return false;
        }

        private static Dictionary<string, ServiceBuildingDesign> Index()
        {
            var map = new Dictionary<string, ServiceBuildingDesign>();
            foreach (var d in Designs)
            {
                map.Add(d.Id, d);
            }

            return map;
        }
    }
}
