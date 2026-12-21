using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Mogul.Tools.Buildings
{
    /// <summary>
    /// Pointer and keyboard input of the apartment build tool (design §4, §7). Mouse and pen: the preview follows the
    /// cursor over the terrain, a click (released within the tap slop) places on a valid spot and only moves the
    /// preview on an invalid one, a drag is the camera's. Touch: a tap moves the preview, a drag that starts on it
    /// moves it, any other drag is the camera's, and a tap never places. Keyboard: Submit places, Q / E rotate,
    /// Escape goes back, then ends.
    /// </summary>
    public sealed partial class ApartmentBuildTool
    {
        /// <summary>A press that moves less than this is a tap or click (reference pixels).</summary>
        public const float TapSlopPixels = 10f;

        /// <summary>A touch within this distance of the preview's centre drags it (or 44 px, or half its diagonal).</summary>
        public const float GrabRadiusMetres = 6f;

        public const float GrabRadiusPixels = 44f;

        private bool _pressing;
        private bool _pressOverUi;
        private bool _pressTouch;
        private bool _dragging;
        private bool _grabbed;
        private Vector2 _pressStart;
        private Vector2 _lastHover = new Vector2(float.NaN, float.NaN);

        private static float UiScale => Mathf.Max(1f, Screen.height / 1080f);

        partial void ReadInput()
        {
            BuildPointer.RotateKeysClaimed = State == ApartmentToolState.Place;
            ReadKeyboard();
            if (State == ApartmentToolState.Place)
            {
                ReadPointer();
            }
        }

        partial void ResetPointer()
        {
            _pressing = false;
            _dragging = false;
            _grabbed = false;
            BuildPointer.Claimed = false;
            BuildPointer.RotateKeysClaimed = State == ApartmentToolState.Place;
            var pointer = Pointer.current;
            _lastHover = pointer != null ? pointer.position.ReadValue() : new Vector2(float.NaN, float.NaN);
        }

        /// <summary>
        /// A mouse click on the screen: moves the preview to the terrain there and places it when the spot is valid
        /// (spec "Preview follows the mouse").
        /// </summary>
        public void ClickScreen(Vector2 screen)
        {
            if (State != ApartmentToolState.Place || !ScreenToMap(screen, out var map))
            {
                return;
            }

            MoveTo(map, true);
            if (SpotIsValid)
            {
                Place();
            }
        }

        /// <summary>Whether a press at this screen point starts on the preview (and so a touch drag moves it).</summary>
        public bool IsOnPreview(Vector2 screen)
        {
            var camera = Camera;
            if (camera == null || State != ApartmentToolState.Place)
            {
                return false;
            }

            if (Design.IsHotel && IsOnHotel(screen))
            {
                return true;
            }

            var floor = Design.IsHotel
                ? HotelCheck.IsValid || HotelCheck.Issue != Simulation.Accommodation.Hotels.HotelPlacementIssue.OutsideMap
                    ? HotelCheck.FloorAltitude
                    : Session.Field.AltitudeAt(Centre.x, Centre.y)
                : Check.IsValid || Check.Issue != Simulation.Accommodation.Apartments.PlacementIssue.OutsideMap
                    ? Check.FloorAltitude
                    : Session.Field.AltitudeAt(Centre.x, Centre.y);
            var world = new Vector3(Centre.x, Session.Profile.ToWorldY(floor) + 2f, Centre.y);
            var centre = camera.WorldToScreenPoint(world);
            if (centre.z <= 0f)
            {
                return false;
            }

            // A hotel is grabbed on any of its modules (IsOnHotel above); around its entrance block the usual radius applies.
            var reach = Mathf.Max(GrabRadiusMetres, Design.IsHotel ? 8f : math.length(Design.FootprintM) * 0.5f);
            var edge = camera.WorldToScreenPoint(world + camera.transform.right * reach);
            var radius = Mathf.Max(GrabRadiusPixels * UiScale, Vector2.Distance(centre, edge));
            return Vector2.Distance(centre, screen) <= radius;
        }

        private void ReadKeyboard()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || Mogul.Simulation.Viewing.TextInputFocus.Active) // typing in a text field (lift-pass-pricing)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                CancelAction();
                return;
            }

            if (State != ApartmentToolState.Place)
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

            // Enter on a focused tool button is handled by the button itself.
            var focused = _layer?.panel?.focusController?.focusedElement as VisualElement;
            var onToolButton = focused is Button && _layer.Contains(focused);
            if (!onToolButton && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                Submit();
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
                // Mouse and pen hover: follow the cursor once it moves, while it is not over the UI.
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

        /// <summary>
        /// The touchscreen while a finger is down or lifting (or a touch press is in progress), otherwise the current
        /// pointer: on a device with both, a touch is never read through a mouse that happens to be current.
        /// </summary>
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
