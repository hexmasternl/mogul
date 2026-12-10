using System;
using Mogul.Simulation.Views;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// Renders the <see cref="NotificationHistory"/> (design §5, spec player-notifications): the collapsed ember line
    /// with severity icon, ellipsised title, "+N" chip and Dismiss (Info and Warning only), and the open drawer with
    /// severity icon and label, title, scrolling message (at most half the screen high), game time and Close.
    /// Clicks go to the queue; the queue's <see cref="NotificationHistory.Changed"/> redraws.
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

        public NotificationDrawerController(VisualElement root, NotificationHistory queue)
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
            DismissButton.clicked += () => Queue.Acknowledge();
            CloseButton.clicked += Close;
            ShowMeButton = new Button(ShowMe) { name = "notification-drawer-show-me", text = ShowMeText };
            ShowMeButton.AddToClassList("mogul-button");
            // 48, not 44: layout snaps to physical pixels at the panel scale, which can shave a fraction off.
            ShowMeButton.style.minWidth = 48;
            ShowMeButton.style.minHeight = 48;
            ShowMeButton.style.marginRight = 8;
            ShowMeButton.style.display = DisplayStyle.None;
            CloseButton.parent.Insert(CloseButton.parent.IndexOf(CloseButton), ShowMeButton);
            ActionButton = new Button(RunAction) { name = "notification-drawer-action" };
            ActionButton.AddToClassList("mogul-button");
            ActionButton.style.minWidth = 48;
            ActionButton.style.minHeight = 48;
            ActionButton.style.marginRight = 8;
            ActionButton.style.display = DisplayStyle.None;
            CloseButton.parent.Insert(CloseButton.parent.IndexOf(ShowMeButton), ActionButton);
            _screen.RegisterCallback<GeometryChangedEvent>(_ => FitMessage());
            Message.RegisterCallback<GeometryChangedEvent>(_ => KeepMessageHeight());

            HudFade.HideNow(Line);
            HudFade.HideNow(Drawer);
            Queue.Changed += Render;
            Render();
        }

        public NotificationHistory Queue { get; }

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

        public const string ShowMeText = "Show me";

        /// <summary>Moves the camera to the notification's place and marks it read (only for notifications with a place).</summary>
        public Button ShowMeButton { get; }

        /// <summary>The shown notification's action (Show in build menu, Open Research), when it has one (player-notifications "Notification action button").</summary>
        public Button ActionButton { get; }

        /// <summary>
        /// Runs a notification action by id; by default <see cref="ResearchLinks"/> (build row, Research panel). Tests
        /// may replace it.
        /// </summary>
        public System.Func<string, System.Action> ActionFor { get; set; } = DefaultAction;

        public static System.Action DefaultAction(string actionId)
        {
            var milestone = NotificationActions.ClaimedMilestoneOf(actionId);
            if (milestone != null)
            {
                return () => Mogul.Simulation.Session.CurrentGame.Session?.Milestones.Claim(milestone);
            }

            return actionId switch
            {
                NotificationActions.ShowInBuildMenu => ResearchLinks.OpenBuildMenu,
                NotificationActions.OpenResearch => ResearchLinks.OpenResearch,
                _ => null,
            };
        }

        /// <summary>
        /// Whether a notification action can still run (player-notifications "Unavailable action is hidden"); by default
        /// a milestone claim only while the reward waits, every other action always. Tests may replace it.
        /// </summary>
        public System.Func<string, bool> ActionAvailable { get; set; } = DefaultAvailable;

        public static bool DefaultAvailable(string actionId)
        {
            var milestone = NotificationActions.ClaimedMilestoneOf(actionId);
            return milestone == null || (Mogul.Simulation.Session.CurrentGame.Session?.Milestones.CanClaim(milestone) ?? false);
        }

        /// <summary>Shows the action button only while the shown notification's action is available.</summary>
        public void RefreshAction()
        {
            var shown = Shown;
            var available = shown != null && shown.HasAction && (ActionAvailable?.Invoke(shown.ActionId) ?? true);
            ActionButton.text = shown?.ActionLabel ?? string.Empty;
            ActionButton.style.display = available ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Runs the shown notification's action: the drawer closes (the notification is read), then the action runs.</summary>
        public void RunAction()
        {
            var shown = Shown;
            if (shown == null || !shown.HasAction || !Queue.IsOpen || !(ActionAvailable?.Invoke(shown.ActionId) ?? true))
            {
                return;
            }

            var action = ActionFor?.Invoke(shown.ActionId);
            Close();
            action?.Invoke();
        }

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

        private Notification _opened;

        /// <summary>The notification the line or the open drawer shows: the opened one, else the takeover (interim view until the pill, task 2.1).</summary>
        public Notification Shown => Queue.IsOpen ? _opened : Queue.Takeover;

        private void Open()
        {
            var opening = Queue.Takeover ?? Queue.Latest;
            if (opening != null && Queue.Open())
            {
                _opened = opening;
                Queue.MarkRead(opening.Id);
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
            if (Shown != null)
            {
                LineButton.Focus();
            }
        }

        private void Render()
        {
            var shown = Shown;
            if (shown == null)
            {
                HudFade.Hide(Line);
                HudFade.Hide(Drawer);
                return;
            }

            if (shown != _rendered)
            {
                if (_rendered != null)
                {
                    _rendered.Changed -= OnRetext;
                }

                _rendered = shown;
                shown.Changed += OnRetext;
                ShowMeButton.style.display = shown.WorldFocus.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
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

            RefreshAction(); // re-checked on every redraw, so a reward claimed elsewhere hides Claim
            var more = Math.Max(0, Queue.UnreadCount - 1);
            More.text = more > 0 ? "+" + more : string.Empty;
            More.style.display = more > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            DismissButton.style.display = Queue.Takeover != null && !Queue.IsOpen ? DisplayStyle.Flex : DisplayStyle.None;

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

        /// <summary>A count in the shown message changed (e.g. visitors stuck at a place).</summary>
        private void OnRetext(Notification notification)
        {
            if (notification == _rendered)
            {
                Message.text = notification.Message;
                KeepMessageHeight();
            }
        }

        /// <summary>Centres the camera on the shown notification's place, then closes the drawer (the notification is read).</summary>
        public void ShowMe()
        {
            var shown = Shown;
            if (shown?.WorldFocus == null || !Queue.IsOpen)
            {
                return;
            }

            Mogul.Simulation.Viewing.CameraControls.Current?.FocusOn(shown.WorldFocus.Value);
            Close();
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
