using System.Collections.Generic;
using Mogul.Presentation.Lifts.Detachable;
using Mogul.Presentation.Session;
using Mogul.Simulation.Session;
using UnityEngine;

namespace Mogul.Presentation.Lifts.Chair
{
    /// <summary>
    /// Shows the game session's chairlifts of both families (chair-lift-build-tool "Confirm builds the chairlift"): a
    /// <see cref="ChairLiftView"/> or <see cref="DetachableLiftView"/> for every chairlift built with the tool or
    /// loaded. The corridor trees are taken off the terrain by the tow lift presenter, which handles every TreesCleared.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class ChairLiftPresenter : MonoBehaviour
    {
        [SerializeField] private ChairLiftModelInfo _chairInfo;
        [SerializeField] private DetachableLiftModelInfo _detachableInfo;
        [SerializeField] private SimulationRunner _runner;

        private readonly Dictionary<int, GameObject> _views = new Dictionary<int, GameObject>();
        private GameSession _session;

        public ChairLiftModelInfo ChairInfo
        {
            get => _chairInfo;
            set => _chairInfo = value;
        }

        public DetachableLiftModelInfo DetachableInfo
        {
            get => _detachableInfo;
            set => _detachableInfo = value;
        }

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        /// <summary>The views shown, by lift id.</summary>
        public IReadOnlyDictionary<int, GameObject> Views => _views;

        /// <summary>The base and end station prefabs of a chairlift type, for the build preview (nulls when unknown).</summary>
        public (GameObject Base, GameObject Top) StationsOf(string typeId)
        {
            var chair = _chairInfo != null ? _chairInfo.Get(typeId) : null;
            if (chair != null)
            {
                return (chair.BaseStation, chair.TopStation);
            }

            var detachable = _detachableInfo != null ? _detachableInfo.Get(typeId) : null;
            return detachable != null ? (detachable.BaseTerminal, detachable.TopTerminal) : (null, null);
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
            _session.ChairLiftBuilt += OnBuilt;
            _session.LiftRebuilt += OnRebuilt;
            _session.LiftRemoved += OnRemoved;
            foreach (var lift in _session.Lifts.ChairLifts)
            {
                OnBuilt(lift.Id);
            }

            foreach (var lift in _session.Lifts.DetachableLifts)
            {
                OnBuilt(lift.Id);
            }
        }

        private void Detach()
        {
            if (_session == null)
            {
                return;
            }

            _session.ChairLiftBuilt -= OnBuilt;
            _session.LiftRebuilt -= OnRebuilt;
            _session.LiftRemoved -= OnRemoved;
            foreach (var view in _views.Values)
            {
                if (view != null)
                {
                    Destroy(view);
                }
            }

            _views.Clear();
            _session = null;
        }

        private void OnBuilt(int liftId)
        {
            if (_session == null || _views.ContainsKey(liftId))
            {
                return;
            }

            var chair = _session.Lifts.FindChairLift(liftId);
            if (chair != null && _chairInfo != null)
            {
                _views[liftId] = ChairLiftView.Create(_session.Profile, transform, _chairInfo, chair).gameObject;
                return;
            }

            var detachable = _session.Lifts.FindDetachableLift(liftId);
            if (detachable != null && _detachableInfo != null)
            {
                _views[liftId] = DetachableLiftView.Create(_session.Profile, transform, _detachableInfo, detachable).gameObject;
            }
        }

        /// <summary>A chairlift's chairs were spread again (Extra carriers): its view is drawn anew.</summary>
        private void OnRebuilt(int liftId)
        {
            if (_views.ContainsKey(liftId))
            {
                OnRemoved(liftId);
                OnBuilt(liftId);
            }
        }

        private void OnRemoved(int liftId)
        {
            if (_views.TryGetValue(liftId, out var view))
            {
                _views.Remove(liftId);
                if (view != null)
                {
                    Destroy(view);
                }
            }
        }

        private void OnDestroy() => Detach();
    }
}
