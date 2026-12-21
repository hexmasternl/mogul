using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Session;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// Shows the game session's retail buildings (game-play-ski-rental-and-shop): a <see cref="RetailView"/> for every
    /// building built (on <see cref="GameSession.RetailBuilt"/> and, for a loaded game, for every building already in
    /// the registry) at its centre, yaw and floor altitude with its plinth. The trees a build cleared are taken off the
    /// terrain by the service building presenter, which listens to the same session event.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class RetailPresenter : MonoBehaviour
    {
        [SerializeField] private SimulationRunner _runner;
        [Tooltip("The retail models; without them the buildings are drawn as placeholder boxes.")]
        [SerializeField] private RetailPrefabSet _prefabs;

        private readonly List<RetailView> _views = new List<RetailView>();
        private GameSession _session;

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        public RetailPrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
        }

        public IReadOnlyList<RetailView> Views => _views;

        /// <summary>Raised after the view of a built building was made.</summary>
        public event System.Action<RetailView, BuiltRetail> ViewAdded;

        /// <summary>The view of a built building, or null.</summary>
        public RetailView ViewOf(int buildingId)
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
            _session.RetailBuilt += OnBuilt;
            foreach (var building in _session.Retail.All)
            {
                OnBuilt(building);
            }
        }

        private void Detach()
        {
            if (_session != null)
            {
                _session.RetailBuilt -= OnBuilt;
            }

            _session = null;
        }

        private void OnBuilt(BuiltRetail building)
        {
            var view = RetailView.Create(transform, building.DesignId, _prefabs);
            view.name = $"{building.Design.Name} {building.Id}";
            view.BuildingId = building.Id;
            var minGround = _session.Field != null
                ? RetailView.MinGroundAltitude(_session.Field, building.Design, building.Centre, building.YawDegrees)
                : building.FloorAltitude;
            view.PlaceAt(_session.Profile, building.Centre, building.YawDegrees, building.FloorAltitude, minGround);
            AddPicks(view, building);
            _views.Add(view);
            ViewAdded?.Invoke(view, building);
        }

        /// <summary>A pick box over the whole footprint, so a tap on the building selects it and opens its details.</summary>
        private static void AddPicks(RetailView view, BuiltRetail building)
        {
            var group = Selection.SelectionColliders.Group(view.transform, "Picks", Simulation.Viewing.SelectionKind.Retail, building.Id);
            var size = building.Design.FootprintM;
            Selection.SelectionColliders.Box(group, "Footprint", view.transform.position + Vector3.up * 3f, building.YawDegrees, new Vector3(size.x, 6f, size.y));
        }

        private void OnDestroy() => Detach();
    }
}
