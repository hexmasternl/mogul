using System.Collections.Generic;
using Mogul.Simulation.Viewing;
using Unity.Mathematics;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Mogul.Presentation.Viewing
{
    /// <summary>
    /// Touch gestures for the game camera (navigation design §8). One finger pans like a mouse drag. Two fingers pan
    /// with their centroid, pinch to zoom and twist to rotate, all at once about the ground between them; pinch and
    /// twist start only past small dead zones. When the first 12 px are both fingers moving up or down together
    /// (spacing change &lt; 10 %, twist &lt; 5°), the gesture locks to tilt until a finger lifts. Lifting one of two
    /// fingers re-anchors a one-finger pan on the other, so nothing jumps. Fingers that land on the HUD are ignored.
    /// </summary>
    public sealed class TouchGestures
    {
        public const float TiltLockPixels = 12f;
        public const float TiltLockSpacing = 0.10f;
        public const float TiltLockTwist = 5f;
        public const float TwistDeadZone = 2f;
        public const float PinchDeadZone = 0.02f;

        private enum Mode
        {
            None,
            OneFinger,
            TwoUndecided,
            TwoFree,
            TwoTilt,
        }

        private readonly CameraRig _rig;
        private readonly HashSet<int> _ignored = new HashSet<int>();
        private readonly List<Touch> _fingers = new List<Touch>(2);

        private Mode _mode;
        private int _firstId = -1;
        private int _secondId = -1;

        // One finger.
        private float2 _pressStart;
        private bool _panning;

        // Two fingers: values at the gesture start and on the previous frame.
        private float2 _startCentroid;
        private float _startSpacing;
        private float _startAngle;
        private float2 _lastCentroid;
        private float _lastSpacing;
        private float _lastAngle;
        private bool _pinchActive;
        private bool _twistActive;

        public TouchGestures(CameraRig rig) => _rig = rig;

        public CameraSettingsAsset Settings { get; set; }

        private static float Scale => CameraInput.ReferenceScale;

        private float DragThreshold => (Settings != null ? Settings.DragThreshold : 8f) * Scale;

        /// <summary>Handles this frame's touches; true when any finger is down (the mouse is then left alone).</summary>
        public bool Update()
        {
            if (!EnhancedTouchSupport.enabled)
            {
                return false;
            }

            _fingers.Clear();
            var any = false;
            foreach (var touch in Touch.activeTouches)
            {
                any = true;
                var id = touch.touchId;
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    _ignored.Remove(id);
                    if (CameraInput.PointerClaimed || PointerOverUi.Check(touch.screenPosition))
                    {
                        _ignored.Add(id);
                    }
                }

                if (_ignored.Contains(id) || touch.phase == UnityEngine.InputSystem.TouchPhase.Ended
                                          || touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    continue;
                }

                _fingers.Add(touch);
            }

            if (!any)
            {
                _ignored.Clear();
            }

            if (CameraInput.PointerClaimed || !_rig.PanEnabled)
            {
                Cancel();
                return any;
            }

            // Keep the same two fingers while they are down.
            SortFingers();
            switch (_fingers.Count)
            {
                case 0:
                    Cancel();
                    break;
                case 1:
                    OneFinger(_fingers[0]);
                    break;
                default:
                    TwoFingers(_fingers[0], _fingers[1]);
                    break;
            }

            return any;
        }

        public void Cancel()
        {
            if (_mode != Mode.None)
            {
                _rig.EndDrag();
            }

            _mode = Mode.None;
            _panning = false;
            _firstId = _secondId = -1;
        }

        private void SortFingers()
        {
            if (_fingers.Count < 2)
            {
                return;
            }

            // Prefer the fingers of the running gesture, in their order.
            _fingers.Sort((a, b) => Rank(a).CompareTo(Rank(b)));
        }

        private int Rank(Touch t) => t.touchId == _firstId ? 0 : t.touchId == _secondId ? 1 : 2;

        private void OneFinger(Touch finger)
        {
            var position = (float2)finger.screenPosition;
            if (_mode != Mode.OneFinger || finger.touchId != _firstId)
            {
                var fromTwo = _mode == Mode.TwoFree || _mode == Mode.TwoTilt || _mode == Mode.TwoUndecided;
                // A two-finger pan hands over without letting go: ending the drag would slide the focus along the
                // view ray onto the ground (EndDrag), a jump of the focus whenever the ground under it has another
                // height than when the fingers grabbed it.
                var handOver = fromTwo && _panning;
                if (_mode != Mode.None && !handOver)
                {
                    _rig.EndDrag();
                }

                _mode = Mode.OneFinger;
                _firstId = finger.touchId;
                _secondId = -1;
                _pressStart = position;

                // Re-anchor on the remaining finger at once, so lifting one of two fingers does not jump.
                _panning = fromTwo && (handOver ? _rig.Regrab(position) : _rig.BeginDrag(position));
            }

            if (!_panning && math.distance(position, _pressStart) > DragThreshold)
            {
                _panning = _rig.BeginDrag(_pressStart);
            }

            if (_panning)
            {
                _rig.Drag(position);
            }
        }

        private void TwoFingers(Touch a, Touch b)
        {
            var pa = (float2)a.screenPosition;
            var pb = (float2)b.screenPosition;
            var centroid = (pa + pb) * 0.5f;
            var spacing = math.max(math.distance(pa, pb), 1f);
            var angle = math.degrees(math.atan2(pb.y - pa.y, pb.x - pa.x));

            var newPair = _firstId != a.touchId || _secondId != b.touchId
                          || !(_mode == Mode.TwoUndecided || _mode == Mode.TwoFree || _mode == Mode.TwoTilt);
            if (newPair)
            {
                if (_mode != Mode.None)
                {
                    _rig.EndDrag();
                }

                _firstId = a.touchId;
                _secondId = b.touchId;
                _mode = Mode.TwoUndecided;
                _panning = false;
                _startCentroid = _lastCentroid = centroid;
                _startSpacing = _lastSpacing = spacing;
                _startAngle = _lastAngle = angle;
                _pinchActive = _twistActive = false;
                return;
            }

            var totalMove = centroid - _startCentroid;
            var totalSpacing = math.abs(spacing / _startSpacing - 1f);
            var totalTwist = math.abs(CameraRigMath.DeltaHeading(_startAngle, angle));

            if (_mode == Mode.TwoUndecided)
            {
                if (totalSpacing >= TiltLockSpacing || totalTwist >= TiltLockTwist)
                {
                    StartFree(centroid);
                }
                else if (math.length(totalMove) >= TiltLockPixels * Scale)
                {
                    var paDelta = pa - FingerStart(a);
                    var pbDelta = pb - FingerStart(b);
                    var vertical = math.abs(totalMove.y) > 2f * math.abs(totalMove.x)
                                   && math.sign(paDelta.y) == math.sign(pbDelta.y)
                                   && math.abs(paDelta.y) > math.abs(paDelta.x) && math.abs(pbDelta.y) > math.abs(pbDelta.x);
                    if (vertical)
                    {
                        _mode = Mode.TwoTilt;
                    }
                    else
                    {
                        StartFree(centroid);
                    }
                }
            }

            if (_mode == Mode.TwoTilt)
            {
                var dy = (centroid.y - _lastCentroid.y) / Scale;
                _rig.Tilt(-dy * (Settings != null ? Settings.TiltDegreesPerPixel : 0.15f));
            }
            else if (_mode == Mode.TwoFree && _panning)
            {
                _pinchActive |= totalSpacing >= PinchDeadZone;
                _twistActive |= totalTwist >= TwistDeadZone;
                var k = _pinchActive ? _lastSpacing / spacing : 1f;
                var twist = _twistActive ? CameraRigMath.DeltaHeading(_lastAngle, angle) : 0f;
                _rig.Gesture(centroid, k, twist);
            }

            _lastCentroid = centroid;
            _lastSpacing = spacing;
            _lastAngle = angle;
        }

        private void StartFree(float2 centroid)
        {
            _mode = Mode.TwoFree;
            // Grab the ground under the current centroid, and apply the pinch and twist since the fingers landed,
            // so the dead zones and the tilt-lock wait cost no turn or zoom.
            _panning = _rig.BeginDrag(centroid);
            _lastSpacing = _startSpacing;
            _lastAngle = _startAngle;
        }

        private static float2 FingerStart(Touch touch) => touch.startScreenPosition;
    }
}
