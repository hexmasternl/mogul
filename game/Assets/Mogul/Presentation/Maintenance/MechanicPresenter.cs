using System.Collections.Generic;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Session;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Maintenance
{
    /// <summary>
    /// Shows the mechanics out on their rounds (game-play-lift-maintenance design §7): a <see cref="MechanicView"/> per
    /// hired mechanic, interpolated between simulation steps with <see cref="MaintenanceSystem.PositionAhead"/>, and
    /// hides a mechanic's parked forecourt snowmobile while they are away. Views follow hiring and dismissal.
    /// </summary>
    public sealed class MechanicPresenter : MonoBehaviour
    {
        [SerializeField] private SimulationRunner _runner;
        [SerializeField] private ServiceVehiclePrefabSet _vehicles;

        private readonly Dictionary<int, MechanicView> _views = new Dictionary<int, MechanicView>();
        private readonly Dictionary<int, ServiceVehicleView> _parked = new Dictionary<int, ServiceVehicleView>();
        private readonly List<int> _gone = new List<int>();
        private GameSession _session;

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        /// <summary>The snowmobile prefab source; falls back to the service building presenter's set.</summary>
        public ServiceVehiclePrefabSet Vehicles
        {
            get => _vehicles;
            set => _vehicles = value;
        }

        public IReadOnlyDictionary<int, MechanicView> Views => _views;

        /// <summary>The view of mechanic <paramref name="mechanicId"/>, or null.</summary>
        public MechanicView ViewOf(int mechanicId) => _views.TryGetValue(mechanicId, out var view) ? view : null;

        private void Awake()
        {
            if (!TryGetComponent<Mogul.Presentation.Grooming.GroomerPresenter>(out _))
            {
                gameObject.AddComponent<Mogul.Presentation.Grooming.GroomerPresenter>(); // the groomers' night runs (game-play-piste-grooming)
            }

            if (!TryGetComponent<Mogul.Presentation.Rescue.PatrollerPresenter>(out _))
            {
                gameObject.AddComponent<Mogul.Presentation.Rescue.PatrollerPresenter>(); // the ski patrol (game-play-ski-patrol-rescue)
            }
        }

        private void LateUpdate()
        {
            if (_runner == null)
            {
                _runner = FindFirstObjectByType<SimulationRunner>();
            }

            if (_runner != null && _runner.Session != null)
            {
                Sync(_runner.Session, _runner.Alpha);
            }
        }

        /// <summary>
        /// Brings the views in line with <paramref name="session"/>'s mechanics, <paramref name="alpha"/> of the way
        /// into the next step (0 is the simulated position itself).
        /// </summary>
        public void Sync(GameSession session, float alpha)
        {
            if (session != _session)
            {
                Clear();
                _session = session;
            }

            var maintenance = session.Maintenance;
            // The mechanics move by the whole daytime game seconds the next step adds to the calendar (1 or 2 by day
            // for the 0.1 s step, 0 at night), not by rate × step (1.5): interpolate over exactly that, so alpha 1 is
            // where the next step puts them.
            var calendar = session.Calendar;
            var next = GameCalendar.AdvanceSeconds(calendar.GameSeconds, calendar.RemainderTenths, session.Clock.StepSeconds, out _);
            var ahead = alpha * (double)GameCalendar.DaytimeSecondsBetween(calendar.GameSeconds, next);
            _gone.Clear();
            _gone.AddRange(_views.Keys);
            foreach (var mechanic in maintenance.State.Mechanics)
            {
                _gone.Remove(mechanic.Id);
                var view = ViewOf(mechanic.Id) ?? Spawn(mechanic.Id);
                if (mechanic.Activity == MechanicActivity.DrivingGroomer)
                {
                    var place = session.Grooming.DriverPlaceAt(mechanic.Id, session.Calendar.Interpolate(session.Clock.StepSeconds, alpha))
                        ?? new Mogul.Simulation.Grooming.DriverPlace(mechanic.Position.xz, mechanic.Heading, false, true);
                    var altitude = place.AtHome ? mechanic.Home.y : session.Field.AltitudeAt(place.Position.x, place.Position.y);
                    view.ApplyDriver(place, Mogul.Simulation.Terrain.MapAltitude.ToWorldY(altitude));
                    ShowParked(session, mechanic, place.AtHome);
                    continue;
                }

                var position = maintenance.PositionAhead(mechanic, ahead);
                var heading = mechanic.Heading;
                var pitch = 0f;
                if (mechanic.IsRiding)
                {
                    var further = maintenance.PositionAhead(mechanic, ahead + 0.25);
                    var run = math.length((further - position).xz);
                    if (run > 1e-3f)
                    {
                        pitch = math.degrees(math.atan2(further.y - position.y, run));
                    }
                }

                // The simulation keeps altitudes; the scene is shifted down by the valley floor (MapAltitude.ToWorldY).
                // Without this the mechanics rode 1,200 m above the slopes (found in game-art-detail-staff-uniforms 4.1).
                position.y = Mogul.Simulation.Terrain.MapAltitude.ToWorldY(position.y);
                view.Apply(mechanic, position, heading, pitch);
                ShowParked(session, mechanic, mechanic.Activity == MechanicActivity.Idle);
            }

            foreach (var id in _gone)
            {
                Destroy(_views[id].gameObject);
                _views.Remove(id);
                _parked.Remove(id);
            }
        }

        private void ShowParked(GameSession session, Mechanic mechanic, bool shown)
        {
            if (!_parked.TryGetValue(mechanic.Id, out var parked) || parked == null)
            {
                parked = null;
                foreach (var v in FindObjectsByType<ServiceVehicleView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (v.VehicleId == mechanic.SnowmobileVehicleId && v.VehicleId != 0)
                    {
                        parked = v;
                        break;
                    }
                }

                if (parked == null)
                {
                    return;
                }

                _parked[mechanic.Id] = parked;
            }

            if (parked.gameObject.activeSelf != shown)
            {
                parked.gameObject.SetActive(shown);
            }
        }

        private MechanicView Spawn(int mechanicId)
        {
            var go = new GameObject("Mechanic " + mechanicId);
            go.transform.SetParent(transform, false);
            var snowmobile = SpawnSnowmobile(go.transform);
            // The worker staff figure (game-art-detail-staff-uniforms 4.1): a renderer-less anchor drawn on the visitor
            // figure in the red work suit; its look follows from the mechanic id.
            var figure = new GameObject("Mechanic figure").transform;
            figure.SetParent(go.transform, false);
            Mogul.Presentation.Staff.StaffFigure.On(figure.gameObject, Mogul.Presentation.Staff.StaffKind.Worker, mechanicId, MechanicView.SittingClip);
            var view = go.AddComponent<MechanicView>();
            view.Configure(mechanicId, snowmobile, figure);
            _views[mechanicId] = view;
            return view;
        }

        private Transform SpawnSnowmobile(Transform parent)
        {
            var set = _vehicles;
            if (set == null)
            {
                var services = FindFirstObjectByType<ServiceBuildingPresenter>();
                set = services != null ? services.Vehicles : null;
            }

            var prefab = set != null ? set.Get(ServiceVehicleKind.Snowmobile) : null;
            if (prefab != null)
            {
                var instance = Instantiate(prefab, parent);
                instance.name = "Snowmobile";
                return instance.transform;
            }

            var box = GameObject.CreatePrimitive(PrimitiveType.Cube); // no prefab set (tests): a plain stand-in
            box.name = "Snowmobile";
            Destroy(box.GetComponent<Collider>());
            box.transform.SetParent(parent, false);
            box.transform.localScale = new Vector3(1.1f, 0.9f, 2.8f);
            var root = new GameObject("Snowmobile root").transform;
            root.SetParent(parent, false);
            box.transform.SetParent(root, false);
            box.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            return root;
        }

        private void Clear()
        {
            foreach (var view in _views.Values)
            {
                if (view != null)
                {
                    Destroy(view.gameObject);
                }
            }

            _views.Clear();
            _parked.Clear();
        }
    }
}
