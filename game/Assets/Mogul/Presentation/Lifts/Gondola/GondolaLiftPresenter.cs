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

        private void OnBuilt(GondolaLift lift) => _views.Add(GondolaLiftView.Create(transform, _info, lift));

        private void OnDestroy() => Detach();
    }
}
