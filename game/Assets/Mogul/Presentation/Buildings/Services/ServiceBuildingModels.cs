using System;
using Mogul.Simulation.Services;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>A garage door opening on a building's front wall, in the building frame (front +Z).</summary>
    public readonly struct ServiceDoor
    {
        public ServiceDoor(float centreX, float width, float height, float wallZ)
        {
            CentreX = centreX;
            Width = width;
            Height = height;
            WallZ = wallZ;
        }

        /// <summary>Centre of the opening along X.</summary>
        public float CentreX { get; }

        public float Width { get; }

        /// <summary>From the floor (Y 0) up.</summary>
        public float Height { get; }

        /// <summary>Z of the front wall the door sits in.</summary>
        public float WallZ { get; }
    }

    /// <summary>
    /// What the service building models were built to (art/blender/buildings/services/build_services.py, converted to
    /// the Unity frame: Blender −Y front becomes +Z): the garage door openings, the wall rectangles and the
    /// service-building-models spec limits. The editor asset tests and the play-mode tests measure the meshes
    /// against these.
    /// </summary>
    public static class ServiceBuildingModels
    {
        /// <summary>Spec minimum door size (width, height) per building; none for the Medical centre.</summary>
        public static Vector2 MinDoor(ServiceBuildingKind kind) => kind switch
        {
            ServiceBuildingKind.MaintenanceGarage => new Vector2(5.5f, 4.5f),
            ServiceBuildingKind.RescueStation => new Vector2(3.5f, 2.8f),
            _ => Vector2.zero,
        };

        /// <summary>The garage doors of a building, left to right.</summary>
        public static ServiceDoor[] Doors(ServiceBuildingKind kind) => kind switch
        {
            ServiceBuildingKind.MaintenanceGarage => new[] { new ServiceDoor(-4f, 5.8f, 5f, 0.8f), new ServiceDoor(4f, 5.8f, 5f, 0.8f) },
            ServiceBuildingKind.RescueStation => new[] { new ServiceDoor(0f, 4f, 3f, 1.6f) },
            ServiceBuildingKind.MedicalCentre => Array.Empty<ServiceDoor>(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        /// <summary>The outer wall rectangle (min X, min Z, max X, max Z) for the roof-overhang check.</summary>
        public static Rect Walls(ServiceBuildingKind kind) => kind switch
        {
            ServiceBuildingKind.MaintenanceGarage => Rect.MinMaxRect(-7.3f, -12.4f, 7.3f, 0.8f),
            ServiceBuildingKind.RescueStation => Rect.MinMaxRect(-5.4f, -7.2f, 5.4f, 1.6f),
            ServiceBuildingKind.MedicalCentre => Rect.MinMaxRect(-9.3f, -7.2f, 9.3f, 3.5f),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        /// <summary>The largest roof overhang past the walls (service-building-models spec).</summary>
        public const float MaxOverhangM = 1.2f;

        /// <summary>LOD0 triangle budget including the Heavy cap; LOD1 within 30% of it, the impostor within 12.</summary>
        public static int TriangleBudget(ServiceBuildingKind kind) => kind == ServiceBuildingKind.MaintenanceGarage ? 14000 : 10000;

        /// <summary>LOD0 triangle budget of a vehicle, lamp object included (service-vehicle-models spec, look-and-feel §5); LOD1 within 30% of it.</summary>
        public static int TriangleBudget(ServiceVehicleKind kind) => kind switch
        {
            ServiceVehicleKind.PisteGroomer => 8000,
            ServiceVehicleKind.WinchGroomer => 9000,
            ServiceVehicleKind.Snowmobile => 2500,
            _ => 3500,
        };
    }
}
