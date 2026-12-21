using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Session;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// Shows the game session's amenities (game-play-guest-amenities): an <see cref="AmenityView"/> for every amenity built
    /// (on <see cref="GameSession.AmenityBuilt"/> and, for a loaded game, every amenity already there) with a pick box, so
    /// a tap selects it and opens its details. Trees a build cleared are removed by the service building presenter.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class AmenityPresenter : MonoBehaviour
    {
        [SerializeField] private SimulationRunner _runner;
        [Tooltip("The amenity models (AmenityPrefabBuilder); without it the code-built placeholder is drawn.")]
        [SerializeField] private AmenityPrefabSet _prefabs;

        private readonly List<AmenityView> _views = new List<AmenityView>();
        private GameSession _session;

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        public AmenityPrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
        }

        public IReadOnlyList<AmenityView> Views => _views;

        /// <summary>The view of an amenity, or null.</summary>
        public AmenityView ViewOf(int amenityId) => _views.Find(v => v != null && v.AmenityId == amenityId);

        private AmenityCoverageView _coverage;

        /// <summary>The coverage view the details panels' Show coverage toggle drives.</summary>
        public AmenityCoverageView Coverage => _coverage ??= new AmenityCoverageView(transform);

        private void Start() => Attach();

        private void OnEnable() => Simulation.Viewing.AmenityCoverageLink.Show = ShowCoverage;

        private void OnDisable()
        {
            if (Simulation.Viewing.AmenityCoverageLink.Show == ShowCoverage)
            {
                Simulation.Viewing.AmenityCoverageLink.Show = null;
            }

            _coverage?.Hide();
        }

        /// <summary>Shows the coverage of <paramref name="kind"/> (or hides it with null).</summary>
        public void ShowCoverage(AmenityKind? kind)
        {
            if (kind.HasValue && _session != null)
            {
                Coverage.Show(_session, kind.Value);
            }
            else
            {
                _coverage?.Hide();
            }
        }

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
            _session.AmenityBuilt += OnBuilt;
            foreach (var amenity in _session.Amenities.All)
            {
                OnBuilt(amenity);
            }
        }

        private void Detach()
        {
            if (_session != null)
            {
                _session.AmenityBuilt -= OnBuilt;
            }

            _session = null;
        }

        private void OnBuilt(BuiltAmenity amenity)
        {
            var view = AmenityView.Create(transform, amenity.DesignId, _prefabs);
            view.name = $"{amenity.Design.Name} {amenity.Id}";
            view.AmenityId = amenity.Id;
            var minGround = _session.Field != null
                ? AmenityView.MinGroundAltitude(_session.Field, amenity.Design, amenity.Centre, amenity.YawDegrees)
                : amenity.FloorAltitude;
            view.PlaceAt(_session.Profile, amenity.Centre, amenity.YawDegrees, amenity.FloorAltitude, minGround);
            var group = Selection.SelectionColliders.Group(view.transform, "Picks", Simulation.Viewing.SelectionKind.Amenity, amenity.Id);
            var size = amenity.Design.FootprintM;
            // At least 4 m high and wide so a small toilet block stays easy to tap.
            Selection.SelectionColliders.Box(group, "Footprint", view.transform.position + Vector3.up * 2.5f, amenity.YawDegrees,
                new Vector3(Mathf.Max(4f, size.x), 5f, Mathf.Max(4f, size.y)));
            _views.Add(view);
        }

        private void OnDestroy() => Detach();
    }
}
