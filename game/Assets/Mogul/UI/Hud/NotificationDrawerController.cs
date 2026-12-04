using Mogul.Simulation.Views;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// Renders the <see cref="NotificationQueue"/> (design §5, spec player-notifications): the collapsed ember line
    /// with severity icon, ellipsised title, "+N" chip and Dismiss (Info and Warning only), and the open drawer with
    /// severity icon and label, title, scrolling message (at most half the screen high), game time and Close.
    /// Clicks go to the queue; the queue's <see cref="NotificationQueue.Changed"/> redraws.
    /// </summary>
    public sealed class NotificationDrawerController
    {
        /// <summary>The message scrolls beyond this share of the screen height.</summary>
        public const float MaxMessageScreenShare = 0.5f;

        private static readonly NotificationSeverity[] Severities =
        {
            NotificationSeverity.Info, NotificationSeverity.Warning, NotificationSeverity.Urgent,
        };

        private readonly VisualElement _screen;
        private Notification _rendered;

        public NotificationDrawerController(VisualElement root, NotificationQueue queue)
        {
            Queue = queue;
            _screen = root;
            Line = root.Q("notification");
            LineButton = root.Q<Button>("notification-line");
            LineIcon = root.Q("notification-icon");
            LineTitle = root.Q<Label>("notification-title");
            More = root.Q<Label>("notification-more");
            DismissButton = root.Q<Button>("notification-dismiss");
            Drawer = root.Q("notification-drawer");
            DrawerIcon = root.Q("notification-drawer-icon");
            DrawerSeverity = root.Q<Label>("notification-drawer-severity");
            DrawerTitle = root.Q<Label>("notification-drawer-title");
            Message = root.Q<Label>("notification-drawer-message");
            Scroll = root.Q<ScrollView>("notification-drawer-scroll");
            Time = root.Q<Label>("notification-drawer-time");
            CloseButton = root.Q<Button>("notification-drawer-close");

            LineButton.clicked += Open;
            DismissButton.clicked += () => Queue.Dismiss();
            CloseButton.clicked += Close;
            _screen.RegisterCallback<GeometryChangedEvent>(_ => FitMessage());
            Message.RegisterCallback<GeometryChangedEvent>(_ => KeepMessageHeight());

            HudFade.HideNow(Line);
            HudFade.HideNow(Drawer);
            Queue.Changed += Render;
            Render();
        }

        public NotificationQueue Queue { get; }

        /// <summary>The collapsed line (ember capsule holding the line button and Dismiss).</summary>
        public VisualElement Line { get; }

        public Button LineButton { get; }

        public VisualElement LineIcon { get; }

        public Label LineTitle { get; }

        public Label More { get; }

        public Button DismissButton { get; }

        public VisualElement Drawer { get; }

        public VisualElement DrawerIcon { get; }

        public Label DrawerSeverity { get; }

        public Label DrawerTitle { get; }

        public Label Message { get; }

        public ScrollView Scroll { get; }

        public Label Time { get; }

        public Button CloseButton { get; }

        public bool LineVisible => HudFade.IsVisible(Line);

        public bool DrawerVisible => HudFade.IsVisible(Drawer);

        public static string SeverityLabel(NotificationSeverity severity) => severity switch
        {
            NotificationSeverity.Urgent => "Urgent",
            NotificationSeverity.Warning => "Warning",
            _ => "Info",
        };

        public static string IconClass(NotificationSeverity severity) => severity switch
        {
            NotificationSeverity.Urgent => "hud-icon--urgent",
            NotificationSeverity.Warning => "hud-icon--warning",
            _ => "hud-icon--info",
        };

        /// <summary>The top popups this drawer takes part in (game-hud-resort-menu design §8); null outside the HUD.</summary>
        public HudPopups Popups
        {
            get => _popups;
            set
            {
                _popups = value;
                _popups?.Register(HudPopup.NotificationDrawer, Collapse);
            }
        }

        private HudPopups _popups;

        private void Open()
        {
            if (Queue.Open())
            {
                _popups?.Opened(HudPopup.NotificationDrawer);
                CloseButton.Focus();
            }
        }

        /// <summary>Collapses the drawer back to the line (another popup opened).</summary>
        public void Collapse()
        {
            if (Queue.IsOpen)
            {
                Queue.Close();
            }

            _popups?.Closed(HudPopup.NotificationDrawer);
        }

        private void Close()
        {
            _popups?.Closed(HudPopup.NotificationDrawer);
            Queue.Close();
            if (Queue.Shown != null)
            {
                LineButton.Focus();
            }
        }

        private void Render()
        {
            var shown = Queue.Shown;
            if (shown == null)
            {
                HudFade.Hide(Line);
                HudFade.Hide(Drawer);
                return;
            }

            if (shown != _rendered)
            {
                _rendered = shown;
                SetIcon(LineIcon, shown.Severity);
                SetIcon(DrawerIcon, shown.Severity);
                LineTitle.text = shown.Title;
                DrawerSeverity.text = SeverityLabel(shown.Severity);
                DrawerTitle.text = shown.Title;
                Message.text = shown.Message;
                KeepMessageHeight();
                Time.text = HudFormat.GameTime(shown.RaisedAtGameTime);
                Scroll.scrollOffset = UnityEngine.Vector2.zero;
            }

            var more = Queue.MoreCount;
            More.text = more > 0 ? "+" + more : string.Empty;
            More.style.display = more > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            DismissButton.style.display = Queue.CanDismiss ? DisplayStyle.Flex : DisplayStyle.None;

            if (Queue.IsOpen)
            {
                HudFade.Hide(Line);
                HudFade.Show(Drawer);
            }
            else
            {
                HudFade.Hide(Drawer);
                HudFade.Show(Line);
            }
        }

        private static void SetIcon(VisualElement icon, NotificationSeverity severity)
        {
            foreach (var s in Severities)
            {
                icon.EnableInClassList(IconClass(s), s == severity);
            }
        }

        /// <summary>
        /// Holds the message at its full text height. Yoga measures a text leaf under a capped ancestor with an "at most"
        /// bound, which would squeeze a long message to the scroll view's height instead of letting it scroll.
        /// </summary>
        private void KeepMessageHeight()
        {
            var width = Message.layout.width;
            if (float.IsNaN(width) || width <= 0)
            {
                return;
            }

            var height = Message.MeasureTextSize(Message.text, width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined).y;
            var current = Message.style.minHeight;
            if (current.keyword != StyleKeyword.Undefined || UnityEngine.Mathf.Abs(current.value.value - height) > 0.5f)
            {
                Message.style.minHeight = height;
            }
        }

        private void FitMessage()
        {
            var height = _screen.layout.height;
            if (!float.IsNaN(height) && height > 0)
            {
                Scroll.style.maxHeight = height * MaxMessageScreenShare;
            }
        }
    }
}
