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
            if (!Physics.Raycast(ray, out var hit, camera.farClipPlane, SelectionColliders.Mask, QueryTriggerInteraction.Collide))
            {
                return false;
            }

            var selectable = hit.collider.GetComponentInParent<WorldSelectable>();
            if (selectable == null)
            {
                return false;
            }

            target = selectable.Target;
            return true;
        }
    }
}
