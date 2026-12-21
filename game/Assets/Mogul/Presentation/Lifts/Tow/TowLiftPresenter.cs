using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using UnityEngine;

namespace Mogul.Presentation.Lifts.Tow
{
    /// <summary>
    /// Shows the game session's tow lifts (design §7): a <see cref="TowLiftView"/> for every lift built, and the
    /// trees a lift corridor cleared taken off the terrain (tow lifts task 5.4).
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class TowLiftPresenter : MonoBehaviour
    {
        [SerializeField] private TowLiftPrefabSet _prefabs;
        [SerializeField] private SimulationRunner _runner;

        private readonly List<TowLiftView> _views = new List<TowLiftView>();
        private GameSession _session;

        public TowLiftPrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
        }

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        public IReadOnlyList<TowLiftView> Views => _views;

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
            _session.TowLiftBuilt += OnTowLiftBuilt;
            _session.TreesCleared += OnTreesCleared;
            _session.LiftRebuilt += OnRebuilt;
            _session.LiftRemoved += OnRemoved;
            foreach (var lift in _session.Lifts.TowLifts)
            {
                OnTowLiftBuilt(lift);
            }
        }

        private void Detach()
        {
            if (_session == null)
            {
                return;
            }

            _session.TowLiftBuilt -= OnTowLiftBuilt;
            _session.TreesCleared -= OnTreesCleared;
            _session.LiftRebuilt -= OnRebuilt;
            _session.LiftRemoved -= OnRemoved;
            _session = null;
        }

        private void OnTowLiftBuilt(TowLift lift) =>
            _views.Add(TowLiftView.Create(_session.Profile, transform, _prefabs, lift.Plan, lift, _session.TowTerrain));

        /// <summary>A tow lift's hangers were spread again (Extra carriers): its view is drawn anew with the new hangers.</summary>
        private void OnRebuilt(int liftId)
        {
            var lift = DropView(liftId);
            if (lift != null)
            {
                OnTowLiftBuilt(lift);
            }
        }

        private void OnRemoved(int liftId) => DropView(liftId);

        /// <summary>Drops the view of tow lift <paramref name="liftId"/>; returns its lift, or null when it has no view.</summary>
        private TowLift DropView(int liftId)
        {
            var at = _views.FindIndex(v => v != null && v.Lift != null && v.Lift.Id == liftId);
            if (at < 0)
            {
                return null;
            }

            var lift = _views[at].Lift;
            Destroy(_views[at].gameObject);
            _views.RemoveAt(at);
            return lift;
        }

        private void OnTreesCleared(int[] trees)
        {
            var loader = _runner.Loader;
            if (loader != null && loader.IsLoaded)
            {
                loader.RemoveTrees(trees);
            }
        }

        private void OnDestroy() => Detach();
    }
}
