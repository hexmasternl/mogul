using System.Collections.Generic;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Session;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using UnityEngine;

namespace Mogul.Presentation.Grooming
{
    /// <summary>
    /// Draws the groomers (groomer-visuals): each garage's parked piste groomer view replays its night run, draped on
    /// the terrain and facing its travel, with headlights and an amber beacon while away; back on its spot otherwise.
    /// A winch groomer shows the winch groomer model. Groomers are drawn only: they never touch visitors.
    /// </summary>
    public sealed class GroomerPresenter : MonoBehaviour
    {
        private sealed class Tracked
        {
            public ServiceVehicleView View;
            public Vector3 LocalPosition;
            public Quaternion LocalRotation;
            public GameObject Lights;
            public Light Beacon;
            public GameObject Winch;
            public bool Away;
        }

        private readonly Dictionary<int, Tracked> _tracked = new Dictionary<int, Tracked>();
        private SimulationRunner _runner;

        /// <summary>Whether the groomer with garage vehicle id <paramref name="vehicleId"/> is drawn away from its spot now.</summary>
        public bool IsAway(int vehicleId) => _tracked.TryGetValue(vehicleId, out var t) && t.Away;

        private void LateUpdate()
        {
            if (_runner == null)
            {
                _runner = SimulationRunner.Current != null ? SimulationRunner.Current : FindFirstObjectByType<SimulationRunner>();
            }

            if (_runner != null && _runner.Session != null)
            {
                Sync(_runner.Session, _runner.Session.Calendar.Interpolate(_runner.Session.Clock.StepSeconds, _runner.Alpha));
            }
        }

        /// <summary>Places every groomer view for game time <paramref name="seconds"/>.</summary>
        public void Sync(GameSession session, double seconds)
        {
            var run = session.Grooming.CurrentRun;
            foreach (var groomer in session.Grooming.Fleet())
            {
                var t = Track(groomer.VehicleId);
                if (t == null)
                {
                    continue;
                }

                ShowKind(t, groomer.Kind);
                var route = run?.RouteOf(groomer.GarageId, groomer.Index);
                if (route != null && GroomerReplay.PoseAt(route, seconds, session.SlopeNetwork, out var p, out var heading))
                {
                    var y = session.Field != null ? session.Profile.ToWorldY(session.Field.AltitudeAt(p.x, p.y)) : t.View.transform.position.y;
                    t.View.transform.SetPositionAndRotation(new Vector3(p.x, y, p.y), Quaternion.Euler(0f, heading, 0f));
                    SetAway(t, true);
                    if (t.Beacon != null)
                    {
                        t.Beacon.intensity = Mathf.PingPong(Time.time * 4f, 1f) > 0.5f ? 6f : 0.5f; // flashing
                    }
                }
                else if (t.Away)
                {
                    t.View.transform.localPosition = t.LocalPosition;
                    t.View.transform.localRotation = t.LocalRotation;
                    SetAway(t, false);
                }
            }
        }

        private Tracked Track(int vehicleId)
        {
            if (_tracked.TryGetValue(vehicleId, out var t) && t.View != null)
            {
                return t;
            }

            foreach (var v in FindObjectsByType<ServiceVehicleView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (v.VehicleId == vehicleId && vehicleId != 0 && v.Kind == ServiceVehicleKind.PisteGroomer)
                {
                    t = new Tracked { View = v, LocalPosition = v.transform.localPosition, LocalRotation = v.transform.localRotation };
                    _tracked[vehicleId] = t;
                    return t;
                }
            }

            return null;
        }

        private static void SetAway(Tracked t, bool away)
        {
            if (t.Away == away && (t.Lights != null || !away))
            {
                return;
            }

            t.Away = away;
            t.Lights = ShowLights(t.View, away);
            if (t.Lights != null && t.Beacon == null)
            {
                t.Beacon = t.Lights.transform.Find("Beacon")?.GetComponent<Light>();
            }
        }

        /// <summary>The name of the light rig child <see cref="CreateLights"/> adds.</summary>
        public const string LightsName = "Groomer lights";

        /// <summary>
        /// Switches a groomer's lights (groomer-visuals "Groomer lights"): the light rig (created on first use) and the
        /// lamp lenses of its model, including a winch groomer model shown inside it, on or off together. Returns the
        /// light rig, null when off and never created.
        /// </summary>
        public static GameObject ShowLights(ServiceVehicleView view, bool on)
        {
            var lights = view.transform.Find(LightsName)?.gameObject;
            if (on && lights == null)
            {
                lights = CreateLights(view.transform, out _);
            }

            if (lights != null && lights.activeSelf != on)
            {
                lights.SetActive(on);
            }

            foreach (var v in view.GetComponentsInChildren<ServiceVehicleView>(true))
            {
                v.SetLamps(on);
            }

            return lights;
        }

        /// <summary>Two headlights lighting the snow ahead and an amber beacon on the cab (groomer-visuals "Groomer lights").</summary>
        public static GameObject CreateLights(Transform vehicle, out Light beacon)
        {
            var root = new GameObject(LightsName);
            root.transform.SetParent(vehicle, false);
            foreach (var x in new[] { -1.4f, 1.4f })
            {
                var go = new GameObject("Headlight");
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(x, 2.2f, 3.5f);
                go.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
                var light = go.AddComponent<Light>();
                light.type = LightType.Spot;
                light.range = 45f;
                light.spotAngle = 60f;
                light.intensity = 8f;
                light.color = new Color(1f, 0.96f, 0.86f);
                light.shadows = LightShadows.None;
            }

            var b = new GameObject("Beacon");
            b.transform.SetParent(root.transform, false);
            b.transform.localPosition = new Vector3(0f, 3.4f, 0.5f);
            beacon = b.AddComponent<Light>();
            beacon.type = LightType.Point;
            beacon.range = 12f;
            beacon.intensity = 6f;
            beacon.color = new Color(1f, 0.6f, 0.05f);
            beacon.shadows = LightShadows.None;
            return root;
        }

        /// <summary>Shows the winch groomer model in place of the piste groomer's body once converted.</summary>
        private static void ShowKind(Tracked t, GroomerKind kind)
        {
            if (kind != GroomerKind.Winch || t.Winch != null)
            {
                return;
            }

            var services = FindFirstObjectByType<ServiceBuildingPresenter>();
            var prefab = services != null && services.Vehicles != null ? services.Vehicles.Get(ServiceVehicleKind.WinchGroomer) : null;
            var body = t.View.transform.Find("Body");
            if (prefab == null || body == null)
            {
                return;
            }

            var winch = Object.Instantiate(prefab, t.View.transform);
            winch.name = "Winch groomer model";
            winch.transform.localPosition = Vector3.zero;
            winch.transform.localRotation = Quaternion.identity;
            body.gameObject.SetActive(false);
            winch.SetLamps(t.Away);
            t.Winch = winch.gameObject;
        }
    }
}
