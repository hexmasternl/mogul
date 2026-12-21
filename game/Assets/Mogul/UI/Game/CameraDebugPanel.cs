#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Globalization;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>
    /// Development-only camera read-out (navigation design §12): a "Camera (debug)" toggle in the bottom-right debug
    /// stack that opens the live focus, camera position, heading, pitch, distance, zoom and revealed areas, with
    /// <b>Copy view</b> (a <see cref="CameraViewText"/> line for the camera settings' start view), <b>Ignore limits</b>,
    /// <b>Reveal next area</b> and <b>Reset areas</b>. The read-out refreshes every 0.2 s and writes a label only when
    /// its text changes. Compiled only into the editor and development builds.
    /// </summary>
    public sealed class CameraDebugPanel
    {
        public const string ToggleName = "camera-debug-toggle";
        public const string PanelName = "camera-debug-panel";
        public const string FocusName = "camera-debug-focus";
        public const string CameraName = "camera-debug-camera";
        public const string HeadingName = "camera-debug-heading";
        public const string PitchName = "camera-debug-pitch";
        public const string DistanceName = "camera-debug-distance";
        public const string ZoomName = "camera-debug-zoom";
        public const string AreasName = "camera-debug-areas";
        public const string CopyViewName = "camera-debug-copy-view";
        public const string IgnoreLimitsName = "camera-debug-ignore-limits";
        public const string RevealNextName = "camera-debug-reveal-next";
        public const string ResetAreasName = "camera-debug-reset-areas";

        /// <summary>How often the read-out refreshes (ms).</summary>
        public const long RefreshMs = 200;

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private readonly VisualElement _panel;
        private readonly Label _focus;
        private readonly Label _camera;
        private readonly Label _heading;
        private readonly Label _pitch;
        private readonly Label _distance;
        private readonly Label _zoom;
        private readonly Label _areas;

        private CameraDebugPanel(VisualElement host)
        {
            Root = new VisualElement { name = "camera-debug", pickingMode = PickingMode.Ignore };
            Root.style.alignItems = Align.FlexEnd;

            _panel = new VisualElement { name = PanelName };
            _panel.AddToClassList("panel");
            _panel.style.marginBottom = 8;
            _panel.style.display = DisplayStyle.None;

            var title = new VisualElement();
            title.AddToClassList("panel__title-bar");
            var titleLabel = new Label("Camera (debug)");
            titleLabel.AddToClassList("label");
            titleLabel.AddToClassList("panel__title");
            title.Add(titleLabel);
            _panel.Add(title);

            var body = new VisualElement();
            body.AddToClassList("panel__body");
            _focus = Line(body, FocusName);
            _camera = Line(body, CameraName);
            _heading = Line(body, HeadingName);
            _pitch = Line(body, PitchName);
            _distance = Line(body, DistanceName);
            _zoom = Line(body, ZoomName);
            _areas = Line(body, AreasName);
            _areas.style.marginBottom = 8;

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            row.Add(Action(CopyViewName, "Copy view", CopyView));
            IgnoreLimits = Action(IgnoreLimitsName, "Ignore limits: off", ToggleIgnoreLimits);
            row.Add(IgnoreLimits);
            row.Add(Action(RevealNextName, "Reveal next area", () =>
            {
                PlayArea.Current?.RevealNext();
                Refresh();
            }));
            row.Add(Action(ResetAreasName, "Reset areas", () =>
            {
                // The camera is not confined to the play area, so the view stays where it is (game-camera-free-movement).
                PlayArea.Current?.ResetToStart();
                Refresh();
            }));
            body.Add(row);
            _panel.Add(body);

            Toggle = Action(ToggleName, "Camera (debug)", () => IsOpen = !IsOpen);

            Root.Add(_panel);
            Root.Add(Toggle);
            host.Add(Root);

            Refresh();
            Root.schedule.Execute(Refresh).Every(RefreshMs);
        }

        public VisualElement Root { get; }

        public Button Toggle { get; }

        public Button IgnoreLimits { get; }

        /// <summary>The last line Copy view put on the clipboard.</summary>
        public string CopiedView { get; private set; }

        /// <summary>How many times a label's text was written (a refresh writes only what changed).</summary>
        public int LabelWrites { get; private set; }

        public bool IsOpen
        {
            get => _panel.style.display == DisplayStyle.Flex;
            set
            {
                var changed = value != IsOpen;
                _panel.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                Refresh();
                if (changed)
                {
                    OpenChanged?.Invoke(value);
                }
            }
        }

        /// <summary>Raised when the read-out opens (true) or closes (false); the performance overlay follows it.</summary>
        public event System.Action<bool> OpenChanged;

        /// <summary>Adds the read-out to the HUD's debug stack.</summary>
        public static CameraDebugPanel Attach(VisualElement host) => new CameraDebugPanel(host);

        /// <summary>Refreshes the read-out now (it also refreshes every <see cref="RefreshMs"/>).</summary>
        public void Refresh()
        {
            var controls = CameraControls.Current;
            if (controls == null)
            {
                Set(_focus, "No camera in this scene");
                Set(_camera, string.Empty);
                Set(_heading, string.Empty);
                Set(_pitch, string.Empty);
                Set(_distance, string.Empty);
                Set(_zoom, string.Empty);
            }
            else
            {
                var view = controls.View;
                var focus = controls.FocusPosition;
                var camera = controls.CameraPosition;
                var profile = Mogul.Simulation.Session.CurrentGame.Session?.Profile ?? MapProfile.Base; // a camera without a game (galleries): base-map altitudes
                Set(_focus, string.Format(Invariant, "Focus {0:F0}, {1:F0} · {2:F0} m", focus.x, focus.z, profile.FromWorldY(focus.y)));
                Set(_camera, string.Format(Invariant, "Camera {0:F0}, {1:F0} · {2:F0} m", camera.x, camera.z, profile.FromWorldY(camera.y)));
                Set(_heading, string.Format(Invariant, "Heading {0:F1}°", view.Heading));
                Set(_pitch, string.Format(Invariant, "Pitch {0:F1}°", view.Pitch));
                Set(_distance, string.Format(Invariant, "Distance {0:F0} m", view.Distance));
                Set(_zoom, string.Format(Invariant, "Zoom {0:F0} %", controls.ZoomLevel * 100f));
                SetText(IgnoreLimits, controls.IgnoreLimits ? "Ignore limits: on" : "Ignore limits: off");
            }

            var area = PlayArea.Current;
            Set(_areas, area == null ? "No play area" : "Areas " + string.Join(", ", area.Revealed));
        }

        private void CopyView()
        {
            var controls = CameraControls.Current;
            if (controls == null)
            {
                return;
            }

            CopiedView = CameraViewText.Format(controls.View);
            GUIUtility.systemCopyBuffer = CopiedView;
        }

        private void ToggleIgnoreLimits()
        {
            var controls = CameraControls.Current;
            if (controls != null)
            {
                controls.IgnoreLimits = !controls.IgnoreLimits;
            }

            Refresh();
        }

        private void Set(Label label, string text) => SetText(label, text);

        private void SetText(TextElement element, string text)
        {
            if (element.text != text)
            {
                element.text = text;
                LabelWrites++;
            }
        }

        private static Label Line(VisualElement body, string name)
        {
            var label = new Label { name = name };
            label.AddToClassList("caption");
            body.Add(label);
            return label;
        }

        private static Button Action(string name, string text, System.Action clicked)
        {
            var button = new Button(clicked) { name = name, text = text };
            button.AddToClassList("mogul-button");
            // 48, not 44: layout snaps to physical pixels at the panel scale, which can shave a fraction off.
            button.style.minWidth = 48;
            button.style.minHeight = 48;
            button.style.flexShrink = 0;
            button.style.marginRight = 8;
            button.style.marginTop = 4;
            return button;
        }
    }
}
#endif
