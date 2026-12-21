using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Session;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Lodging
{
    /// <summary>
    /// Shows the game session's chalets, guesthouses and hostels (game-play-chalets-guesthouses-hostels task 3.4): a
    /// <see cref="LodgingModelView"/> from the prefab set for every building, at its stored centre, yaw, floor altitude
    /// and poles, with a pick box so a tap selects it (<see cref="Simulation.Viewing.SelectionKind.Lodging"/>). Snow
    /// levels come from the building snow presenter, which every non-preview view registers with. Trees cleared by a
    /// build are taken off the terrain by the apartment presenter, which listens to every <c>TreesCleared</c>.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class LodgingPresenter : MonoBehaviour
    {
        [SerializeField] private LodgingPrefabSet _prefabs;
        [SerializeField] private SimulationRunner _runner;

        private readonly List<LodgingModelView> _views = new List<LodgingModelView>();
        private readonly Dictionary<int, LodgingModelView> _byId = new Dictionary<int, LodgingModelView>();
        private GameSession _session;

        public LodgingPrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
        }

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        public IReadOnlyList<LodgingModelView> Views => _views;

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
            _session.LodgingBuilt += OnLodgingBuilt;
            foreach (var lodging in _session.Lodging.All)
            {
                OnLodgingBuilt(lodging);
            }
        }

        private void Detach()
        {
            if (_session == null)
            {
                return;
            }

            _session.LodgingBuilt -= OnLodgingBuilt;
            _session = null;
        }

        /// <summary>The view of lodging building <paramref name="id"/>, or null.</summary>
        public LodgingModelView ViewOf(int id) => _byId.TryGetValue(id, out var v) ? v : null;

        private void OnLodgingBuilt(BuiltLodging lodging)
        {
            var prefab = _prefabs != null ? _prefabs.Get(lodging.DesignId) : null;
            if (prefab == null)
            {
                Debug.LogError($"No prefab for lodging design '{lodging.DesignId}'.", this);
                return;
            }

            var view = Instantiate(prefab, transform);
            view.name = $"Lodging {lodging.Id} ({lodging.DesignId})";
            view.PlaceAt(_session.Profile, lodging.Centre, lodging.YawDegrees, lodging.FloorAltitude, lodging.Poles);
            view.SetNightLights(Lighting.NightLightRenderers.ValueOf(Simulation.Lighting.NightLightClass.Accommodation,
                Lighting.NightLightRenderers.LodgingFamily, lodging.Id));
            AddPicks(view.transform, lodging);
            _views.Add(view);
            _byId[lodging.Id] = view;
        }

        /// <summary>A pick box over the footprint and height (structure-details "Selecting any structure").</summary>
        private void AddPicks(Transform view, BuiltLodging lodging)
        {
            var group = Selection.SelectionColliders.Group(view, "Picks", Simulation.Viewing.SelectionKind.Lodging, lodging.Id);
            var size = lodging.Design.FootprintM;
            var height = lodging.Design.Levels * 3f + 3f;
            var centre = Selection.SelectionColliders.World(_session.Profile, lodging.Centre, lodging.FloorAltitude + height * 0.5f);
            Selection.SelectionColliders.Box(group, "Footprint", centre, lodging.YawDegrees, new Vector3(size.x, height, size.y));
        }

        private void OnDestroy() => Detach();
    }
}
