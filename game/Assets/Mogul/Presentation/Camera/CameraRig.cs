using System;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using Unity.Cinemachine;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Viewing
{
    /// <summary>
    /// The game camera (navigation design §1–7, spec camera-navigation). It owns the current and the target view: input
    /// changes the target, and the current view eases towards it, frame-rate independent. A drag or a two-finger
    /// gesture moves both at once, so the ground stays under the pointer. Every frame it applies the zoom and pitch
    /// limits, keeps the target focus on the map inside the map-edge margin, raises the pitch to keep the terrain clearance, and writes
    /// the <see cref="CinemachineCamera"/>'s transform for the Brain to render.
    /// </summary>
    [DefaultExecutionOrder(-100)] // LateUpdate before the CinemachineBrain reads the camera
    public sealed class CameraRig : MonoBehaviour, ICameraControls, ICameraFollow
    {
        [SerializeField] private CameraSettingsAsset _settings;
        [SerializeField] private BaseMapLoader _loader;
        [SerializeField] private CinemachineCamera _camera;

        // The target: what input asks for.
        private float2 _targetFocus;
        private float _targetHeading; // not wrapped, so the easing never turns the long way
        private float _targetDistance;
        private float _targetTilt;

        // The current view on screen.
        private float2 _focus;
        private float _heading;
        private float _distance;
        private float _tilt;
        private float _focusY;
        private float _raise; // pitch added for the terrain clearance (design §7)

        // A drag or gesture in progress: the grabbed ground point and the frozen focus altitude.
        private bool _grabbing;
        private float3 _anchor;

        private bool _started;
        private Func<float2, float> _groundFunction;

        // Also set up outside Play mode (Mogul ▸ Capture overview poses the rig without Awake).
        private Func<float2, float> Ground => _groundFunction ??= GroundY;

        /// <summary>The game camera of the running game, or null.</summary>
        public static CameraRig Current { get; private set; }

        public CameraSettingsAsset Settings
        {
            get => _settings;
            set => _settings = value;
        }

        public BaseMapLoader Loader
        {
            get => _loader;
            set => _loader = value;
        }

        public CinemachineCamera VirtualCamera
        {
            get => _camera;
            set => _camera = value;
        }

        /// <summary>Build tools turn this off while they own the pointer drag (design "Risks").</summary>
        public bool PanEnabled { get; set; } = true;

        public bool IgnoreLimits { get; set; }

        /// <summary>How far the focus stays inside the map's edge (m), from the camera settings.</summary>
        public float MapEdgeMargin => _settings != null ? _settings.MapEdgeMargin : CameraSettingsAsset.DefaultMapEdgeMargin;

        /// <summary>The loaded map's size (m, x and z); <see cref="MapAltitude.MapSize"/> before it is loaded.</summary>
        public float2 MapSize => _loader != null && _loader.IsLoaded && _loader.Heights != null
            ? new float2(_loader.Heights.WidthMetres, _loader.Heights.DepthMetres)
            : new float2(MapAltitude.MapSize, MapAltitude.MapSize);

        public bool IsGrabbing => _grabbing;

        public CameraLimits Limits => _settings != null ? _settings.Limits : CameraLimits.Default;

        private float EasingTime => _settings != null ? _settings.EasingTime : 0.08f;

        private float ScrollStep => _settings != null ? _settings.ScrollStep : 0.85f;

        public CameraView View => new CameraView(_focus, CameraRigMath.WrapHeading(_heading), Pitch(_distance, _tilt) + _raise, _distance);

        public CameraView TargetView =>
            new CameraView(_targetFocus, CameraRigMath.WrapHeading(_targetHeading), Pitch(_targetDistance, _targetTilt), _targetDistance);

        public float3 FocusPosition => new float3(_focus.x, _focusY, _focus.y);

        public float3 CameraPosition => CameraRigMath.CameraPosition(View, _focusY);

        public float ZoomLevel => CameraRigMath.ZoomLevel(_distance, Limits);

        /// <summary>The focus altitude the camera uses now (world Y); frozen during a drag.</summary>
        public float FocusY => _focusY;

        /// <summary>The pitch added to keep the terrain clearance.</summary>
        public float ClearanceRaise => _raise;

        /// <summary>The screen the view is drawn to: the output camera's pixels and the lens's field of view.</summary>
        public ScreenFrame Frame
        {
            get
            {
                var output = UnityEngine.Camera.main;
                var size = output != null ? new float2(output.pixelWidth, output.pixelHeight) : new float2(Screen.width, Screen.height);
                return new ScreenFrame(size, _camera != null ? _camera.Lens.FieldOfView : 50f);
            }
        }

        /// <summary>The ground's world Y at a map point (0 before the map is loaded).</summary>
        public float GroundY(float2 at) =>
            _loader != null && _loader.IsLoaded ? _loader.WorldY(_loader.Heights.AltitudeAt(at.x, at.y)) : 0f;

        private void Awake()
        {
            if (_camera == null)
            {
                _camera = GetComponent<CinemachineCamera>();
            }

            if (_loader == null)
            {
                _loader = FindAnyObjectByType<BaseMapLoader>();
            }
        }

        private void OnEnable()
        {
            Current = this;
            CameraFollow.Current = this;
            CameraControls.Current = this;
        }

        private void OnDisable()
        {
            if (Current == this)
            {
                Current = null;
            }

            StopFollowing();
            if (CameraFollow.Current == (ICameraFollow)this)
            {
                CameraFollow.Current = null;
            }

            if (CameraControls.Current == (ICameraControls)this)
            {
                CameraControls.Current = null;
            }
        }

        private void Start()
        {
            if (!_started)
            {
                SetView(StartView);
            }
        }

        /// <summary>
        /// The view a new game opens with: the loaded map's own start view from its catalogue entry
        /// (game-play-map-selection 2.2), else the camera settings' start view.
        /// </summary>
        public CameraView StartView =>
            _loader != null && _loader.StartView.HasValue ? _loader.StartView.Value
            : _settings != null ? _settings.StartView : CameraSettingsAsset.DefaultStartView;

        private void LateUpdate() => Step(Time.unscaledDeltaTime);

        // --- ICameraFollow ------------------------------------------------------------------------------------

        private Func<float2?> _follow;
        private float2 _gestureOrigin;

        /// <summary>A two-finger gesture that moves its centroid further than this (px) pans, which ends following; a pinch or twist alone does not.</summary>
        public const float GesturePanPx = 12f;

        public bool IsFollowing => _follow != null;

        public event Action FollowEnded;

        public void Follow(Func<float2?> target)
        {
            _follow = target;
            if (target == null)
            {
                FollowEnded?.Invoke();
            }
        }

        public void StopFollowing()
        {
            if (_follow == null)
            {
                return;
            }

            _follow = null;
            FollowEnded?.Invoke();
        }

        /// <summary>One frame of following: the target focus goes to the target's point (so the easing is the usual frame-rate independent one).</summary>
        private void FollowStep()
        {
            if (_follow == null || _grabbing)
            {
                return;
            }

            var point = _follow();
            if (!point.HasValue)
            {
                StopFollowing();
                return;
            }

            _targetFocus = point.Value;
            ConfineTarget();
        }

        // --- ICameraControls ----------------------------------------------------------------------------------

        public void SetView(CameraView view)
        {
            _started = true;
            _targetFocus = view.Focus;
            _targetHeading = view.Heading;
            _targetDistance = view.Distance;
            _targetTilt = CameraRigMath.TiltOffsetFor(view.Pitch, view.Distance, Limits);
            ApplyLimitsToTarget();
            _focus = _targetFocus;
            _heading = _targetHeading;
            _distance = _targetDistance;
            _tilt = _targetTilt;
            _focusY = GroundY(_focus);
            _raise = RequiredRaise(0f);
            _grabbing = false;
            WriteTransform();
        }

        public void FocusOn(float2 point)
        {
            StopFollowing(); // Show me and other moves of attention end following
            _targetFocus = point;
            _grabbing = false;
            ApplyLimitsToTarget();
        }

        public void Zoom(float steps) => ScaleTarget(math.pow(ScrollStep, steps));

        public void Rotate(float degrees) => _targetHeading += degrees;

        public void Tilt(float degrees) => _targetTilt = CameraRigMath.Tilt(_targetTilt, degrees, _targetDistance, Limits, IgnoreLimits);

        public void ResetHeading() => _targetHeading = _heading + CameraRigMath.DeltaHeading(CameraRigMath.WrapHeading(_heading), 0f);

        // --- input from CameraInput and TouchGestures ----------------------------------------------------------

        /// <summary>Zooms by scroll notches about the ground under a screen point (design §5).</summary>
        public void ZoomAt(float2 screen, float notches)
        {
            var k = math.pow(ScrollStep, notches);
            if (!GroundUnder(screen, out var anchor))
            {
                ScaleTarget(k);
                return;
            }

            var target = TargetView;
            var zoomed = CameraRigMath.ZoomAbout(target, GroundY(target.Focus), _targetTilt, Ground, anchor, screen, Frame, k, Limits, IgnoreLimits);
            _targetFocus = zoomed.Focus;
            _targetDistance = zoomed.Distance;
            _targetTilt = CameraRigMath.TiltOffsetFor(zoomed.Pitch, zoomed.Distance, Limits);
            ConfineTarget();
        }

        /// <summary>Keyboard pan: <paramref name="move"/> is right / forward, −1..1, relative to the heading.</summary>
        public void KeyPan(float2 move, float dt)
        {
            StopFollowing();
            var speed = (_settings != null ? _settings.KeyPanSpeed : 0.9f) * _targetDistance * dt;
            var h = math.radians(_targetHeading);
            var forward = new float2(math.sin(h), math.cos(h));
            var right = new float2(math.cos(h), -math.sin(h));
            _targetFocus += (right * move.x + forward * move.y) * speed;
            ConfineTarget();
        }

        /// <summary>Starts a drag pan: grabs the ground under <paramref name="screen"/>. False when it is sky.</summary>
        public bool BeginDrag(float2 screen)
        {
            if (!PanEnabled || !GroundUnder(screen, out _anchor))
            {
                return false;
            }

            _grabbing = true;
            _gestureOrigin = screen;
            return true;
        }

        /// <summary>
        /// Moves the grab of a running drag or gesture onto the ground under <paramref name="screen"/> without letting
        /// go: the focus and its frozen altitude stay, so the view does not move (lifting one of two fingers). Starts a
        /// drag when none runs; ends it and returns false when <paramref name="screen"/> shows sky.
        /// </summary>
        public bool Regrab(float2 screen)
        {
            if (!_grabbing)
            {
                return BeginDrag(screen);
            }

            if (!PanEnabled || !GroundUnder(screen, out var anchor))
            {
                EndDrag();
                return false;
            }

            _anchor = anchor;
            _gestureOrigin = screen;
            return true;
        }

        /// <summary>Keeps the grabbed ground point under the pointer (design §4); current and target move together.</summary>
        public void Drag(float2 screen)
        {
            if (!_grabbing)
            {
                return;
            }

            StopFollowing(); // a drag pans
            var panned = CameraRigMath.Pan(View, _focusY, _anchor, screen, Frame);
            MoveFocusDirectly(panned.Focus);
        }

        /// <summary>
        /// Ends a drag or gesture. The focus altitude was frozen while grabbing; the focus now slides along the view
        /// ray onto the ground, so the picture does not move when the pointer lets go.
        /// </summary>
        public void EndDrag()
        {
            if (!_grabbing)
            {
                return;
            }

            _grabbing = false;
            var view = View;
            var y = _focusY;
            if (!CameraRigMath.Reground(ref view, ref y, Ground))
            {
                return;
            }

            var pitch = view.Pitch - _raise;
            _focus = view.Focus;
            _focusY = y;
            _distance = _targetDistance = view.Distance;
            _tilt = _targetTilt = CameraRigMath.TiltOffsetFor(pitch, view.Distance, Limits);
            _targetFocus = _focus;
            ConfineTarget();
        }

        /// <summary>
        /// One frame of a two-finger gesture (design §8): zoom by <paramref name="k"/> and turn by
        /// <paramref name="degrees"/> about the grabbed point, then pan it under <paramref name="centroid"/>.
        /// </summary>
        public void Gesture(float2 centroid, float k, float degrees)
        {
            if (!_grabbing)
            {
                return;
            }

            if (math.distance(centroid, _gestureOrigin) > GesturePanPx)
            {
                StopFollowing(); // the centroid moved: a pan, not only a pinch or twist
            }

            var a = _anchor.xz;
            if (math.abs(k - 1f) > 1e-5f)
            {
                k = CameraRigMath.ClampZoomFactor(_distance, k, Limits, IgnoreLimits);
                _focus = a + k * (_focus - a);
                _focusY = _anchor.y + k * (_focusY - _anchor.y);
                _distance *= k;
                _targetDistance = _distance;
            }

            if (math.abs(degrees) > 1e-5f)
            {
                var r = math.radians(degrees);
                var d = _focus - a;
                _focus = a + new float2(d.x * math.cos(r) + d.y * math.sin(r), -d.x * math.sin(r) + d.y * math.cos(r));
                _heading += degrees;
                _targetHeading = _heading;
            }

            var panned = CameraRigMath.Pan(View, _focusY, _anchor, centroid, Frame);
            MoveFocusDirectly(panned.Focus);
        }

        // --- per frame ------------------------------------------------------------------------------------------

        /// <summary>Eases the current view towards the target and writes the camera; public so tests can pick dt.</summary>
        public void Step(float dt)
        {
            FollowStep();
            ApplyLimitsToTarget();
            var t = 1f - math.exp(-math.max(dt, 0f) / math.max(EasingTime, 1e-4f));
            if (!_grabbing)
            {
                _focus = math.lerp(_focus, _targetFocus, t);
                _focusY = math.lerp(_focusY, GroundY(_focus), t);
            }

            _heading = math.lerp(_heading, _targetHeading, t);
            _distance = math.lerp(_distance, _targetDistance, t);
            _tilt = math.lerp(_tilt, _targetTilt, t);

            // Keep the heading numbers small without changing the view.
            if (math.abs(_heading) > 3600f)
            {
                var wrap = _heading - CameraRigMath.WrapHeading(_heading);
                _heading -= wrap;
                _targetHeading -= wrap;
            }

            _raise = RequiredRaise(math.lerp(_raise, 0f, t));
            WriteTransform();
        }

        private void WriteTransform()
        {
            if (_camera == null)
            {
                return;
            }

            var view = View;
            var position = CameraRigMath.CameraPosition(view, _focusY);
            _camera.transform.SetPositionAndRotation(position, Quaternion.Euler(view.Pitch, view.Heading, 0f));
        }

        /// <summary>
        /// The clearance raise: eases down towards <paramref name="eased"/> but never below what keeps the camera
        /// clear, so it rises at once and settles smoothly.
        /// </summary>
        private float RequiredRaise(float eased)
        {
            var pitch = Pitch(_distance, _tilt);
            var view = new CameraView(_focus, CameraRigMath.WrapHeading(_heading), pitch + eased, _distance);
            if (CameraRigMath.IsClear(view, _focusY, Ground, Limits.Clearance))
            {
                return eased;
            }

            view.Pitch = pitch;
            return CameraRigMath.ApplyClearance(view, _focusY, Ground, Limits.Clearance) - pitch;
        }

        private float Pitch(float distance, float tilt) => CameraRigMath.EffectivePitch(distance, tilt, Limits, IgnoreLimits);

        private void ScaleTarget(float k) =>
            _targetDistance *= CameraRigMath.ClampZoomFactor(_targetDistance, k, Limits, IgnoreLimits);

        private void MoveFocusDirectly(float2 focus)
        {
            _targetFocus = focus;
            ConfineTarget();
            _focus = _targetFocus;
        }

        private void ApplyLimitsToTarget()
        {
            _targetDistance = CameraRigMath.ClampDistance(_targetDistance, Limits, IgnoreLimits);
            _targetTilt = CameraRigMath.Tilt(_targetTilt, 0f, _targetDistance, Limits, IgnoreLimits);
            ConfineTarget();
        }

        private void ConfineTarget()
        {
            if (IgnoreLimits)
            {
                return;
            }

            // The focus stays on the map (camera-navigation "The focus stays on the map"); the heading is free.
            _targetFocus = CameraRigMath.ClampToMap(_targetFocus, MapSize, MapEdgeMargin);
        }

        private bool GroundUnder(float2 screen, out float3 point)
        {
            CameraRigMath.ScreenRay(View, _focusY, screen, Frame, out var origin, out var direction);
            return CameraRigMath.RaycastGround(origin, direction, Ground, out point);
        }
    }
}
