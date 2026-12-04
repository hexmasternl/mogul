using Mogul.Simulation.Viewing;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

namespace Mogul.Presentation.Viewing
{
    /// <summary>
    /// Mouse, keyboard and touch input for the game camera (navigation design §4, §8): left-drag pans with the
    /// grabbed ground point under the pointer, right/middle-drag rotates, Ctrl + right-drag tilts, the wheel zooms
    /// about the pointer, WASD/arrows pan, Q/E rotate and R/F tilt. Touch goes through <see cref="TouchGestures"/>.
    /// A press, scroll or touch that starts over the HUD is ignored; a drag that started on the map keeps going over
    /// it. A press that moves less than the drag threshold stays a click.
    /// </summary>
    [DefaultExecutionOrder(100)] // after build tools have claimed or released the pointer this frame
    [RequireComponent(typeof(CameraRig))]
    public sealed class CameraInput : MonoBehaviour
    {
        private CameraRig _rig;
        private MogulInputActions _actions;
        private TouchGestures _touch;

        private bool _pressing;
        private bool _panning;
        private float2 _pressStart;
        private bool _orbiting;
        private float2 _lastPointer;
        private int _touchFrame = -1;

        /// <summary>
        /// True while a build tool owns the pointer drag (Mogul.Tools' BuildPointer forwards to this): the camera does
        /// not start or continue a pan.
        /// </summary>
        public static bool PointerClaimed { get; set; }

        /// <summary>
        /// True while a build tool uses the rotate keys (Q / E) for its preview (game-play-build-appartments design §7):
        /// the camera does not rotate on them. On-screen camera rotation still works.
        /// </summary>
        public static bool RotateKeysClaimed { get; set; }

        /// <summary>
        /// True while a build tool uses the mouse wheel (game-play-terrain-editor design §6: the flatten mask's size): the
        /// camera skips its wheel zoom. Pinch and the on-screen zoom buttons still work.
        /// </summary>
        public static bool ScrollClaimed { get; set; }

        /// <summary>Wheel notches in a raw <c>Zoom</c> value: ±1 per notch with uniform scroll deltas, ±120 with raw platform deltas.</summary>
        public static float ScrollNotches(float scroll) => math.abs(scroll) > 3f ? scroll / 120f : scroll;

        /// <summary>UI scale: reference pixels (1920 × 1080, matched half by width, half by height) to screen pixels.</summary>
        public static float ReferenceScale => math.sqrt(math.max(Screen.width, 1) / 1920f * (math.max(Screen.height, 1) / 1080f));

        public CameraRig Rig => _rig;

        /// <summary>True from the moment a left press passed the drag threshold until it is released.</summary>
        public bool IsPanning => _panning;

        private CameraSettingsAsset Settings => _rig.Settings;

        private float DragThreshold => (Settings != null ? Settings.DragThreshold : 8f) * ReferenceScale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PointerClaimed = false;
            RotateKeysClaimed = false;
            ScrollClaimed = false;
        }

        private void Awake()
        {
            _rig = GetComponent<CameraRig>();
            _actions = new MogulInputActions();
            _touch = new TouchGestures(_rig);
        }

        private void OnEnable()
        {
            _actions.Camera.Enable();
            EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            _actions.Camera.Disable();
            EndPan();
            _touch.Cancel();
            EnhancedTouchSupport.Disable();
        }

        private void OnDestroy()
        {
            _actions?.Dispose();
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            _touch.Settings = Settings;
            if (_touch.Update())
            {
                _touchFrame = Time.frameCount;
                EndPan();
                _orbiting = false;
            }
            else if (Time.frameCount - _touchFrame > 1)
            {
                // Touch on some platforms also moves the mouse: only read the mouse when no finger was down lately.
                Mouse();
            }

            Keys(dt);
        }

        private void Mouse()
        {
            var camera = _actions.Camera;
            var pointer = (float2)camera.Point.ReadValue<Vector2>();

            // Left button: click or pan.
            if (camera.Drag.WasPressedThisFrame())
            {
                _pressing = !PointerClaimed && !PointerOverUi.Check(pointer);
                _pressStart = pointer;
            }

            if (_pressing && camera.Drag.IsPressed())
            {
                if (PointerClaimed || !_rig.PanEnabled)
                {
                    EndPan();
                    _pressing = false;
                }
                else if (!_panning && math.distance(pointer, _pressStart) > DragThreshold)
                {
                    _panning = _rig.BeginDrag(_pressStart);
                    _pressing = _panning;
                }

                if (_panning)
                {
                    _rig.Drag(pointer);
                }
            }

            if (camera.Drag.WasReleasedThisFrame() || (!camera.Drag.IsPressed() && (_pressing || _panning)))
            {
                EndPan();
                _pressing = false;
            }

            // Right or middle button: rotate, or tilt with Ctrl.
            if (camera.Orbit.WasPressedThisFrame())
            {
                _orbiting = !PointerOverUi.Check(pointer);
                _lastPointer = pointer;
            }

            if (_orbiting && camera.Orbit.IsPressed())
            {
                var delta = (pointer - _lastPointer) / ReferenceScale;
                if (camera.TiltModifier.IsPressed())
                {
                    _rig.Tilt(-delta.y * (Settings != null ? Settings.TiltDegreesPerPixel : 0.15f));
                }
                else
                {
                    _rig.Rotate(-delta.x * (Settings != null ? Settings.OrbitDegreesPerPixel : 0.25f));
                }
            }
            else
            {
                _orbiting = false;
            }

            _lastPointer = pointer;

            // Wheel: zoom about the pointer.
            var scroll = camera.Zoom.ReadValue<float>();
            if (!ScrollClaimed && math.abs(scroll) > 1e-3f && !PointerOverUi.Check(pointer))
            {
                _rig.ZoomAt(pointer, ScrollNotches(scroll));
            }
        }

        private void Keys(float dt)
        {
            // Typing in a UI text field (the resort name) never moves the camera (game-hud-resort-menu design §10).
            if (TextInputFocus.Active)
            {
                return;
            }

            var camera = _actions.Camera;
            var move = (float2)camera.Move.ReadValue<Vector2>();
            if (math.lengthsq(move) > 1e-6f)
            {
                _rig.KeyPan(math.lengthsq(move) > 1f ? math.normalize(move) : move, dt);
            }

            var rotate = RotateKeysClaimed ? 0f : camera.Rotate.ReadValue<float>();
            if (math.abs(rotate) > 1e-3f)
            {
                _rig.Rotate(rotate * (Settings != null ? Settings.KeyRotateSpeed : 90f) * dt);
            }

            var tilt = camera.Tilt.ReadValue<float>();
            if (math.abs(tilt) > 1e-3f)
            {
                _rig.Tilt(tilt * (Settings != null ? Settings.KeyTiltSpeed : 40f) * dt);
            }
        }

        private void EndPan()
        {
            if (_panning)
            {
                _rig.EndDrag();
            }

            _panning = false;
        }
    }
}
