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

        [Tooltip("The lamp lens objects of every level (<Name>_Lamps_LODn), game-art-detail-service-vehicles design 5.")]
        [SerializeField] private Renderer[] _lamps = System.Array.Empty<Renderer>();
        [Tooltip("The lamps' unlit material: the shared detail material.")]
        [SerializeField] private Material _lampsOff;
        [Tooltip("The lamps' lit material: the shared VehicleLamp material.")]
        [SerializeField] private Material _lampsOn;
        [SerializeField] private Transform _seat;
        [SerializeField] private Transform _hitch;
        [SerializeField] private Transform _load;

        private bool _lampsLit;

        /// <summary>The lamp lens renderers on both levels of detail.</summary>
        public Renderer[] Lamps => _lamps;

        /// <summary>Whether the lamp lenses glow (<see cref="SetLamps"/>).</summary>
        public bool LampsLit => _lampsLit;

        /// <summary>The top centre of the (front) seat, where a seated rider's bench goes; null on groomers.</summary>
        public Transform Seat => _seat;

        /// <summary>The snowmobile's rear hitch; null on groomers.</summary>
        public Transform Hitch => _hitch;

        /// <summary>The floor of the rescue sled's tub at its open head end, where a carried visitor lies; null without a sled.</summary>
        public Transform Load => _load;

        /// <summary>Sets up the lamp objects, their two shared materials and the marker points (prefab builder, tests).</summary>
        public void ConfigureParts(Renderer[] lamps, Material off, Material on, Transform seat, Transform hitch, Transform load)
        {
            _lamps = lamps ?? System.Array.Empty<Renderer>();
            _lampsOff = off;
            _lampsOn = on;
            _seat = seat;
            _hitch = hitch;
            _load = load;
        }

        /// <summary>
        /// Lights or unlights the lamp lenses (service-vehicle-models "Lamps on the vehicle models"): swaps the lamp
        /// objects' shared material between the shared detail material and the shared VehicleLamp material on every
        /// level, so all vehicles keep sharing materials. Adds no real-time light.
        /// </summary>
        public void SetLamps(bool lit)
        {
            _lampsLit = lit;
            var material = lit ? _lampsOn : _lampsOff;
            if (material == null)
            {
                return;
            }

            foreach (var lamp in _lamps)
            {
                if (lamp != null && lamp.sharedMaterial != material)
                {
                    lamp.sharedMaterial = material;
                }
            }
        }
    }
}
