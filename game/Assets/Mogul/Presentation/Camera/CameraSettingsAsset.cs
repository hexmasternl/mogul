using Mogul.Simulation.Viewing;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Viewing
{
    /// <summary>
    /// Every tunable value of the game camera (navigation design §12): the limits, the easing, the input speeds and
    /// the start view of a new game. The rig reads it every frame, so it can be tuned in Play mode. All values are
    /// placeholders until they are found with the camera read-out (<c>Content/Settings/CameraSettings.asset</c>).
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Camera settings", fileName = "CameraSettings")]
    public sealed class CameraSettingsAsset : ScriptableObject
    {
        public const string AssetPath = "Assets/Mogul/Content/Settings/CameraSettings.asset";

        [Tooltip("Zoom and pitch limits, pitch-follows-zoom and the terrain clearance.")]
        public CameraLimits Limits = CameraLimits.Default;

        [Tooltip("Easing time constant τ (s): the view comes to rest (< 1 %) within about 4 τ.")]
        [Min(0.001f)] public float EasingTime = 0.08f;

        [Tooltip("Distance factor of one scroll notch or one zoom-button tap (< 1 = closer).")]
        [Range(0.5f, 0.99f)] public float ScrollStep = 0.85f;

        [Tooltip("Keyboard pan speed, in camera distances per second.")]
        public float KeyPanSpeed = 0.9f;

        [Tooltip("Q / E and held rotate buttons (° per second).")]
        public float KeyRotateSpeed = 90f;

        [Tooltip("R / F and held tilt buttons (° per second).")]
        public float KeyTiltSpeed = 40f;

        [Tooltip("Held zoom buttons (scroll notches per second).")]
        public float HeldZoomNotchesPerSecond = 5f;

        [Tooltip("Right- or middle-drag rotation (° per reference pixel).")]
        public float OrbitDegreesPerPixel = 0.25f;

        [Tooltip("Ctrl + right-drag and two-finger tilt (° per reference pixel).")]
        public float TiltDegreesPerPixel = 0.15f;

        [Tooltip("A press that moves less than this (reference pixels) is a click or tap, not a pan.")]
        public float DragThreshold = 8f;

        [Tooltip("Delay before a held on-screen button starts repeating (s).")]
        public float ButtonRepeatDelay = 0.3f;

        [Tooltip("One tap on rotate left / right (°).")]
        public float ButtonRotateStep = 15f;

        [Tooltip("One tap on tilt up / down (°).")]
        public float ButtonTiltStep = 5f;

        [Tooltip("The view a new game opens at. Paste a line copied from the camera read-out with the button below.")]
        public CameraView StartView = DefaultStartView;

        [Tooltip("How far the camera's focus point stays inside the edge of the map (m). The land and ridges around the map fill the view beyond it.")]
        [Min(0f)] public float MapEdgeMargin = DefaultMapEdgeMargin;

        /// <summary>The default map-edge margin (m).</summary>
        public const float DefaultMapEdgeMargin = 100f;

        /// <summary>The start view: the top of the foot area, looking north up the lower slopes.</summary>
        public static CameraView DefaultStartView => new CameraView(new float2(1980f, 1000f), 0f, 25f, 450f);
    }
}
