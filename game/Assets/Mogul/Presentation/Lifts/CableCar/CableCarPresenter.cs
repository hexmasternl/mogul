using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Simulation.Session;
using UnityEngine;

using CableCarLift = Mogul.Simulation.Lifts.CableCar.CableCar;

namespace Mogul.Presentation.Lifts.CableCar
{
    /// <summary>
    /// Shows the game session's cable cars (task 6.1): a <see cref="CableCarView"/> for every cable car built or loaded.
    /// The trees and rocks cleared for its footprints are taken off the terrain by the tow lift presenter, which handles
    /// every TreesCleared and RocksCleared.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class CableCarPresenter : MonoBehaviour
    {
        [SerializeField] private CableCarModelInfo _info;
        [SerializeField] private SimulationRunner _runner;

        private readonly List<CableCarView> _views = new List<CableCarView>();
        private GameSession _session;

        public CableCarModelInfo Info
        {
            get => _info;
            set => _info = value;
        }

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        public IReadOnlyList<CableCarView> Views => _views;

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
            _session.CableCarBuilt += OnBuilt;
            _session.LiftRemoved += OnRemoved;
            foreach (var car in _session.Lifts.CableCars)
            {
                OnBuilt(car);
            }
        }

        private void Detach()
        {
            if (_session == null)
            {
                return;
            }

            _session.CableCarBuilt -= OnBuilt;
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

        private void OnBuilt(CableCarLift car) => _views.Add(CableCarView.Create(_session.Profile, transform, _info, car, _session.TowTerrain.AltitudeAt));

        /// <summary>Drops the view of a cable car taken out of the game (replaced).</summary>
        private void OnRemoved(int liftId)
        {
            var at = _views.FindIndex(v => v != null && v.Car != null && v.Car.Id == liftId);
            if (at >= 0)
            {
                Destroy(_views[at].gameObject);
                _views.RemoveAt(at);
            }
        }

        private void OnDestroy() => Detach();
    }
}
