using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Mogul.Tools.FoodAndDrink
{
    /// <summary>
    /// Pointer and keyboard input of the Food &amp; drink tool, as the service tool: a mouse hover moves the preview and a
    /// click places it when the spot is valid; a touch tap only moves it (a tap never places) and a touch drag that starts
    /// on the preview drags it; Q / E turn it, Enter places and Escape goes back (to the picker, then out of the tool).
    /// Presses on the UI are ignored. Every path ends in the public methods, which tests drive directly.
    /// </summary>
    public sealed partial class VenueBuildTool
    {
        public const float TapSlopPixels = 10f;
        public const float GrabRadiusPixels = 44f;

        private bool _pressing;
        private bool _pressOverUi;
        private bool _pressTouch;
        private bool _dragging;
        private bool _grabbed;
        private Vector2 _pressStart;
        private Vector2 _lastHover = new Vector2(float.NaN, float.NaN);

        private static float UiScale => Mathf.Max(1f, Screen.height / 1080f);

        private void Update()
        {
            if (!IsActive)
            {
                return;
            }

            ReadKeyboard();
            if (State == VenueToolState.PlaceVenue)
            {
                BuildPointer.RotateKeysClaimed = true;
                ReadPointer();
            }
        }

        private void ResetPointer()
        {
            _pressing = false;
            _dragging = false;
            _grabbed = false;
            BuildPointer.Claimed = false;
            BuildPointer.RotateKeysClaimed = State == VenueToolState.PlaceVenue;
            var pointer = Pointer.current;
            _lastHover = pointer != null ? pointer.position.ReadValue() : new Vector2(float.NaN, float.NaN);
        }

        /// <summary>Escape: back to the picker while placing, out of the tool in the picker.</summary>
        public void Escape()
        {
            if (State == VenueToolState.PlaceVenue)
            {
                ReturnToPicker();
            }
            else if (State == VenueToolState.ChooseVenue)
            {
                End();
            }
        }

        /// <summary>A touch tap (or mouse hover) on the terrain: moves the preview there; never places.</summary>
        public void TapScreen(Vector2 screen)
        {
            if (ScreenToMap(screen, out var map))
            {
                MoveTo(map);
            }
        }

        /// <summary>A mouse click on the terrain: moves the preview there and places when the spot is valid.</summary>
        public void ClickScreen(Vector2 screen)
        {
            if (State != VenueToolState.PlaceVenue || !ScreenToMap(screen, out var map))
            {
                return;
            }

            MoveTo(map, true);
            if (IsValid)
            {
                Place();
            }
        }

        /// <summary>True when <paramref name="screen"/> is on the preview (at least the grab radius around its centre).</summary>
        public bool IsOnPreview(Vector2 screen)
        {
            var camera = Camera;
            if (camera == null || State != VenueToolState.PlaceVenue)
            {
                return false;
            }

            var world = new Vector3(Centre.x, Session.Profile.ToWorldY(Session.Field.AltitudeAt(Centre.x, Centre.y)) + 1f, Centre.y);
            var centre = camera.WorldToScreenPoint(world);
            if (centre.z <= 0f)
            {
                return false;
            }

            var reach = math.length(Design.FullFootprint) * 0.5f;
            var edge = camera.WorldToScreenPoint(world + camera.transform.right * reach);
            var radius = Mathf.Max(GrabRadiusPixels * UiScale, Vector2.Distance(centre, edge));
            return Vector2.Distance(centre, screen) <= radius;
        }

        private void ReadKeyboard()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || Mogul.Simulation.Viewing.TextInputFocus.Active)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Escape();
                return;
            }

            if (State != VenueToolState.PlaceVenue)
            {
                return;
            }

            if (keyboard.qKey.wasPressedThisFrame)
            {
                RotateLeft();
            }

            if (keyboard.eKey.wasPressedThisFrame)
            {
                RotateRight();
            }

            var focused = _layer?.panel?.focusController?.focusedElement as VisualElement;
            var onToolButton = focused is Button && _layer.Contains(focused);
            if (!onToolButton && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                StepBar?.Submit();
            }
        }

        private void ReadPointer()
        {
            var pointer = ActivePointer();
            if (pointer == null)
            {
                return;
            }

            var position = pointer.position.ReadValue();
            var touch = pointer is Touchscreen;
            if (pointer.press.wasPressedThisFrame)
            {
                _pressing = true;
                _dragging = false;
                _pressStart = position;
                _pressTouch = touch;
                _pressOverUi = IsOverUi(position);
                _grabbed = touch && !_pressOverUi && IsOnPreview(position);
                BuildPointer.Claimed = _grabbed;
            }

            if (!_pressing)
            {
                if (!touch && position != _lastHover)
                {
                    _lastHover = position;
                    if (!IsOverUi(position))
                    {
                        TapScreen(position);
                    }
                }

                return;
            }

            if (pointer.press.isPressed)
            {
                if (!_dragging && Vector2.Distance(position, _pressStart) > TapSlopPixels * UiScale)
                {
                    _dragging = true;
                }

                if (_dragging && _grabbed)
                {
                    TapScreen(position);
                }
            }

            if (pointer.press.wasReleasedThisFrame)
            {
                var tap = !_pressOverUi && !_dragging;
                var wasTouch = _pressTouch;
                _pressing = false;
                _grabbed = false;
                _dragging = false;
                _lastHover = position;
                BuildPointer.Claimed = false;
                if (tap)
                {
                    if (wasTouch)
                    {
                        TapScreen(position);
                    }
                    else
                    {
                        ClickScreen(position);
                    }
                }
            }
        }

        private Pointer ActivePointer()
        {
            var screen = Touchscreen.current;
            if (screen != null && (screen.press.isPressed || screen.press.wasPressedThisFrame || screen.press.wasReleasedThisFrame
                                   || (_pressing && _pressTouch)))
            {
                return screen;
            }

            return Pointer.current;
        }

        private bool IsOverUi(Vector2 screen)
        {
            var panel = _layer?.panel;
            if (panel == null)
            {
                return false;
            }

            var picked = panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y)));
            for (var e = picked; e != null; e = e.parent)
            {
                if (e is Button || e.ClassListContains("panel"))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
