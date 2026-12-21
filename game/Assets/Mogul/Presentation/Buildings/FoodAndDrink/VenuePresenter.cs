using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Session;
using UnityEngine;

namespace Mogul.Presentation.Buildings.FoodAndDrink
{
    /// <summary>
    /// Shows the game session's food and drink venues (game-play-food-drink-catalogue-expansion task 3.2): a
    /// <see cref="VenueView"/> for every venue built (on <see cref="GameSession.VenueBuilt"/> and, for a loaded game, every
    /// placed venue already there) on its plinth or poles, with a pick box so a tap selects it and opens its details.
    /// Removal and moves go through the structure removal presenter, which finds the view by its pick box. Venues of old
    /// saves that were never placed (no position) get no view.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class VenuePresenter : MonoBehaviour
    {
        [SerializeField] private SimulationRunner _runner;
        [Tooltip("The venue models (VenuePrefabBuilder); without one a design gets the code-built placeholder.")]
        [SerializeField] private VenuePrefabSet _prefabs;

        private readonly List<VenueView> _views = new List<VenueView>();
        private GameSession _session;
        private long _partyMinute = long.MinValue;

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        public VenuePrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
        }

        public IReadOnlyList<VenueView> Views => _views;

        /// <summary>The view of a venue, or null.</summary>
        public VenueView ViewOf(int venueId)
        {
            foreach (var view in _views)
            {
                if (view != null && view.TryGetComponent<VenueId>(out var id) && id.Value == venueId)
                {
                    return view;
                }
            }

            return null;
        }

        private void Start() => Attach();

        /// <summary>
        /// The party show (task 7.3): sets the one global party time a frame, and switches the slopeside rigs on or off
        /// once per game minute, not per frame.
        /// </summary>
        private void LateUpdate()
        {
            VenuePartyRig.SetTime(Time.time);
            if (_session == null)
            {
                return;
            }

            var hour = _session.HourOfDay;
            var minute = (long)System.Math.Floor(_session.Calendar.GameSeconds / 60.0);
            if (minute != _partyMinute)
            {
                _partyMinute = minute;
                RefreshParties(hour);
            }
        }

        /// <summary>Turns every slopeside venue's party show on or off for <paramref name="hour"/> (tests call it directly).</summary>
        public void RefreshParties(double hour)
        {
            foreach (var view in _views)
            {
                if (view == null || !view.TryGetComponent<VenueId>(out var id))
                {
                    continue;
                }

                var venue = _session.Venues.Find(id.Value);
                if (venue == null || venue.Design.PlacementClass != VenuePlacementClass.Slopeside)
                {
                    continue;
                }

                view.SetParty(VenuePartyRig.IsOn(venue.Design, hour, _session.PartySlopes.IsConnected(venue)));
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
            _session.VenueBuilt += OnBuilt;
            foreach (var venue in _session.Venues.All)
            {
                OnBuilt(venue);
            }
        }

        private void Detach()
        {
            if (_session != null)
            {
                _session.VenueBuilt -= OnBuilt;
            }

            _session = null;
        }

        private void OnBuilt(BuiltVenue venue)
        {
            if (!venue.Position.HasValue || _session.Field == null)
            {
                return;
            }

            var centre = venue.Position.Value;
            var view = VenueViews.Create(transform, venue.DesignId, _prefabs);
            view.name = $"{venue.Design.Name} {venue.Id}";
            view.gameObject.AddComponent<VenueId>().Value = venue.Id;
            var placement = VenuePlacement.Evaluate(_session.Field, _session.Regions, venue.Design, centre, venue.YawDegrees);
            var floor = venue.FloorHeight > 0f ? venue.FloorHeight : placement.FloorAltitude; // old saves have no floor
            view.PlaceAt(_session.Profile, new VenuePlacementResult(placement.Issue, placement.PlacementClass, floor, placement.MinGroundAltitude,
                placement.Outline, placement.Poles, placement.Trees), centre, venue.YawDegrees);
            var group = Selection.SelectionColliders.Group(view.transform, "Picks", Simulation.Viewing.SelectionKind.Venue, venue.Id);
            var size = venue.Design.FullFootprint;
            Selection.SelectionColliders.Box(group, "Footprint", view.transform.position + Vector3.up * 3f, venue.YawDegrees,
                new Vector3(Mathf.Max(4f, size.x), 6f, Mathf.Max(4f, size.y)));
            _views.Add(view);
        }

        private void OnDestroy() => Detach();
    }

    /// <summary>The id of the venue a <see cref="VenueView"/> shows.</summary>
    public sealed class VenueId : MonoBehaviour
    {
        public int Value;
    }
}
