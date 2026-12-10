using System;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// Following a visitor with the camera and the chip that shows it (visitor-inspection "Follow a visitor"): a chip
    /// at the top centre below the HUD row, inside the safe area, reading "Following Lena K." (or "Lena K. is in Hotel
    /// Alpenrose" while she is indoors, when the camera holds at the building) with a 44 px Stop button. Following ends
    /// on Stop, a pan, Escape with no panel open, a build tool opening, another selection, the visitor leaving the resort
    /// or a new game. Closing the details panel does not end it.
    /// </summary>
    public sealed class VisitorFollow : IDisposable
    {
        public const string ChipName = "follow-chip";
        public const string StopName = "follow-chip-stop";
        public const string LabelName = "follow-chip-label";

        /// <summary>The Follow button's texts in the visitor panel.</summary>
        public const string FollowText = "Follow";

        public const string StopFollowingText = "Stop following";

        /// <summary>Gap below the top HUD row (px).</summary>
        public const float Gap = 8f;

        private readonly Func<GameSession> _session;
        private readonly VisualElement _hud;
        private readonly Func<bool> _anyPanelOpen;
        private GameSession _following;
        private ICameraFollow _camera;
        private bool _panelWasOpen;
        private ulong _seed;

        /// <param name="hud">The HUD root (the chip goes in its safe area).</param>
        /// <param name="session">The running game.</param>
        /// <param name="anyPanelOpen">Whether a panel or popup is open that Escape would close first.</param>
        public VisitorFollow(VisualElement hud, Func<GameSession> session, Func<bool> anyPanelOpen = null)
        {
            _hud = hud;
            _session = session;
            _anyPanelOpen = anyPanelOpen ?? (() => false);
            Chip = new VisualElement { name = ChipName };
            Chip.AddToClassList("panel");
            Chip.style.position = Position.Absolute;
            Chip.style.left = new Length(50f, LengthUnit.Percent);
            Chip.style.translate = new Translate(new Length(-50f, LengthUnit.Percent), 0f);
            Chip.style.flexDirection = FlexDirection.Row;
            Chip.style.alignItems = Align.Center;
            Chip.style.paddingLeft = 12;
            Chip.style.paddingRight = 4;
            Chip.style.top = 96;
            Label = new Label { name = LabelName, pickingMode = PickingMode.Ignore };
            Label.AddToClassList("body");
            Label.style.marginRight = 8;
            StopButton = new Button(Stop) { name = StopName, text = "Stop" };
            StopButton.AddToClassList("mogul-button");
            StopButton.style.minWidth = 48;
            StopButton.style.minHeight = 48;
            StopButton.style.marginTop = 0;
            StopButton.style.marginBottom = 0;
            Chip.Add(Label);
            Chip.Add(StopButton);
            Chip.style.display = DisplayStyle.None;
            (_hud.Q("safe-area") ?? _hud).Add(Chip);
            Chip.RegisterCallback<GeometryChangedEvent>(_ => Layout());
            WorldSelectionHub.Selected += OnSelected;
        }

        public VisualElement Chip { get; }

        public Label Label { get; }

        public Button StopButton { get; }

        /// <summary>The camera to drive; null: <see cref="CameraFollow.Current"/> (tests set their own).</summary>
        public ICameraFollow Camera { get; set; }

        /// <summary>The visitor followed; 0 when none.</summary>
        public int VisitorId { get; private set; }

        public bool IsFollowing => VisitorId != 0;

        public bool IsShown => Chip.resolvedStyle.display != DisplayStyle.None && Chip.style.display != DisplayStyle.None;

        /// <summary>The chip's text: "Following Lena K." or "Lena K. is in Hotel Alpenrose".</summary>
        public string ChipText => Label.text;

        /// <summary>Raised when following starts or ends.</summary>
        public event Action Changed;

        /// <summary>Whether visitor <paramref name="id"/> is the one followed.</summary>
        public bool Follows(int id) => VisitorId == id && id != 0;

        /// <summary>Follows visitor <paramref name="id"/>; false when they are not in the resort or there is no camera.</summary>
        public bool Start(int id)
        {
            var game = _session();
            var visitor = game?.Visitors.Registry.Find(id);
            var camera = Camera ?? CameraFollow.Current;
            if (visitor == null || camera == null)
            {
                return false;
            }

            Release();
            _following = game;
            _camera = camera;
            VisitorId = id;
            _seed = visitor.AppearanceSeed;
            _camera.FollowEnded += OnCameraEnded;
            _camera.Follow(() =>
            {
                var v = Current();
                return v == null ? (Unity.Mathematics.float2?)null : VisitorSystem.FollowPoint(v);
            });
            Refresh();
            Chip.style.display = DisplayStyle.Flex;
            Layout();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Ends following (the Stop buttons): the camera stays where it is.</summary>
        public void Stop()
        {
            if (VisitorId == 0)
            {
                return;
            }

            var camera = _camera;
            Release();
            camera?.StopFollowing();
            Changed?.Invoke();
        }

        /// <summary>Starts following visitor <paramref name="id"/>, or stops when they are already followed (the panel's button).</summary>
        public void Toggle(int id)
        {
            if (Follows(id))
            {
                Stop();
            }
            else
            {
                Start(id);
            }
        }

        /// <summary>Every frame: keeps the chip current, ends following when the visitor left or a build tool opened, and handles Escape.</summary>
        public void Tick()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            Tick(keyboard != null && keyboard.escapeKey.wasPressedThisFrame);
        }

        /// <summary>One frame; <paramref name="escape"/> says Escape went down in it.</summary>
        public void Tick(bool escape)
        {
            var open = _anyPanelOpen();
            if (VisitorId == 0)
            {
                _panelWasOpen = open;
                return;
            }

            if (_following != _session() || Current() == null || WorldSelectionHub.IsBlocked || (escape && !_panelWasOpen && !open))
            {
                Stop();
                _panelWasOpen = open;
                return;
            }

            _panelWasOpen = open;
            Refresh();
        }

        /// <summary>Stops following without touching the camera's follow (the camera ended it itself).</summary>
        private void OnCameraEnded()
        {
            if (VisitorId == 0)
            {
                return;
            }

            Release();
            Changed?.Invoke();
        }

        private void OnSelected(SelectionTarget target)
        {
            if (VisitorId != 0 && !(target.Kind == SelectionKind.Visitor && target.Id == VisitorId))
            {
                Stop();
            }
        }

        private Visitor Current()
        {
            var visitor = _following?.Visitors.Registry.Find(VisitorId);
            return visitor != null && visitor.AppearanceSeed == _seed ? visitor : null; // an id may be given to a new visitor
        }

        private void Refresh()
        {
            var visitor = Current();
            if (visitor == null)
            {
                return;
            }

            var place = _following.Visitors.IndoorPlace(visitor);
            Label.text = place == null ? "Following " + visitor.Name : visitor.Name + " is in " + place;
        }

        private void Release()
        {
            if (_camera != null)
            {
                _camera.FollowEnded -= OnCameraEnded;
            }

            _camera = null;
            _following = null;
            VisitorId = 0;
            Chip.style.display = DisplayStyle.None;
        }

        /// <summary>Keeps the chip below the top HUD row and the notification line.</summary>
        public void Layout()
        {
            var area = (_hud.Q("safe-area") ?? _hud).worldBound;
            if (float.IsNaN(area.height) || area.height <= 0f)
            {
                return;
            }

            var top = Mathf.Max(area.yMin + 24f, Bottom("hud-top-area"), Bottom("notification-line"));
            Chip.style.top = top - area.yMin;
        }

        private float Bottom(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.worldBound.height > 0f && !float.IsNaN(e.worldBound.yMax) ? e.worldBound.yMax + Gap : float.MinValue;
        }

        public void Dispose()
        {
            WorldSelectionHub.Selected -= OnSelected;
            Release();
        }
    }
}
