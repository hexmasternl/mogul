using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Services
{
    /// <summary>The three service buildings (service-building-catalogue spec).</summary>
    public enum ServiceBuildingKind
    {
        MaintenanceGarage,
        RescueStation,
        MedicalCentre,

        /// <summary>A parking lot for day visitors (game-play-visitor-spawning design §7; not in the service catalogue).</summary>
        ParkingLot,
    }

    /// <summary>The four service vehicle kinds (service-building-catalogue spec "Vehicle kinds"); new kinds go last, the values are stable.</summary>
    public enum ServiceVehicleKind
    {
        PisteGroomer,
        Snowmobile,
        SnowmobileWithRescueSled,

        /// <summary>A piste groomer with a winch for black slopes; only made by converting a piste groomer (game-play-piste-grooming).</summary>
        WinchGroomer,
    }

    /// <summary>Stable ids, player-facing names and parking sizes of the vehicle kinds.</summary>
    public static class ServiceVehicles
    {
        public const string PisteGroomerId = "vehicle.piste-groomer";
        public const string WinchGroomerId = "vehicle.winch-groomer";
        public const string SnowmobileId = "vehicle.snowmobile";
        public const string SnowmobileWithRescueSledId = "vehicle.snowmobile-rescue-sled";

        private static readonly ServiceVehicleKind[] Kinds =
        {
            ServiceVehicleKind.PisteGroomer, ServiceVehicleKind.WinchGroomer, ServiceVehicleKind.Snowmobile, ServiceVehicleKind.SnowmobileWithRescueSled,
        };

        /// <summary>Every kind, in catalogue order.</summary>
        public static IReadOnlyList<ServiceVehicleKind> All => Kinds;

        /// <summary>Stable id; never changes between game versions (saves refer to it).</summary>
        public static string IdOf(ServiceVehicleKind kind) => kind switch
        {
            ServiceVehicleKind.PisteGroomer => PisteGroomerId,
            ServiceVehicleKind.WinchGroomer => WinchGroomerId,
            ServiceVehicleKind.Snowmobile => SnowmobileId,
            ServiceVehicleKind.SnowmobileWithRescueSled => SnowmobileWithRescueSledId,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        /// <summary>The player-facing name.</summary>
        public static string NameOf(ServiceVehicleKind kind) => kind switch
        {
            ServiceVehicleKind.PisteGroomer => "Piste groomer",
            ServiceVehicleKind.WinchGroomer => "Winch groomer",
            ServiceVehicleKind.Snowmobile => "Snowmobile",
            ServiceVehicleKind.SnowmobileWithRescueSled => "Snowmobile with rescue sled",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        /// <summary>
        /// The largest the model may be (service-vehicle-models spec), width (X) × length (Z) in metres: a parking spot
        /// keeps this whole box inside the footprint. The sled combination is the longest snowmobile, a 0.8 m bar and
        /// the longest sled.
        /// </summary>
        public static float2 SizeOf(ServiceVehicleKind kind) => kind switch
        {
            ServiceVehicleKind.PisteGroomer or ServiceVehicleKind.WinchGroomer => new float2(5.5f, 9.5f),
            ServiceVehicleKind.Snowmobile => new float2(1.3f, 3.4f),
            ServiceVehicleKind.SnowmobileWithRescueSled => new float2(1.3f, 7.0f),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        public static bool TryParse(string id, out ServiceVehicleKind kind)
        {
            foreach (var k in Kinds)
            {
                if (IdOf(k) == id)
                {
                    kind = k;
                    return true;
                }
            }

            kind = default;
            return false;
        }

        public static ServiceVehicleKind Parse(string id) =>
            TryParse(id, out var kind) ? kind : throw new KeyNotFoundException($"No service vehicle kind '{id}'.");
    }

    /// <summary>Where one included vehicle stands, in the building's frame (origin at the footprint centre, front +Z).</summary>
    public readonly struct ParkingSpot
    {
        public ParkingSpot(ServiceVehicleKind kind, float2 position, float yawDegrees)
        {
            Kind = kind;
            Position = position;
            YawDegrees = yawDegrees;
        }

        public ServiceVehicleKind Kind { get; }

        /// <summary>The vehicle's centre in the building frame (X width, Z depth), metres.</summary>
        public float2 Position { get; }

        /// <summary>Heading relative to the building, clockwise from above; 0 faces out of the front (+Z).</summary>
        public float YawDegrees { get; }
    }

    /// <summary>One of the 3 service building designs: game rules only, no link to models or prefabs.</summary>
    public readonly struct ServiceBuildingDesign : IEquatable<ServiceBuildingDesign>
    {
        private readonly ParkingSpot[] _vehicles;

        public ServiceBuildingDesign(string id, ServiceBuildingKind kind, string name, float2 footprintM, bool valleyOnly, ParkingSpot[] vehicles)
        {
            Id = id;
            Kind = kind;
            Name = name;
            FootprintM = footprintM;
            ValleyOnly = valleyOnly;
            _vehicles = vehicles ?? Array.Empty<ParkingSpot>();
        }

        /// <summary>Stable id, e.g. <c>service.rescue-station</c>; never changes between game versions.</summary>
        public string Id { get; }

        public ServiceBuildingKind Kind { get; }

        /// <summary>The player-facing name.</summary>
        public string Name { get; }

        /// <summary>Width along X × depth along Z in metres, forecourt included (the forecourt is toward +Z).</summary>
        public float2 FootprintM { get; }

        /// <summary>True when the building may only stand in the valley; otherwise anywhere on the map.</summary>
        public bool ValleyOnly { get; }

        /// <summary>The included vehicles, one parking spot each.</summary>
        public IReadOnlyList<ParkingSpot> Vehicles => _vehicles ?? Array.Empty<ParkingSpot>();

        public bool Equals(ServiceBuildingDesign other) => Id == other.Id;

        public override bool Equals(object obj) => obj is ServiceBuildingDesign other && Equals(other);

        public override int GetHashCode() => Id != null ? Id.GetHashCode() : 0;

        public override string ToString() => Id;
    }
}
