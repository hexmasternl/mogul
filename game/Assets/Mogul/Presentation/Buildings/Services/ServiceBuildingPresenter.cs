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
            foreach (var building in _session.ServiceBuildings.All)
            {
                OnBuilt(building);
            }
        }

        private void Detach()
        {
            if (_session == null)
            {
                return;
            }

            _session.ServiceBuildingBuilt -= OnBuilt;
            _session.TreesCleared -= OnTreesCleared;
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
            view.PlaceAt(building.Centre, building.YawDegrees, building.FloorAltitude, minGround);
            view.SpawnVehicles(Vehicles, building.Vehicles);
            _views.Add(view);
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
