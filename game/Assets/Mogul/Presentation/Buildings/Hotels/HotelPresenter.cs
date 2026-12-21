using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Demolition;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Hotels
{
    /// <summary>
    /// Shows the game session's hotels (game-play-hotel-build-tool design D5): a <see cref="HotelView"/> from the kit set
    /// for every built hotel, with its layout, at its entrance position and rotation, its floor and plinth from
    /// <see cref="HotelPlacement"/>, its night lights and a pick box per module so a tap selects it. Spawned on build and
    /// load, placed again on a move and removed on demolition. Snow levels come from the building snow presenter, which every
    /// hotel view registers with.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class HotelPresenter : MonoBehaviour
    {
        /// <summary>Height of one story for the pick boxes (the kit's floors are about 3 m).</summary>
        public const float StoryHeightM = 3f;

        [SerializeField] private HotelKitSet _kit;
        [SerializeField] private SimulationRunner _runner;

        private readonly Dictionary<int, HotelView> _byId = new Dictionary<int, HotelView>();
        private GameSession _session;

        public HotelKitSet Kit
        {
            get => _kit;
            set => _kit = value;
        }

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        /// <summary>The views by hotel id.</summary>
        public IReadOnlyDictionary<int, HotelView> Views => _byId;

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
            _session.HotelBuilt += OnHotelBuilt;
            _session.StructureRemoved += OnRemoved;
            _session.StructureMoved += OnMoved;
            foreach (var hotel in _session.Hotels.All)
            {
                OnHotelBuilt(hotel);
            }
        }

        private void Detach()
        {
            if (_session == null)
            {
                return;
            }

            _session.HotelBuilt -= OnHotelBuilt;
            _session.StructureRemoved -= OnRemoved;
            _session.StructureMoved -= OnMoved;
            _session = null;
        }

        /// <summary>The view of hotel <paramref name="id"/>, or null.</summary>
        public HotelView ViewOf(int id) => _byId.TryGetValue(id, out var v) && v != null ? v : null;

        private void OnHotelBuilt(BuiltHotel hotel)
        {
            if (!hotel.Position.HasValue || _session?.Field == null)
            {
                return; // a hotel without a position (profilers, old debug hotels) has nowhere to stand
            }

            if (_kit == null)
            {
                Debug.LogError("The hotel presenter has no hotel kit set.", this);
                return;
            }

            var view = ViewOf(hotel.Id);
            if (view != null)
            {
                Place(view, hotel); // already shown (a restore after Start)
                return;
            }

            var go = new GameObject($"Hotel {hotel.Id} ({hotel.DesignId})");
            go.transform.SetParent(transform, false);
            view = go.AddComponent<HotelView>();
            view.Configure(_kit, hotel.Layout);
            Place(view, hotel);
            view.SetNightLights(Lighting.NightLightRenderers.ValueOf(Simulation.Lighting.NightLightClass.Accommodation,
                Lighting.NightLightRenderers.HotelFamily, hotel.Id));
            AddPicks(view, hotel);
            _byId[hotel.Id] = view;
        }

        private void Place(HotelView view, BuiltHotel hotel) =>
            view.Place(_session.Field, _session.Profile, _session.Regions, hotel.Position.Value, hotel.YawDegrees);

        private void OnMoved(StructureMove move)
        {
            if (move.Structure.Kind != StructureKind.Hotel)
            {
                return;
            }

            var hotel = _session?.Hotels.Find(move.Structure.Id);
            var view = ViewOf(move.Structure.Id);
            if (hotel != null && view != null && hotel.Position.HasValue)
            {
                Place(view, hotel); // the picks are children of the view and move with it
            }
        }

        private void OnRemoved(StructureRef structure)
        {
            if (structure.Kind != StructureKind.Hotel || !_byId.TryGetValue(structure.Id, out var view))
            {
                return;
            }

            _byId.Remove(structure.Id);
            if (view != null)
            {
                Destroy(view.gameObject);
            }
        }

        /// <summary>A pick box over every module and the hotel's height (structure-details "Selecting any structure").</summary>
        private void AddPicks(HotelView view, BuiltHotel hotel)
        {
            var group = Selection.SelectionColliders.Group(view.transform, "Picks", Simulation.Viewing.SelectionKind.Hotel, hotel.Id);
            var height = hotel.Design.Stories * StoryHeightM + StoryHeightM;
            var floor = view.Placement?.FloorAltitude ?? hotel.FloorAltitude;
            var i = 0;
            foreach (var rect in hotel.Footprint)
            {
                var centre = Selection.SelectionColliders.World(_session.Profile, rect.Centre, floor + height * 0.5f);
                Selection.SelectionColliders.Box(group, $"Module {i++}", centre, rect.YawDegrees, new Vector3(rect.SizeM.x, height, rect.SizeM.y));
            }
        }

        private void OnDestroy() => Detach();
    }
}
