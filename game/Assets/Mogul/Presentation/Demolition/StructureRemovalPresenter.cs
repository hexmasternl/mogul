using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Selection;
using Mogul.Presentation.Session;
using Mogul.Presentation.Slopes;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Demolition;
using Mogul.Simulation.Viewing;
using UnityEngine;

namespace Mogul.Presentation.Demolition
{
    /// <summary>
    /// Drops the views of demolished structures (game-play-demolish-move-structures design §6): a slope's strip, a
    /// parking lot's or ski garden's view, and the view of any building found by its pick colliders. Lifts are dropped by
    /// their own presenters on <c>LiftRemoved</c>. Made by <see cref="SlopeNetworkView.Ensure"/>, which every game scene runs.
    /// </summary>
    public sealed class StructureRemovalPresenter : MonoBehaviour
    {
        private SimulationRunner _runner;
        private GameSession _session;

        /// <summary>The presenter on <paramref name="host"/>, made on first use and hooked onto the runner's session.</summary>
        public static StructureRemovalPresenter Ensure(GameObject host, SimulationRunner runner)
        {
            var presenter = host.GetComponent<StructureRemovalPresenter>();
            if (presenter == null)
            {
                presenter = host.AddComponent<StructureRemovalPresenter>();
            }

            presenter._runner = presenter._runner != null ? presenter._runner : runner;
            presenter.Attach();
            return presenter;
        }

        private void Start() => Attach();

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
            _session.StructureRemoved += OnRemoved;
            _session.StructureMoved += OnMoved;
        }

        private void Detach()
        {
            if (_session == null)
            {
                return;
            }

            _session.StructureRemoved -= OnRemoved;
            _session.StructureMoved -= OnMoved;
            _session = null;
        }

        private void OnDestroy() => Detach();

        private void OnRemoved(StructureRef structure)
        {
            switch (structure.Kind)
            {
                case StructureKind.Lift:
                    return; // the lift presenters drop it on LiftRemoved
                case StructureKind.Slope:
                    FindFirstObjectByType<SlopeNetworkView>()?.Remove(structure.Id);
                    return;
                case StructureKind.ParkingLot:
                    var lot = LotView(structure.Id);
                    if (lot != null)
                    {
                        Destroy(lot.gameObject);
                    }

                    return;
                case StructureKind.SkiGarden:
                    foreach (var garden in FindObjectsByType<SkiGardenView>(FindObjectsSortMode.None))
                    {
                        if (garden.GardenId == structure.Id)
                        {
                            Destroy(garden.gameObject);
                        }
                    }

                    return;
                default:
                    var root = ViewRoot(structure);
                    if (root != null)
                    {
                        Destroy(root);
                    }

                    return;
            }
        }

        /// <summary>Puts a moved building's view at its new spot: turned about its old centre, then shifted (design §8).</summary>
        private void OnMoved(StructureMove move)
        {
            if (move.Structure.Kind == StructureKind.Hotel)
            {
                return; // the hotel presenter places the hotel again, with the plinth for its new ground
            }

            if (move.Structure.Kind == StructureKind.ParkingLot)
            {
                var lot = LotView(move.Structure.Id);
                var built = _session?.ParkingLots.Find(move.Structure.Id);
                if (lot != null && built != null)
                {
                    lot.Build(_session.Field, _session.Profile, built.Centre, built.YawDegrees, built.SizeM);
                }

                return;
            }

            GameObject view = null;
            if (move.Structure.Kind == StructureKind.SkiGarden)
            {
                foreach (var garden in FindObjectsByType<SkiGardenView>(FindObjectsSortMode.None))
                {
                    if (garden.GardenId == move.Structure.Id)
                    {
                        view = garden.gameObject;
                    }
                }
            }
            else
            {
                view = ViewRoot(move.Structure);
            }

            if (view == null)
            {
                return;
            }

            var pivot = new Vector3(move.From.Centre.x, 0f, move.From.Centre.y);
            view.transform.RotateAround(pivot, Vector3.up, move.To.YawDegrees - move.From.YawDegrees);
            view.transform.position += new Vector3(move.To.Centre.x - move.From.Centre.x, move.FloorTo - move.FloorFrom, move.To.Centre.y - move.From.Centre.y);
        }

        /// <summary>The view of a building, parking lot or ski garden; null when it has none.</summary>
        public static GameObject ViewOf(StructureRef structure)
        {
            switch (structure.Kind)
            {
                case StructureKind.ParkingLot:
                    return LotView(structure.Id)?.gameObject;
                case StructureKind.SkiGarden:
                    foreach (var garden in FindObjectsByType<SkiGardenView>(FindObjectsSortMode.None))
                    {
                        if (garden.GardenId == structure.Id)
                        {
                            return garden.gameObject;
                        }
                    }

                    return null;
                default:
                    return ViewRoot(structure);
            }
        }

        public static ParkingLotView LotView(int lotId)
        {
            foreach (var view in FindObjectsByType<ParkingLotView>(FindObjectsSortMode.None))
            {
                if (view.LotId == lotId)
                {
                    return view;
                }
            }

            return null;
        }

        /// <summary>The view a building's pick colliders hang under; null when it has none.</summary>
        public static GameObject ViewRoot(StructureRef structure)
        {
            if (!TrySelectionKind(structure.Kind, out var kind))
            {
                return null;
            }

            foreach (var pick in FindObjectsByType<WorldSelectable>(FindObjectsSortMode.None))
            {
                if (pick.Kind == kind && pick.Id == structure.Id)
                {
                    return pick.transform.parent != null ? pick.transform.parent.gameObject : pick.gameObject;
                }
            }

            return null;
        }

        private static bool TrySelectionKind(StructureKind kind, out SelectionKind selection)
        {
            switch (kind)
            {
                case StructureKind.Apartment: selection = SelectionKind.Apartment; return true;
                case StructureKind.Hotel: selection = SelectionKind.Hotel; return true;
                case StructureKind.Venue: selection = SelectionKind.Venue; return true;
                case StructureKind.ServiceBuilding: selection = SelectionKind.ServiceBuilding; return true;
                case StructureKind.Retail: selection = SelectionKind.Retail; return true;
                case StructureKind.Amenity: selection = SelectionKind.Amenity; return true;
                case StructureKind.Lodging: selection = SelectionKind.Lodging; return true;
                case StructureKind.SkiSchool: selection = SelectionKind.SkiSchool; return true;
                default: selection = default; return false;
            }
        }
    }
}
