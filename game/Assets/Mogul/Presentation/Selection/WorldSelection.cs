using Mogul.Presentation.Session;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Viewing;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mogul.Presentation.Selection
{
    /// <summary>
    /// Selects built objects with a click or a tap (object-details-panel spec "Selecting an object", design §6). A
    /// press that moves more than the camera's drag threshold is a camera drag and selects nothing; a press on the
    /// HUD selects nothing; while a build tool is active (<see cref="WorldSelectionHub.IsBlocked"/>) nothing is
    /// selected. A tap raycasts the Selectable layer only and hands the hit to <see cref="WorldSelectionHub"/>.
    /// Works the same for mouse and touch (the Input System's <see cref="Pointer"/>); right-click is never used.
    /// </summary>
    public sealed class WorldSelection : MonoBehaviour
    {
        /// <summary>The camera's drag threshold at 720 px screen height (CameraSettings.DragThreshold).</summary>
        public const float DragThresholdPx = 8f;

        [SerializeField] private Camera _camera;

        private bool _down;
        private bool _dragged;
        private bool _blockedAtPress;
        private Vector2 _pressStart;

        public Camera Camera
        {
            get => _camera != null ? _camera : Camera.main;
            set => _camera = value;
        }

        /// <summary>The drawn visitors to pick among; null: the running game's render source.</summary>
        public IVisitorRenderSource VisitorSource { get; set; }

        /// <summary>The drag threshold in screen pixels at the current resolution.</summary>
        public static float DragThreshold => DragThresholdPx * Mathf.Max(1f, Screen.height / 720f);

        private void Awake()
        {
            if (!TryGetComponent<SlopeSelectionHighlight>(out _))
            {
                gameObject.AddComponent<SlopeSelectionHighlight>(); // the selected slope's outline (slope-details)
            }
        }

        private void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null)
            {
                return;
            }

            var position = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame)
            {
                PointerDown(position);
            }
            else if (_down && pointer.press.isPressed)
            {
                PointerMove(position);
            }

            if (pointer.press.wasReleasedThisFrame)
            {
                PointerUp(position);
            }
        }

        /// <summary>A press started at <paramref name="screen"/> (pixels, origin bottom left).</summary>
        public void PointerDown(Vector2 screen)
        {
            _down = true;
            _dragged = false;
            _pressStart = screen;
            _blockedAtPress = WorldSelectionHub.IsBlocked || (PointerOverUi.Current != null && PointerOverUi.Current.IsOverUi(screen));
        }

        /// <summary>The pressed pointer moved to <paramref name="screen"/>: past the threshold it is a drag.</summary>
        public void PointerMove(Vector2 screen)
        {
            if (_down && Vector2.Distance(screen, _pressStart) > DragThreshold)
            {
                _dragged = true;
            }
        }

        /// <summary>The press ended at <paramref name="screen"/>; a tap selects what it hit. True when something was selected.</summary>
        public bool PointerUp(Vector2 screen)
        {
            if (!_down)
            {
                return false;
            }

            PointerMove(screen);
            _down = false;
            if (_dragged || _blockedAtPress || WorldSelectionHub.IsBlocked)
            {
                return false;
            }

            return SelectAt(screen);
        }

        /// <summary>Selects the object under <paramref name="screen"/>, if any; true when something was selected.</summary>
        public bool SelectAt(Vector2 screen)
        {
            return TryPick(screen, out var target) && WorldSelectionHub.Select(target);
        }

        /// <summary>The selectable object under <paramref name="screen"/>, without selecting it.</summary>
        public bool TryPick(Vector2 screen, out SelectionTarget target)
        {
            target = default;
            var camera = Camera;
            if (camera == null)
            {
                return false;
            }

            // A visitor under the tap wins over a structure (visitor-inspection "Visitor in front of a lift").
            var visitor = VisitorPicker.Pick(camera, VisitorSource ?? (SimulationRunner.Current != null ? SimulationRunner.Current.GetComponent<VisitorRenderSource>() : null), screen);
            if (visitor > 0)
            {
                target = new SelectionTarget(SelectionKind.Visitor, visitor);
                return true;
            }

            Physics.SyncTransforms();
            var ray = camera.ScreenPointToRay(screen);
            var selectable = Physics.Raycast(ray, out var hit, camera.farClipPlane, SelectionColliders.Mask, QueryTriggerInteraction.Collide)
                ? hit.collider.GetComponentInParent<WorldSelectable>()
                : null;
            if (selectable != null)
            {
                target = selectable.Target;
                return true;
            }

            // A built slope under the tap (slope-details "Selecting a slope"): slopes have no colliders, so the ground
            // point is looked up in the slope network.
            var ground = GroundAt != null ? GroundAt(screen) : TerrainPoint(ray);
            var structure = ground.HasValue ? (InfrastructureAt ?? SessionInfrastructureAt)(ground.Value) : null;
            if (structure.HasValue)
            {
                target = structure.Value; // a parking lot or bus stop under the tap (game-play-parking-roads-shuttle 6.4)
                return true;
            }

            var slope = ground.HasValue ? (SlopeAt ?? SessionSlopeAt)(ground.Value) : 0;
            if (slope > 0)
            {
                target = new SelectionTarget(SelectionKind.Slope, slope);
                return true;
            }

            return false;
        }

        /// <summary>The map point under a screen point; the terrain collider when null (tests set it).</summary>
        public System.Func<Vector2, Unity.Mathematics.float2?> GroundAt { get; set; }

        /// <summary>The id of the built slope at a map point (0 when none); the running session's slopes when null (tests set it).</summary>
        public System.Func<Unity.Mathematics.float2, int> SlopeAt { get; set; }

        /// <summary>The parking lot or bus stop at a map point; the running session's when null (tests set it).</summary>
        public System.Func<Unity.Mathematics.float2, SelectionTarget?> InfrastructureAt { get; set; }

        private static SelectionTarget? SessionInfrastructureAt(Unity.Mathematics.float2 map)
        {
            var session = SimulationRunner.Current?.Session;
            if (session == null)
            {
                return null;
            }

            var stop = session.BusStopAt(map);
            if (stop > 0)
            {
                return new SelectionTarget(SelectionKind.BusStop, stop);
            }

            var lot = session.ParkingLotAt(map);
            return lot > 0 ? new SelectionTarget(SelectionKind.ParkingLot, lot) : (SelectionTarget?)null;
        }

        private static int SessionSlopeAt(Unity.Mathematics.float2 map) =>
            SimulationRunner.Current?.Session?.SlopeNetwork.SlopeAt(map)?.Id ?? 0;

        private static Unity.Mathematics.float2? TerrainPoint(Ray ray)
        {
            foreach (var h in Physics.RaycastAll(ray, 20000f))
            {
                if (h.collider is TerrainCollider)
                {
                    return new Unity.Mathematics.float2(h.point.x, h.point.z);
                }
            }

            return null;
        }
    }
}
