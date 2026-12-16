using System;
using Mogul.Simulation.Viewing;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>
    /// The on-screen camera controls (navigation design §10, game-ui-hud-updates design §6; spec camera-navigation
    /// "On-screen camera controls", "Compass button toggles the camera controls"): a round compass toggle at the right
    /// edge, always shown, whose needle points to map north at the current heading, and the panel it shows and hides —
    /// Turn to north, zoom in / out, rotate left / right, tilt up / down. The panel starts hidden every time a game is
    /// entered (its state is not saved). Every button is 48 × 48 reference px and works with a click or a tap; a tap
    /// is one step, and holding zoom, rotate or tilt repeats after 0.3 s. The elements come from
    /// <c>CameraControls.uxml</c> in the HUD; this class wires them.
    /// </summary>
    public sealed class CameraControlsPanel
    {
        public const string RootName = "camera-controls";
        public const string StripName = "camera-controls-strip";
        public const string BodyName = "camera-controls-body";
        public const string ToggleName = "camera-toggle";
        public const string NorthName = "camera-north";
        public const string ZoomInName = "camera-zoom-in";
        public const string ZoomOutName = "camera-zoom-out";
        public const string RotateLeftName = "camera-rotate-left";
        public const string RotateRightName = "camera-rotate-right";
        public const string TiltUpName = "camera-tilt-up";
        public const string TiltDownName = "camera-tilt-down";
        public const string ShowTooltip = "Show camera controls";
        public const string HideTooltip = "Hide camera controls";
        public const string ToggleOpenClass = "camera-toggle--open";

        /// <summary>One tap (design §9): one zoom notch, 15° of rotation, 5° of tilt.</summary>
        public const float TapZoomNotches = 1f;
        public const float TapRotateDegrees = 15f;
        public const float TapTiltDegrees = 5f;

        /// <summary>Holding: first repeat after 0.3 s, then every 33 ms at these rates per second.</summary>
        public const long RepeatDelayMs = 300;
        public const long RepeatIntervalMs = 33;
        public const float HeldZoomNotchesPerSecond = 5f;
        public const float HeldRotateDegreesPerSecond = 90f;
        public const float HeldTiltDegreesPerSecond = 40f;

        private readonly CameraIcon _compassIcon;
        private float _shownHeading = float.NaN;

        private CameraControlsPanel(VisualElement root)
        {
            Root = root;
            Strip = root.Q(StripName);
            Body = root.Q(BodyName);
            Toggle = root.Q<Button>(ToggleName);
            North = root.Q<Button>(NorthName);
            ZoomIn = root.Q<Button>(ZoomInName);
            ZoomOut = root.Q<Button>(ZoomOutName);
            RotateLeft = root.Q<Button>(RotateLeftName);
            RotateRight = root.Q<Button>(RotateRightName);
            TiltUp = root.Q<Button>(TiltUpName);
            TiltDown = root.Q<Button>(TiltDownName);

            _compassIcon = AddIcon(Toggle, CameraIconKind.Compass);
            AddIcon(North, CameraIconKind.North);
            AddIcon(ZoomIn, CameraIconKind.ZoomIn);
            AddIcon(ZoomOut, CameraIconKind.ZoomOut);
            AddIcon(RotateLeft, CameraIconKind.RotateLeft);
            AddIcon(RotateRight, CameraIconKind.RotateRight);
            AddIcon(TiltUp, CameraIconKind.TiltUp);
            AddIcon(TiltDown, CameraIconKind.TiltDown);

            Toggle.clicked += () => IsCollapsed = !IsCollapsed;
            North.clicked += () => Current?.ResetHeading();
            Repeat(ZoomIn, TapZoomNotches, HeldZoomNotchesPerSecond, (c, v) => c.Zoom(v));
            Repeat(ZoomOut, TapZoomNotches, HeldZoomNotchesPerSecond, (c, v) => c.Zoom(-v));
            Repeat(RotateLeft, TapRotateDegrees, HeldRotateDegreesPerSecond, (c, v) => c.Rotate(-v));
            Repeat(RotateRight, TapRotateDegrees, HeldRotateDegreesPerSecond, (c, v) => c.Rotate(v));
            // Tilt up looks more towards the horizon (flatter); tilt down looks more down (steeper).
            Repeat(TiltUp, TapTiltDegrees, HeldTiltDegreesPerSecond, (c, v) => c.Tilt(-v));
            Repeat(TiltDown, TapTiltDegrees, HeldTiltDegreesPerSecond, (c, v) => c.Tilt(v));

            IsCollapsed = true; // hidden on every game entry (design §6)
            Refresh();
            Root.schedule.Execute(Refresh).Every(16);
        }

        public VisualElement Root { get; }

        /// <summary>The row at the right edge: the panel (when shown) and the compass toggle.</summary>
        public VisualElement Strip { get; }

        /// <summary>The panel the toggle shows and hides.</summary>
        public VisualElement Body { get; }

        /// <summary>The round compass button: always shown, points to map north, shows and hides <see cref="Body"/>.</summary>
        public Button Toggle { get; }

        /// <summary>Turn to north, inside the panel: turns the view back to a heading of 0°.</summary>
        public Button North { get; }
        public Button ZoomIn { get; }
        public Button ZoomOut { get; }
        public Button RotateLeft { get; }
        public Button RotateRight { get; }
        public Button TiltUp { get; }
        public Button TiltDown { get; }

        /// <summary>The camera to drive; the game camera by default (tests may set another).</summary>
        public ICameraControls Controls { get; set; }

        /// <summary>True while the panel is hidden and only the compass toggle shows.</summary>
        public bool IsCollapsed
        {
            get => Body.style.display == DisplayStyle.None;
            set
            {
                Body.style.display = value ? DisplayStyle.None : DisplayStyle.Flex;
                Toggle.tooltip = value ? ShowTooltip : HideTooltip;
                Toggle.EnableInClassList(ToggleOpenClass, !value);
            }
        }

        /// <summary>The rotation the compass icon shows now (°).</summary>
        public float CompassRotation => _compassIcon.style.rotate.value.angle.ToDegrees();

        /// <summary>Wires the camera controls in a HUD that contains <c>CameraControls.uxml</c>.</summary>
        public static CameraControlsPanel Attach(VisualElement hud)
        {
            var root = hud.Q(RootName);
            if (root == null)
            {
                throw new InvalidOperationException("The HUD has no camera controls (" + RootName + ").");
            }

            // The template's container fills the safe area; only the toggle and the open panel take pointers.
            if (root.parent is TemplateContainer container)
            {
                container.pickingMode = PickingMode.Ignore;
            }

            return new CameraControlsPanel(root);
        }

        private ICameraControls Current => Controls ?? CameraControls.Current;

        private static CameraIcon AddIcon(Button button, CameraIconKind kind)
        {
            var icon = new CameraIcon(kind);
            button.Add(icon);
            return icon;
        }

        /// <summary>One step on press, then the held rate after the repeat delay (Clickable's repeat mode).</summary>
        private void Repeat(Button button, float tap, float perSecond, Action<ICameraControls, float> apply)
        {
            var started = 0f;
            var repeats = 0;
            button.clickable = new Clickable(() =>
            {
                var controls = Current;
                if (controls == null)
                {
                    return;
                }

                var now = Time.realtimeSinceStartup;
                if (repeats == 0 || now - started > RepeatDelayMs / 1000f + 0.5f)
                {
                    // A new press (Clickable gives no separate press event in repeat mode).
                    started = now;
                    repeats = 0;
                }

                apply(controls, repeats == 0 ? tap : perSecond * RepeatIntervalMs / 1000f);
                repeats++;
            }, RepeatDelayMs, RepeatIntervalMs);
            button.RegisterCallback<PointerUpEvent>(_ => repeats = 0, TrickleDown.TrickleDown);
            button.RegisterCallback<PointerCancelEvent>(_ => repeats = 0, TrickleDown.TrickleDown);
            button.RegisterCallback<PointerCaptureOutEvent>(_ => repeats = 0);
        }

        private void Refresh()
        {
            var controls = Current;
            var heading = controls != null ? controls.View.Heading : 0f;
            if (float.IsNaN(_shownHeading) || Mathf.Abs(Mathf.DeltaAngle(_shownHeading, heading)) > 0.5f)
            {
                _shownHeading = heading;
                _compassIcon.style.rotate = new Rotate(new Angle(-heading, AngleUnit.Degree));
            }
        }
    }
}
