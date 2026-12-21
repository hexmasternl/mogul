using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Session;
using UnityEngine;

namespace Mogul.Presentation.Lifts.Gondola
{
    /// <summary>
    /// Shows the game session's gondolas (task 3.3): a <see cref="GondolaLiftView"/> for every gondola built or loaded.
    /// The corridor trees are taken off the terrain by the tow lift presenter, which handles every TreesCleared.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class GondolaLiftPresenter : MonoBehaviour
    {
        [SerializeField] private GondolaLiftModelInfo _info;
        [SerializeField] private SimulationRunner _runner;

        private readonly List<GondolaLiftView> _views = new List<GondolaLiftView>();
        private GameSession _session;

        public GondolaLiftModelInfo Info
        {
            get => _info;
            set => _info = value;
        }

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        public IReadOnlyList<GondolaLiftView> Views => _views;

        private void Start() => Attach();

        /// <summary>Hooks onto the runner's session (safe to call again; Start does it).</summary>
        public void Attach()
        {
            if (_runner == null)
            {
                _runner = FindFirstObjectByType<SimulationRunner>();
            }

            var session = _runner != null ? _runner.EnsureSession() : null;
            if (session == null || session == _session || _info == null)
            {
                return;
            }

            Detach();
            _session = session;
            _session.GondolaLiftBuilt += OnBuilt;
            _session.LiftRebuilt += OnRebuilt;
            _session.LiftRemoved += OnRemoved;
            foreach (var lift in _session.Lifts.GondolaLifts)
            {
                OnBuilt(lift);
            }
        }

        private void Detach()
        {
            if (_session == null)
            {
                return;
            }

            _session.GondolaLiftBuilt -= OnBuilt;
            _session.LiftRebuilt -= OnRebuilt;
            _session.LiftRemoved -= OnRemoved;
            foreach (var view in _views)
            {
                if (view != null)
                {
                    Destroy(view.gameObject);
                }
            }

            _views.Clear();
            _session = null;
        }

        private void OnBuilt(GondolaLift lift) => _views.Add(GondolaLiftView.Create(_session.Profile, transform, _info, lift));

        /// <summary>A gondola's cabins were spread again (Extra carriers): its view is drawn anew with the new cabins.</summary>
        private void OnRebuilt(int liftId)
        {
            var lift = DropView(liftId);
            if (lift != null)
            {
                OnBuilt(lift);
            }
        }

        private void OnRemoved(int liftId) => DropView(liftId);

        /// <summary>Drops the view of gondola <paramref name="liftId"/>; returns its lift, or null when it has no view.</summary>
        private GondolaLift DropView(int liftId)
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

        private void OnDestroy() => Detach();
    }
}
