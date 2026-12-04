using Mogul.Presentation.Viewing;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Mogul.Tools.Terrain
{
    /// <summary>
    /// Pointer and keyboard input of the terrain editor (design §5–7). Mouse and pen: the unpinned mask follows the
    /// cursor, a click pins it (or moves the pin). Touch: a tap pins it (or moves the pin). A drag that starts on the
    /// pinned square moves it (claimed from the camera); any other drag is the camera's. The wheel (read through
    /// the camera's Zoom action, which this tool claims) and [ / ] resize one step per notch or key; Enter confirms,
    /// Escape unpins and then closes.
    /// </summary>
    public sealed partial class TerrainEditorTool
    {
        /// <summary>A press that moves less than this is a tap or click (reference pixels).</summary>
        public const float TapSlopPixels = 10f;

        /// <summary>While dragging the pinned square, it is planned again once it moved this far (m).</summary>
        public const float DragReplanMetres = 0.5f;

        private bool _pressing;
        private bool _pressOverUi;
        private bool _pressTouch;
        private bool _dragging;
        private bool _grabbed;
        private Vector2 _pressStart;
        private float2 _grabOffset;
        private float2 _lastDragTarget;
        private Vector2 _lastHover = new Vector2(float.NaN, float.NaN);
        private float _scrollNotches;
        private MogulInputActions _actions;

        /// <summary>Half the 44 px hit target of a bend handle (reference pixels).</summary>
        public const float HandlePixels = 22f;

        private static float UiScale => Mathf.Max(1f, Screen.height / 1080f);

        /// <summary>Wheel notches not yet turned into a size step (a high-resolution wheel needs a full notch).</summary>
        public float PendingScrollNotches => _scrollNotches;

        partial void ReadInput()
        {
            BuildPointer.ScrollClaimed = Stepwise != null ? Stepwise.CapturesWheel : Option != null;
            ReadKeyboard();
            if (!IsActive)
            {
                return;
            }

            if (Stepwise != null)
            {
                var pointer = Pointer.current;
                var around = pointer != null && ScreenToMap(pointer.position.ReadValue(), out var p) ? p : default;
                Stepwise.Tick(Time.unscaledDeltaTime, ScreenMetres(around, HandlePixels * UiScale, 4f));
            }

            ReadWheel();
            ReadPointer();
        }

        partial void ResetPointer()
        {
            _pressing = false;
            _dragging = false;
            _grabbed = false;
            _scrollNotches = 0f;
            BuildPointer.Claimed = false;
            var pointer = Pointer.current;
            _lastHover = pointer != null ? pointer.position.ReadValue() : new Vector2(float.NaN, float.NaN);
        }

        /// <summary>Wheel notches (from the camera's Zoom action) resize the mask; partial notches add up.</summary>
        public void Scroll(float notches)
        {
            if (!IsActive)
            {
                return;
            }

            _scrollNotches += notches;
            var steps = (int)math.trunc(_scrollNotches);
            if (steps != 0)
            {
                _scrollNotches -= steps;
                Resize(steps);
            }
        }

        private void ReadWheel()
        {
            if (_actions == null)
            {
                _actions = new MogulInputActions();
                _actions.Camera.Enable();
            }

            var scroll = _actions.Camera.Zoom.ReadValue<float>();
            if (math.abs(scroll) <= 1e-3f)
            {
                return;
            }

            var pointer = Pointer.current;
            if (pointer != null && IsOverUi(pointer.position.ReadValue()))
            {
                return;
            }

            Scroll(CameraInput.ScrollNotches(scroll));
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

            if (keyboard.leftBracketKey.wasPressedThisFrame)
            {
                Smaller();
            }

            if (keyboard.rightBracketKey.wasPressedThisFrame)
            {
                Larger();
            }

            // Draw slope: - and = set the width, Ctrl+Z undoes (optional extras; every action has a button).
            if (keyboard.minusKey.wasPressedThisFrame || keyboard.numpadMinusKey.wasPressedThisFrame)
            {
                ChangeWidth(-1);
            }

            if (keyboard.equalsKey.wasPressedThisFrame || keyboard.numpadPlusKey.wasPressedThisFrame)
            {
                ChangeWidth(1);
            }

            if (keyboard.zKey.wasPressedThisFrame && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed
                                                      || keyboard.leftCommandKey.isPressed || keyboard.rightCommandKey.isPressed))
            {
                RunAction("slope-undo");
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
                _grabbed = false;
                if (!_pressOverUi && Stepwise != null && ScreenToMap(position, out var grabAt) && Stepwise.TryGrab(grabAt, GrabRadius(grabAt)))
                {
                    _grabbed = true;
                    _grabOffset = float2.zero;
                    _lastDragTarget = grabAt;
                }
                else if (!_pressOverUi && State == TerrainEditorState.Pinned && ScreenToMap(position, out var at) && Option.IsOnPinned(at))
                {
                    _grabbed = true;
                    _grabOffset = Flatten != null ? Flatten.Centre - at : float2.zero;
                    _lastDragTarget = at + _grabOffset;
                }

                BuildPointer.Claimed = _grabbed;
            }

            if (!_pressing)
            {
                // Mouse and pen hover: the unpinned mask follows the cursor while it is not over the UI.
                if (!touch && position != _lastHover)
                {
                    _lastHover = position;
                    if (State == TerrainEditorState.Following && !IsOverUi(position) && ScreenToMap(position, out var map))
                    {
                        Follow(map);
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

                if (_dragging && _grabbed && Stepwise != null && ScreenToMap(position, out var dragAt))
                {
                    if (math.distance(dragAt, _lastDragTarget) >= DragReplanMetres)
                    {
                        _lastDragTarget = dragAt;
                        Stepwise.Drag(dragAt);
                        ShowStep();
                    }
                }
                else if (_dragging && _grabbed && ScreenToMap(position, out var map))
                {
                    var target = map + _grabOffset;
                    if (math.distance(target, _lastDragTarget) >= DragReplanMetres)
                    {
                        _lastDragTarget = target;
                        Pin(target);
                    }
                }
            }

            if (pointer.press.wasReleasedThisFrame)
            {
                var tap = !_pressOverUi && !_dragging;
                var grabbed = _grabbed;
                _pressing = false;
                _grabbed = false;
                _dragging = false;
                _lastHover = position;
                BuildPointer.Claimed = false;
                if (grabbed && Stepwise != null)
                {
                    var released = ScreenToMap(position, out var end) ? end : _lastDragTarget;
                    Stepwise.Release(released);
                    if (tap)
                    {
                        Pin(released);
                    }

                    ShowStep();
                }
                else if (tap && !grabbed)
                {
                    TapScreen(position); // a tap on the pinned square itself leaves it where it is
                }
                else if (grabbed && !tap && ScreenToMap(position, out var map))
                {
                    Pin(map + _grabOffset);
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

        private void OnDisable()
        {
            _actions?.Camera.Disable(); // disposing enabled actions leaks (Input System assert)
            _actions?.Dispose();
            _actions = null;
        }
    }
}
