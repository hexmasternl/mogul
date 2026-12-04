using Mogul.Simulation.Services;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// One parked service vehicle (design §6): a plain prefab instance with a LODGroup that culls it once it is a
    /// few pixels tall. It is not a snow view (vehicles in use carry no snow). Spawned by its building at a parking
    /// spot; <see cref="VehicleId"/> is the session's vehicle id (0 for previews and galleries).
    /// </summary>
    public sealed class ServiceVehicleView : MonoBehaviour
    {
        [Tooltip("Stable vehicle kind id, e.g. vehicle.piste-groomer.")]
        [SerializeField] private string _kindId;
        [SerializeField] private int _vehicleId;
        [SerializeField] private int _parkingSpot = -1;

        public string KindId => _kindId;

        public ServiceVehicleKind Kind => ServiceVehicles.Parse(_kindId);

        /// <summary>The session's id of this vehicle (<see cref="BuiltVehicle.Id"/>), 0 when it is not a built vehicle.</summary>
        public int VehicleId => _vehicleId;

        /// <summary>Index of the parking spot in the building design, -1 when not parked at a building.</summary>
        public int ParkingSpot => _parkingSpot;

        /// <summary>Sets up a view in code (prefab builder, tests).</summary>
        public void Configure(ServiceVehicleKind kind) => _kindId = ServiceVehicles.IdOf(kind);

        /// <summary>Links the instance to a vehicle record and its parking spot.</summary>
        public void Assign(int vehicleId, int parkingSpot)
        {
            _vehicleId = vehicleId;
            _parkingSpot = parkingSpot;
        }
    }
}
