using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// Shows the game session's ski gardens and ski schools (assets-ski-school task 4.2): a <see cref="SkiGardenView"/>
    /// draped over the terrain for every <see cref="GameSession.SkiGardenBuilt"/> and a <see cref="SkiSchoolView"/> on
    /// its floor and plinth for every <see cref="GameSession.SkiSchoolBuilt"/>, and, for a loaded game, for every item
    /// already in the registries. The trees a build cleared are taken off the terrain.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class SkiSchoolPresenter : MonoBehaviour
    {
        [SerializeField] private SkiSchoolPrefabSet _prefabs;
        [SerializeField] private SimulationRunner _runner;

        private readonly List<SkiGardenView> _gardens = new List<SkiGardenView>();
        private readonly List<SkiSchoolView> _schools = new List<SkiSchoolView>();
        private GameSession _session;

        public SkiSchoolPrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
        }

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        public IReadOnlyList<SkiGardenView> Gardens => _gardens;

        public IReadOnlyList<SkiSchoolView> Schools => _schools;

        public SkiGardenView GardenViewOf(int id) => _gardens.Find(v => v != null && v.GardenId == id);

        public SkiSchoolView SchoolViewOf(int id) => _schools.Find(v => v != null && v.SchoolId == id);

        private void Start() => Attach();

        /// <summary>Hooks onto the runner's session (safe to call again; Start does it).</summary>
        public void Attach()
        {
            if (_runner == null)
            {
                _runner = FindFirstObjectByType<SimulationRunner>();
            }

            Attach(_runner != null ? _runner.EnsureSession() : null);
        }

        /// <summary>Hooks onto <paramref name="session"/> directly (galleries, profiling scenes, tests).</summary>
        public void Attach(GameSession session)
        {
            if (session == null || session == _session)
            {
                return;
            }

            Detach();
            _session = session;
            _session.SkiGardenBuilt += OnGardenBuilt;
            _session.SkiSchoolBuilt += OnSchoolBuilt;
            _session.TreesCleared += OnTreesCleared;
            foreach (var garden in _session.SkiGardens.All)
            {
                OnGardenBuilt(garden);
            }

            foreach (var school in _session.SkiSchools.All)
            {
                OnSchoolBuilt(school);
            }
        }

        private void Detach()
        {
            if (_session == null)
            {
                return;
            }

            _session.SkiGardenBuilt -= OnGardenBuilt;
            _session.SkiSchoolBuilt -= OnSchoolBuilt;
            _session.TreesCleared -= OnTreesCleared;
            _session = null;
        }

        private void OnGardenBuilt(BuiltSkiGarden garden)
        {
            if (_prefabs == null || _prefabs.Garden == null || _session.Field == null)
            {
                Debug.LogError("No ski garden prefab (or no terrain) to show a built garden.", this);
                return;
            }

            var view = Instantiate(_prefabs.Garden, transform);
            view.name = $"Ski garden {garden.Id}";
            view.GardenId = garden.Id;
            view.PlaceOn(_session.Field, _session.Profile, garden.Centre, garden.YawDegrees);
            _gardens.Add(view);
        }

        private void OnSchoolBuilt(BuiltSkiSchool school)
        {
            if (_prefabs == null || _prefabs.School == null)
            {
                Debug.LogError("No ski school prefab to show a built school.", this);
                return;
            }

            var view = Instantiate(_prefabs.School, transform);
            view.name = $"Ski school {school.Id}";
            view.SchoolId = school.Id;
            var minGround = _session.Field != null
                ? SkiSchoolView.MinGroundAltitude(_session.Field, school.Centre, school.YawDegrees)
                : school.FloorAltitude;
            view.PlaceAt(_session.Profile, school.Centre, school.YawDegrees, school.FloorAltitude, minGround, _session.Field);
            // A pick box over the footprint, so a tap on the school opens its details (game-play-ski-school-lessons 5.1).
            var picks = Selection.SelectionColliders.Group(view.transform, "Picks", Simulation.Viewing.SelectionKind.SkiSchool, school.Id);
            var size = SkiSchoolCatalogue.SchoolItem.FootprintM;
            Selection.SelectionColliders.Box(picks, "Footprint", view.transform.position + Vector3.up * 3f, school.YawDegrees, new Vector3(size.x, 6f, size.y));
            _schools.Add(view);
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
