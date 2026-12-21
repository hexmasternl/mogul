using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Session;
using UnityEngine;

namespace Mogul.Presentation.Buildings
{
    /// <summary>
    /// Shows the game session's apartments (game-play-build-appartments design §3): an <see cref="ApartmentView"/>
    /// from the prefab set for every apartment built, at the stored centre, yaw, floor altitude and poles, and the
    /// trees a build cleared taken off the terrain (removing a tree twice is harmless, so this and the lift
    /// presenter can both listen).
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class ApartmentPresenter : MonoBehaviour
    {
        [SerializeField] private ApartmentPrefabSet _prefabs;
        [SerializeField] private SimulationRunner _runner;

        private readonly List<ApartmentView> _views = new List<ApartmentView>();
        private GameSession _session;

        public ApartmentPrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
        }

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        public IReadOnlyList<ApartmentView> Views => _views;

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
            _session.ApartmentBuilt += OnApartmentBuilt;
            _session.TreesCleared += OnTreesCleared;
            foreach (var apartment in _session.Apartments.All)
            {
                OnApartmentBuilt(apartment);
            }
        }

        private void Detach()
        {
            if (_session == null)
            {
                return;
            }

            _session.ApartmentBuilt -= OnApartmentBuilt;
            _session.TreesCleared -= OnTreesCleared;
            _session = null;
        }

        private void OnApartmentBuilt(BuiltApartment apartment)
        {
            var prefab = _prefabs != null ? _prefabs.Get(apartment.DesignId) : null;
            if (prefab == null)
            {
                Debug.LogError($"No prefab for apartment design '{apartment.DesignId}'.", this);
                return;
            }

            var view = Instantiate(prefab, transform);
            view.name = $"Apartment {apartment.Id} ({apartment.DesignId})";
            view.PlaceAt(_session.Profile, apartment.Centre, apartment.YawDegrees, apartment.FloorAltitude, apartment.Poles);
            view.SetNightLights(Lighting.NightLightRenderers.ValueOf(Simulation.Lighting.NightLightClass.Accommodation,
                Lighting.NightLightRenderers.ApartmentFamily, apartment.Id));
            AddPicks(view.transform, apartment);
            _views.Add(view);
        }

        /// <summary>
        /// A pick box over the apartment's footprint and height, so a tap on it selects it (structure-details spec
        /// "Selecting any structure"; the same tap/drag rule as lifts and service buildings).
        /// </summary>
        private void AddPicks(Transform view, BuiltApartment apartment)
        {
            var group = Selection.SelectionColliders.Group(view, "Picks", Simulation.Viewing.SelectionKind.Apartment, apartment.Id);
            var size = apartment.Design.FootprintM;
            var height = apartment.Design.TotalLevels * 3f + 3f;
            var centre = Selection.SelectionColliders.World(_session.Profile, apartment.Centre, apartment.FloorAltitude + height * 0.5f);
            Selection.SelectionColliders.Box(group, "Footprint", centre, apartment.YawDegrees, new Vector3(size.x, height, size.y));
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
