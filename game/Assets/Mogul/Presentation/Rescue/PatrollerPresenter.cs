using System.Collections.Generic;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Session;
using Mogul.Simulation.Rescue;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Time;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Rescue
{
    /// <summary>
    /// Shows the ski patrol out on rescues (game-play-ski-patrol-rescue design §7): a <see cref="PatrollerView"/> per
    /// hired patroller, interpolated between simulation steps with <see cref="RescueSystem.PositionAhead"/>. At the
    /// station the station's own parked vehicle in the patroller's spot stands for them; it is hidden while they are
    /// out. Views follow hiring and dismissal.
    /// </summary>
    public sealed class PatrollerPresenter : MonoBehaviour
    {
        [SerializeField] private SimulationRunner _runner;
        [SerializeField] private ServiceVehiclePrefabSet _vehicles;

        private readonly Dictionary<int, PatrollerView> _views = new Dictionary<int, PatrollerView>();
        private readonly Dictionary<int, ServiceVehicleView> _parked = new Dictionary<int, ServiceVehicleView>();
        private readonly List<int> _gone = new List<int>();
        private GameSession _session;

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        /// <summary>The snowmobile-with-rescue-sled prefab source; falls back to the service building presenter's set.</summary>
        public ServiceVehiclePrefabSet Vehicles
        {
            get => _vehicles;
            set => _vehicles = value;
        }

        public IReadOnlyDictionary<int, PatrollerView> Views => _views;

        /// <summary>The view of patroller <paramref name="patrollerId"/>, or null.</summary>
        public PatrollerView ViewOf(int patrollerId) => _views.TryGetValue(patrollerId, out var view) ? view : null;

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
        /// Brings the views in line with <paramref name="session"/>'s patrollers, <paramref name="alpha"/> of the way
        /// into the next step (0 is the simulated position itself).
        /// </summary>
        public void Sync(GameSession session, float alpha)
        {
            if (session != _session)
            {
                Clear();
                _session = session;
            }

            var rescue = session.Rescue;
            var ahead = SecondsAhead(session, alpha);
            _gone.Clear();
            _gone.AddRange(_views.Keys);
            foreach (var patroller in rescue.Patrollers)
            {
                _gone.Remove(patroller.Id);
                var view = ViewOf(patroller.Id) ?? Spawn(patroller.Id);
                var position = rescue.PositionAhead(patroller, ahead);
                var pitch = 0f;
                if (patroller.IsRiding)
                {
                    var further = rescue.PositionAhead(patroller, ahead + 0.25);
                    var run = math.length((further - position).xz);
                    if (run > 1e-3f)
                    {
                        pitch = math.degrees(math.atan2(further.y - position.y, run));
                    }
                }

                position.y = session.Profile.ToWorldY(position.y); // the simulation keeps altitudes
                view.Apply(patroller, position, patroller.Heading, pitch);
                ShowParked(session, patroller, patroller.Activity == PatrollerActivity.Idle);
            }

            foreach (var id in _gone)
            {
                if (_parked.TryGetValue(id, out var parked) && parked != null)
                {
                    parked.gameObject.SetActive(true); // dismissed: the station's vehicle is back in its spot
                }

                Destroy(_views[id].gameObject);
                _views.Remove(id);
                _parked.Remove(id);
            }
        }

        /// <summary>Where a carried patient lies on the rescue sled behind the snowmobile (local frame, +Z the nose).</summary>
        public static readonly Vector3 SledOffset = new Vector3(0f, -0.1f, -2.7f);

        /// <summary>The game seconds the patrol moves <paramref name="alpha"/> of the way into the next step.</summary>
        public static double SecondsAhead(GameSession session, float alpha)
        {
            var calendar = session.Calendar;
            var next = GameCalendar.AdvanceSeconds(calendar.GameSeconds, calendar.RemainderTenths, session.Clock.StepSeconds, out _);
            return alpha * (double)GameCalendar.DaytimeSecondsBetween(calendar.GameSeconds, next);
        }

        /// <summary>
        /// Where carried visitor <paramref name="visitorId"/> is drawn (game-play-ski-patrol-rescue task 4.2): on the
        /// sled of the patroller bringing them in, interpolated like the patroller; <paramref name="yaw"/> in radians.
        /// False when no patroller carries them.
        /// </summary>
        public static bool TryPatientPlace(GameSession session, int visitorId, float alpha, out Vector3 position, out float yaw)
        {
            position = default;
            yaw = 0f;
            foreach (var p in session.Rescue.Patrollers)
            {
                if (p.PatientVisitorId != visitorId)
                {
                    continue;
                }

                var at = session.Rescue.PositionAhead(p, SecondsAhead(session, alpha));
                var ground = new Vector3(at.x, session.Profile.ToWorldY(at.y), at.z);
                var rotation = Quaternion.Euler(0f, p.Heading, 0f);
                position = ground + rotation * SledOffset;
                var behind = position;
                position.y = session.Profile.ToWorldY(session.Field.AltitudeAt(behind.x, behind.z)) + SledOffset.y;
                yaw = math.radians(p.Heading) + math.PI; // facing back along the sled, head to the snowmobile
                return true;
            }

            return false;
        }

        /// <summary>The station vehicle in <paramref name="patroller"/>'s spot, shown while they are at the station.</summary>
        private void ShowParked(GameSession session, Patroller patroller, bool shown)
        {
            if (!_parked.TryGetValue(patroller.Id, out var parked) || parked == null)
            {
                parked = null;
                var station = session.ServiceBuildings.Find(patroller.StationId);
                if (station == null)
                {
                    return;
                }

                var vehicleId = 0;
                foreach (var v in station.Vehicles)
                {
                    if (v.ParkingSpot == patroller.Spot)
                    {
                        vehicleId = v.Id;
                    }
                }

                if (vehicleId == 0)
                {
                    return;
                }

                foreach (var v in FindObjectsByType<ServiceVehicleView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (v.VehicleId == vehicleId)
                    {
                        parked = v;
                        break;
                    }
                }

                if (parked == null)
                {
                    return;
                }

                _parked[patroller.Id] = parked;
            }

            if (parked.gameObject.activeSelf != shown)
            {
                parked.gameObject.SetActive(shown);
            }
        }

        private PatrollerView Spawn(int patrollerId)
        {
            var go = new GameObject("Patroller " + patrollerId);
            go.transform.SetParent(transform, false);
            var snowmobile = SpawnSnowmobile(go.transform);
            // The medic staff figure (white suit with the red cross, look-and-feel §8); its look follows the id.
            var figure = new GameObject("Patroller figure").transform;
            figure.SetParent(go.transform, false);
            Mogul.Presentation.Staff.StaffFigure.On(figure.gameObject, Mogul.Presentation.Staff.StaffKind.Medic, patrollerId, PatrollerView.SittingClip);
            var view = go.AddComponent<PatrollerView>();
            view.Configure(patrollerId, snowmobile, figure);
            _views[patrollerId] = view;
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

            // Every patroller rides the snowmobile with rescue sled, also the one hired into the plain snowmobile spot.
            var prefab = set != null ? set.Get(ServiceVehicleKind.SnowmobileWithRescueSled) : null;
            if (prefab != null)
            {
                var instance = Instantiate(prefab, parent);
                instance.name = "Snowmobile with rescue sled";
                return instance.transform;
            }

            var root = new GameObject("Snowmobile with rescue sled").transform; // no prefab set (tests): plain stand-ins
            root.SetParent(parent, false);
            AddBox(root, "Snowmobile", new Vector3(1.1f, 0.9f, 2.8f), new Vector3(0f, 0.45f, 0f));
            AddBox(root, "Rescue sled", new Vector3(0.9f, 0.35f, 2.2f), new Vector3(0f, 0.18f, -2.8f));
            return root;
        }

        private static void AddBox(Transform root, string name, Vector3 scale, Vector3 at)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            Destroy(box.GetComponent<Collider>());
            box.transform.SetParent(root, false);
            box.transform.localScale = scale;
            box.transform.localPosition = at;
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
