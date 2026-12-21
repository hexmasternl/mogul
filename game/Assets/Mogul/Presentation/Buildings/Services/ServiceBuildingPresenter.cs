using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// Shows the game session's service buildings (design §6): a <see cref="ServiceBuildingView"/> from the prefab set
    /// for every building built (on <see cref="GameSession.ServiceBuildingBuilt"/> and, for a loaded game, for every
    /// building already in the registry) at its centre, yaw and floor altitude with its plinth, and its vehicles at
    /// their parking spots. The trees a build cleared are taken off the terrain (removing a tree twice is harmless,
    /// so this and the other presenters can all listen).
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class ServiceBuildingPresenter : MonoBehaviour
    {
        [SerializeField] private ServiceBuildingPrefabSet _prefabs;
        [Tooltip("The parked vehicles; defaults to the building prefab set's vehicles.")]
        [SerializeField] private ServiceVehiclePrefabSet _vehicles;
        [SerializeField] private SimulationRunner _runner;

        private readonly List<ServiceBuildingView> _views = new List<ServiceBuildingView>();
        private readonly List<ParkingLotView> _lots = new List<ParkingLotView>();
        private GameSession _session;

        public ServiceBuildingPrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
        }

        public ServiceVehiclePrefabSet Vehicles
        {
            get => _vehicles != null ? _vehicles : _prefabs != null ? _prefabs.Vehicles : null;
            set => _vehicles = value;
        }

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        public IReadOnlyList<ServiceBuildingView> Views => _views;

        /// <summary>The parking lots shown (game-play-visitor-spawning 3.2).</summary>
        public IReadOnlyList<ParkingLotView> Lots => _lots;

        /// <summary>Roads, cars, stops and buses (game-play-parking-roads-shuttle).</summary>
        public Mogul.Presentation.Infrastructure.InfrastructurePresenter Infrastructure { get; private set; }

        /// <summary>The view of a built building, or null.</summary>
        public ServiceBuildingView ViewOf(int buildingId)
        {
            foreach (var view in _views)
            {
                if (view != null && view.BuildingId == buildingId)
                {
                    return view;
                }
            }

            return null;
        }

        private void Start() => Attach();

        /// <summary>Hooks onto the runner's session (safe to call again; Start does it).</summary>
        public void Attach()
        {
            if (_runner == null)
            {
                _runner = FindFirstObjectByType<SimulationRunner>();
            }

            var session = _runner != null ? _runner.EnsureSession() : null;
            if (session == null || session == _session)
            {
                return;
            }

            Detach();
            _session = session;
            _session.ServiceBuildingBuilt += OnBuilt;
            _session.TreesCleared += OnTreesCleared;
            _session.Maintenance.MechanicHired += OnMechanicsChanged;
            _session.Maintenance.MechanicDismissed += OnMechanicsChanged;
            foreach (var building in _session.ServiceBuildings.All)
            {
                OnBuilt(building);
            }

            _session.ParkingLotBuilt += OnLotBuilt;
            if (Infrastructure == null)
            {
                Infrastructure = Mogul.Presentation.Infrastructure.InfrastructurePresenter.Attach(transform, _session);
            }
            else
            {
                Infrastructure.Bind(_session);
            }

            foreach (var lot in _session.ParkingLots.All)
            {
                OnLotBuilt(lot);
            }
        }

        private void OnLotBuilt(Mogul.Simulation.Visitors.BuiltParkingLot lot)
        {
            var view = ParkingLotView.Create(transform, lot.Type.Name + " " + lot.Id);
            view.LotId = lot.Id;
            view.Build(_session.Field, _session.Profile, lot.Centre, lot.YawDegrees, lot.SizeM);
            // Lamps on all night like an accommodation entrance (game-art-detail-infrastructure 7.1); previews stay dark.
            view.SetNightLight(Lighting.NightLightRenderers.ValueOf(Simulation.Lighting.NightLightClass.Accommodation,
                Lighting.NightLightRenderers.ParkingLotFamily, lot.Id));
            _lots.Add(view);
        }

        private void Detach()
        {
            if (_session == null)
            {
                return;
            }

            _session.ServiceBuildingBuilt -= OnBuilt;
            _session.ParkingLotBuilt -= OnLotBuilt;
            _session.TreesCleared -= OnTreesCleared;
            _session.Maintenance.MechanicHired -= OnMechanicsChanged;
            _session.Maintenance.MechanicDismissed -= OnMechanicsChanged;
            _session = null;
        }

        private void OnBuilt(BuiltServiceBuilding building)
        {
            var prefab = _prefabs != null ? _prefabs.Get(building.DesignId) : null;
            if (prefab == null)
            {
                Debug.LogError($"No prefab for service building design '{building.DesignId}'.", this);
                return;
            }

            var view = Instantiate(prefab, transform);
            view.name = $"{building.Design.Name} {building.Id}";
            view.BuildingId = building.Id;
            // The registry keeps the floor, not the ground under it: sample the lowest ground for the plinth again.
            var minGround = _session.Field != null
                ? ServiceBuildingView.MinGroundAltitude(_session.Field, building.Design, building.Centre, building.YawDegrees)
                : building.FloorAltitude;
            view.PlaceAt(_session.Profile, building.Centre, building.YawDegrees, building.FloorAltitude, minGround);
            view.SpawnVehicles(Vehicles, building.Vehicles);
            AddPicks(view, building);
            _views.Add(view);
        }

        /// <summary>A hired or dismissed mechanic adds or removes a snowmobile on a garage's forecourt: park the vehicles again.</summary>
        private void OnMechanicsChanged(int mechanicId)
        {
            foreach (var building in _session.ServiceBuildings.All)
            {
                var view = ViewOf(building.Id);
                if (view != null && view.Vehicles.Count != building.Vehicles.Count)
                {
                    view.SpawnVehicles(Vehicles, building.Vehicles);
                    VehiclesChanged?.Invoke(building.Id);
                }
            }
        }

        /// <summary>Raised with the building id after its parked vehicles were spawned again.</summary>
        public event System.Action<int> VehiclesChanged;

        /// <summary>A pick box over the whole footprint, so a tap on the building selects it (design §6).</summary>
        private static void AddPicks(ServiceBuildingView view, BuiltServiceBuilding building)
        {
            var group = Selection.SelectionColliders.Group(view.transform, "Picks", Simulation.Viewing.SelectionKind.ServiceBuilding, building.Id);
            var size = building.Design.FootprintM;
            Selection.SelectionColliders.Box(group, "Footprint", view.transform.position + Vector3.up * 3f, building.YawDegrees, new Vector3(size.x, 6f, size.y));
        }

        private void OnTreesCleared(int[] trees)
        {
            var loader = _runner != null ? _runner.Loader : null;
            if (loader != null && loader.IsLoaded)
            {
                loader.RemoveTrees(trees);
            }
        }

        private void OnDestroy() => Detach();
    }
}
