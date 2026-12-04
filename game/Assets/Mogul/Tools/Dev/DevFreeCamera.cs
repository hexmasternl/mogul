using Mogul.Presentation.Terrain;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UIElements;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Mogul.Tools.Dev
{
    /// <summary>
    /// A development free camera for sandboxes (tow lifts task 7.1) until the game camera rig lands
    /// (game-play-navigation). It orbits a focus point on the ground. One-finger or left-mouse drag pans; two
    /// fingers pinch to zoom and twist to rotate; the wheel zooms; right-mouse drag rotates and tilts; WASD or the
    /// arrows pan, Q/E rotate, R/F tilt. A drag that a build tool claimed (<see cref="BuildPointer.Claimed"/>)
    /// or that starts on the UI is left alone, so tapping and dragging previews never moves the camera.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class DevFreeCamera : MonoBehaviour
    {
        [SerializeField] private Vector3 _focus = new Vector3(300f, 0f, 400f);
        [SerializeField] private float _distance = 350f;
        [SerializeField] private float _yaw = 20f;
        [SerializeField] private float _pitch = 40f;

        public const float MinDistance = 20f;
        public const float MaxDistance = 3000f;
        public const float MinPitch = 8f;
        public const float MaxPitch = 85f;

        private BaseMapLoader _loader;
        private Vector2 _lastPointer;
        private bool _panning;
        private float _lastPinch;
        private float _lastTwist;

        public Vector3 Focus
        {
            get => _focus;
            set => _focus = value;
        }

        public float Distance
        {
            get => _distance;
            set => _distance = Mathf.Clamp(value, MinDistance, MaxDistance);
        }

        public float Yaw
        {
            get => _yaw;
            set => _yaw = value;
        }

        public float Pitch
        {
            get => _pitch;
            set => _pitch = Mathf.Clamp(value, MinPitch, MaxPitch);
        }

        private void OnEnable() => EnhancedTouchSupport.Enable();

        private void Start()
        {
            _loader = FindFirstObjectByType<BaseMapLoader>();
            Apply();
        }

        private void LateUpdate()
        {
            var dt = Time.unscaledDeltaTime;
            Keys(dt);
            if (Touch.activeTouches.Count >= 2)
            {
                Pinch();
            }
            else
            {
                _lastPinch = 0f;
                Mouse();
            }

            Apply();
        }

        /// <summary>Places the camera from focus, distance, yaw and pitch, keeping the focus on the ground.</summary>
        public void Apply()
        {
            if (_loader != null && _loader.IsLoaded)
            {
                _focus.y = BaseMapLoader.WorldY(_loader.AltitudeAt(_focus));
            }

            var rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            transform.SetPositionAndRotation(_focus - rotation * Vector3.forward * _distance, rotation);
            if (_loader != null && _loader.IsLoaded)
            {
                var p = transform.position;
                var ground = BaseMapLoader.WorldY(_loader.AltitudeAt(p)) + 5f;
                if (p.y < ground)
                {
                    transform.position = new Vector3(p.x, ground, p.z);
                }
            }
        }

        private void Keys(float dt)
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || Mogul.Simulation.Viewing.TextInputFocus.Active) // typing in a text field (lift-pass-pricing)
            {
                return;
            }

            var move = Vector2.zero;
            move.y += keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f;
            move.y -= keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f;
            move.x += keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f;
            move.x -= keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f;
            Pan(move * (_distance * 0.8f * dt));
            _yaw += ((keyboard.eKey.isPressed ? 1f : 0f) - (keyboard.qKey.isPressed ? 1f : 0f)) * 60f * dt;
            Pitch += ((keyboard.rKey.isPressed ? 1f : 0f) - (keyboard.fKey.isPressed ? 1f : 0f)) * 40f * dt;
        }

        private void Mouse()
        {
            var pointer = Pointer.current;
            if (pointer == null)
            {
                return;
            }

            var position = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame)
            {
                _panning = !BuildPointer.Claimed && !OverUi(position);
                _lastPointer = position;
            }

            if (pointer.press.isPressed && _panning && !BuildPointer.Claimed)
            {
                var delta = position - _lastPointer;
                var metresPerPixel = 2f * _distance * Mathf.Tan(Camera.main != null ? Camera.main.fieldOfView * 0.5f * Mathf.Deg2Rad : 0.5f) / Screen.height;
                Pan(-delta * metresPerPixel);
            }

            if (pointer.press.wasReleasedThisFrame)
            {
                _panning = false;
            }

            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null)
            {
                var scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f && !OverUi(position))
                {
                    Distance = _distance * Mathf.Pow(0.9f, Mathf.Sign(scroll));
                }

                if (mouse.rightButton.isPressed)
                {
                    var delta = position - _lastPointer;
                    _yaw += delta.x * 0.2f;
                    Pitch -= delta.y * 0.15f;
                }
            }

            _lastPointer = position;
        }

        private void Pinch()
        {
            var a = Touch.activeTouches[0].screenPosition;
            var b = Touch.activeTouches[1].screenPosition;
            var span = Vector2.Distance(a, b);
            var twist = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            if (_lastPinch > 0f && !BuildPointer.Claimed)
            {
                Distance = _distance * _lastPinch / Mathf.Max(span, 1f);
                _yaw -= Mathf.DeltaAngle(_lastTwist, twist);
            }

            _lastPinch = span;
            _lastTwist = twist;
            _panning = false;
        }

        private void Pan(Vector2 screenMetres)
        {
            var right = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
            var forward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            _focus += right * screenMetres.x + forward * screenMetres.y;
            _focus.x = Mathf.Clamp(_focus.x, 0f, Mogul.Simulation.Terrain.MapAltitude.MapSize);
            _focus.z = Mathf.Clamp(_focus.z, 0f, Mogul.Simulation.Terrain.MapAltitude.MapSize);
        }

        private static bool OverUi(Vector2 screen)
        {
            foreach (var document in FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                var panel = document.rootVisualElement?.panel;
                if (panel == null)
                {
                    continue;
                }

                var picked = panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y)));
                for (var e = picked; e != null; e = e.parent)
                {
                    if (e is Button || e.ClassListContains("panel"))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
