using System;
using System.Collections.Generic;
using Mogul.Simulation.Views;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The notification drawer under the pill (game-ui-notification-pill design §3, spec player-notifications). The list
    /// view shows the <see cref="NotificationHistory"/> newest first in a virtualised list of 56 px rows (severity icon,
    /// ellipsised title, game time, unread dot and bold title) with Mark all read and Close; a row opens the details view
    /// (severity icon and label, title, scrolling message, game time, Show me, the action and Close). The drawer is the
    /// pill's width (360 to 640 reference px), at most half the screen high. The handle opens and closes it; Close, a tap
    /// outside (swallowed by the shared dismiss layer) and Escape close it. The history's
    /// <see cref="NotificationHistory.Changed"/> redraws.
    /// </summary>
    public sealed class NotificationDrawerController
    {
        /// <summary>The drawer (and the message inside it) stays within this share of the screen height.</summary>
        public const float MaxMessageScreenShare = 0.5f;

        /// <summary>The fixed height of a list row (reference px).</summary>
        public const float RowHeight = 56f;

        public const float MinWidth = 360f;
        public const float MaxWidth = 640f;

        public const string RowClass = "notification-row";
        public const string UnreadRowClass = "notification-row--unread";

        private static readonly NotificationSeverity[] Severities =
        {
            NotificationSeverity.Info, NotificationSeverity.Warning, NotificationSeverity.Urgent,
        };

        private readonly VisualElement _screen;
        private readonly List<NotificationHistory.Entry> _rows = new();
        private Notification _rendered;
        private Notification _opened;
        private HudPopups _popups;

        public NotificationDrawerController(VisualElement root, NotificationHistory queue, NotificationPillController pill)
        {
            Queue = queue;
            Pill = pill;
            _screen = root;
            Drawer = root.Q("notification-drawer");
            Dismiss = root.Q("resort-menu-dismiss");
            ListPage = root.Q("notification-drawer-list-view");
            List = root.Q<ListView>("notification-drawer-list");
            MarkAllButton = root.Q<Button>("notification-drawer-mark-all");
            ListCloseButton = root.Q<Button>("notification-drawer-list-close");
            DetailsPage = root.Q("notification-drawer-details");
            DrawerIcon = root.Q("notification-drawer-icon");
            DrawerSeverity = root.Q<Label>("notification-drawer-severity");
            DrawerTitle = root.Q<Label>("notification-drawer-title");
            Message = root.Q<Label>("notification-drawer-message");
            Scroll = root.Q<ScrollView>("notification-drawer-scroll");
            Time = root.Q<Label>("notification-drawer-time");
            CloseButton = root.Q<Button>("notification-drawer-close");
            BackButton = root.Q<Button>("notification-drawer-back");
            BackButton.clicked += Back;

            Pill.TitleClicked += OpenTakeover;
            Pill.HandleClicked += Toggle;
            CloseButton.clicked += Close;
            ListCloseButton.clicked += Close;
            MarkAllButton.clicked += () => Queue.MarkAllRead();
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

            List.fixedItemHeight = RowHeight;
            List.virtualizationMethod = CollectionVirtualizationMethod.FixedHeight;
            List.selectionType = SelectionType.None;
            List.itemsSource = _rows;
            List.makeItem = MakeRow;
            List.bindItem = BindRow;

            _screen.RegisterCallback<GeometryChangedEvent>(_ => FitMessage());
            Message.RegisterCallback<GeometryChangedEvent>(_ => KeepMessageHeight());
            Pill.Root.RegisterCallback<GeometryChangedEvent>(_ => Place());
            root.RegisterCallback<PointerDownEvent>(OnAnyPointerDown, TrickleDown.TrickleDown);
            Drawer.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Pill.Root.RegisterCallback<NavigationCancelEvent>(OnCancel);

            HudFade.HideNow(Drawer);
            Queue.Changed += Render;
            Render();
        }

        public NotificationHistory Queue { get; }

        /// <summary>The pill whose handle and title open the drawer.</summary>
        public NotificationPillController Pill { get; }

        public VisualElement Drawer { get; }

        /// <summary>The full-screen layer under the HUD controls that swallows a tap on the world while a popup is open.</summary>
        public VisualElement Dismiss { get; }

        /// <summary>The list view: header (Mark all read, Close) and the history list.</summary>
        public VisualElement ListPage { get; }

        public ListView List { get; }

        public Button MarkAllButton { get; }

        public Button ListCloseButton { get; }

        /// <summary>The details view of one notification.</summary>
        public VisualElement DetailsPage { get; }

        public VisualElement DrawerIcon { get; }

        public Label DrawerSeverity { get; }

        public Label DrawerTitle { get; }

        public Label Message { get; }

        public ScrollView Scroll { get; }

        public Label Time { get; }

        public Button CloseButton { get; }

        /// <summary>Back from the details to the list, at the scroll position the list had.</summary>
        public Button BackButton { get; }

        public const string ShowMeText = "Show me";

        /// <summary>Moves the camera to the notification's place and closes the drawer (only for notifications with a place).</summary>
        public Button ShowMeButton { get; }

        /// <summary>The shown notification's action (Show in build menu, Open Research), when it has one (player-notifications "Notification action button").</summary>
        public Button ActionButton { get; }

        /// <summary>
        /// Runs a notification action by id; by default <see cref="ResearchLinks"/> (build row, Research panel). Tests
        /// may replace it.
        /// </summary>
        public Func<string, Action> ActionFor { get; set; } = DefaultAction;

        public static Action DefaultAction(string actionId)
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
                NotificationActions.OpenStaff => ResearchLinks.OpenStaff,
                NotificationActions.OpenBank => ResearchLinks.OpenBank,
                NotificationActions.OpenParkingFee => ResearchLinks.OpenParkingFee,
                _ => null,
            };
        }

        /// <summary>
        /// Whether a notification action can still run (player-notifications "Unavailable action is hidden"); by default
        /// a milestone claim only while the reward waits, every other action always. Tests may replace it.
        /// </summary>
        public Func<string, bool> ActionAvailable { get; set; } = DefaultAvailable;

        public static bool DefaultAvailable(string actionId)
        {
            var milestone = NotificationActions.ClaimedMilestoneOf(actionId);
            return milestone == null || (Mogul.Simulation.Session.CurrentGame.Session?.Milestones.CanClaim(milestone) ?? false);
        }

        public bool DrawerVisible => HudFade.IsVisible(Drawer);

        /// <summary>True while the open drawer shows the list (not a notification's details).</summary>
        public bool ShowingList => Queue.IsOpen && _opened == null;

        /// <summary>The notification whose details the open drawer shows, or null (closed, or on the list).</summary>
        public Notification Shown => Queue.IsOpen ? _opened : null;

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

        /// <summary>The pill's title: opens the drawer on the takeover notification's details, else on the list.</summary>
        public void OpenTakeover()
        {
            var takeover = Queue.Takeover;
            if (Queue.IsOpen)
            {
                Close();
            }
            else
            {
                Open(takeover);
            }
        }

        /// <summary>The pill's handle: opens the drawer on the list, or closes it when it is open.</summary>
        public void Toggle()
        {
            if (Queue.IsOpen)
            {
                Close();
            }
            else
            {
                Open(null);
            }
        }

        /// <summary>Shows <paramref name="notification"/>'s details in the open drawer and marks it read.</summary>
        public void OpenDetails(Notification notification)
        {
            if (notification == null || !Queue.IsOpen)
            {
                return;
            }

            if (_opened == null)
            {
                _listScroll = ListScroll.scrollOffset;
            }

            _opened = notification;
            if (!Queue.MarkRead(notification.Id))
            {
                Render();
            }

            CloseButton.Focus();
        }

        /// <summary>Back in the details: the list again, at the same scroll position.</summary>
        public void Back()
        {
            if (!Queue.IsOpen || _opened == null)
            {
                return;
            }

            var row = _opened.Id;
            _opened = null;
            Render();
            var offset = _listScroll;
            ListScroll.scrollOffset = offset;
            List.schedule.Execute(() => ListScroll.scrollOffset = offset); // again once the list is laid out
            var element = List.Q("notification-row-" + row);
            (element ?? (VisualElement)ListCloseButton).Focus();
        }

        private ScrollView ListScroll => List.Q<ScrollView>();

        private Vector2 _listScroll;

        /// <summary>Collapses the drawer (another popup opened).</summary>
        public void Collapse()
        {
            HideDismiss();
            Queue.Close();
            _popups?.Closed(HudPopup.NotificationDrawer);
        }

        /// <summary>Closes the drawer; only the pill remains.</summary>
        public void Close()
        {
            HideDismiss();
            _popups?.Closed(HudPopup.NotificationDrawer);
            if (Queue.Close())
            {
                Pill.Handle.Focus();
            }
        }

        private void Open(Notification details)
        {
            if (!Queue.HasAppeared || Queue.IsOpen)
            {
                return;
            }

            _popups?.Opened(HudPopup.NotificationDrawer); // first: it closes the Resort menu, which hides the shared dismiss layer
            Dismiss?.RemoveFromClassList("hud--hidden");
            _opened = details;
            _listScroll = Vector2.zero;
            Place();
            Queue.Open();
            if (details != null)
            {
                Queue.MarkRead(details.Id);
                CloseButton.Focus();
            }
            else
            {
                ListCloseButton.Focus();
            }
        }

        private void HideDismiss()
        {
            if (Queue.IsOpen && (_popups == null || _popups.Current == HudPopup.NotificationDrawer))
            {
                Dismiss?.AddToClassList("hud--hidden");
            }
        }

        private void Render()
        {
            Pill.SetOpen(Queue.IsOpen);
            if (!Queue.IsOpen)
            {
                _opened = null;
                HudFade.Hide(Drawer);
                return;
            }

            var shown = _opened;
            ListPage.style.display = shown == null ? DisplayStyle.Flex : DisplayStyle.None;
            DetailsPage.style.display = shown == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (shown == null)
            {
                RenderList();
            }
            else
            {
                RenderDetails(shown);
            }

            RefreshAction(); // re-checked on every redraw, so a reward claimed elsewhere hides Claim
            HudFade.Show(Drawer);
        }

        private void RenderList()
        {
            _rows.Clear();
            _rows.AddRange(Queue.Entries);
            MarkAllButton.SetEnabled(Queue.UnreadCount > 0);
            List.style.height = Mathf.Max(RowHeight, Mathf.Min(_rows.Count * RowHeight, MaxListHeight()));
            List.RefreshItems();
        }

        private void RenderDetails(Notification shown)
        {
            if (shown == _rendered)
            {
                return;
            }

            if (_rendered != null)
            {
                _rendered.Changed -= OnRetext;
            }

            _rendered = shown;
            shown.Changed += OnRetext;
            ShowMeButton.style.display = shown.WorldFocus.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            SetIcon(DrawerIcon, shown.Severity);
            DrawerSeverity.text = SeverityLabel(shown.Severity);
            DrawerTitle.text = shown.Title;
            Message.text = shown.Message;
            KeepMessageHeight();
            Time.text = HudFormat.GameTime(shown.RaisedAtGameTime);
            Scroll.scrollOffset = Vector2.zero;
        }

        /// <summary>The list's height limit: half the screen less the header.</summary>
        private float MaxListHeight()
        {
            var screen = _screen.layout.height;
            if (float.IsNaN(screen) || screen <= 0)
            {
                return RowHeight * 8;
            }

            var header = ListPage.Q(className: "notification-drawer__header")?.layout.height ?? 0f;
            if (float.IsNaN(header) || header <= 0)
            {
                header = 72f;
            }

            return Mathf.Max(RowHeight, screen * MaxMessageScreenShare - header - 32f);
        }

        private VisualElement MakeRow()
        {
            var row = new Button { focusable = true };
            row.AddToClassList(RowClass);
            var dot = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.AddToClassList("notification-row__dot");
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("hud-icon");
            icon.AddToClassList("notification-row__icon");
            var title = new Label { pickingMode = PickingMode.Ignore };
            title.AddToClassList("label");
            title.AddToClassList("notification-row__title");
            var time = new Label { pickingMode = PickingMode.Ignore };
            time.AddToClassList("caption");
            time.AddToClassList("notification-row__time");
            row.Add(dot);
            row.Add(icon);
            row.Add(title);
            row.Add(time);
            row.clicked += () =>
            {
                if (row.userData is NotificationHistory.Entry entry)
                {
                    OpenDetails(entry.Notification);
                }
            };
            return row;
        }

        private void BindRow(VisualElement element, int index)
        {
            if (index < 0 || index >= _rows.Count)
            {
                return;
            }

            var entry = _rows[index];
            var n = entry.Notification;
            element.userData = entry;
            element.name = "notification-row-" + n.Id;
            element.EnableInClassList(UnreadRowClass, !entry.IsRead);
            SetIcon(element.Q(className: "notification-row__icon"), n.Severity);
            element.Q<Label>(className: "notification-row__title").text = n.Title;
            element.Q<Label>(className: "notification-row__time").text = HudFormat.GameTime(n.RaisedAtGameTime);
        }

        /// <summary>Hangs the drawer under the pill, the pill's width (360 to 640), centred on it and inside the layer.</summary>
        private void Place()
        {
            var layer = Drawer.parent;
            var pill = Pill.Root.worldBound;
            if (layer == null || float.IsNaN(pill.width) || pill.width <= 0 || float.IsNaN(layer.layout.width))
            {
                return;
            }

            var width = Mathf.Clamp(pill.width / Mathf.Max(0.0001f, WorldScale(layer)), MinWidth, MaxWidth);
            width = Mathf.Min(width, layer.layout.width);
            var centre = layer.WorldToLocal(new Vector2(pill.center.x, pill.yMax));
            Drawer.style.width = width;
            Drawer.style.left = Mathf.Clamp(centre.x - width / 2f, 0f, Mathf.Max(0f, layer.layout.width - width));
            FitMessage();
        }

        private static float WorldScale(VisualElement element)
        {
            var w = element.layout.width;
            return w > 0 && !float.IsNaN(w) ? element.worldBound.width / w : 1f;
        }

        /// <summary>
        /// Any press outside the drawer and the pill closes the drawer. A press on the world lands on the dismiss layer
        /// (it lies under the HUD controls) and is consumed there; a press on another HUD control still works.
        /// </summary>
        private void OnAnyPointerDown(PointerDownEvent evt)
        {
            if (!Queue.IsOpen || evt.target is not VisualElement target || Within(Drawer, target) || Within(Pill.Root, target))
            {
                return;
            }

            Close();
            if (target == Dismiss)
            {
                evt.StopPropagation();
            }
        }

        private static bool Within(VisualElement element, VisualElement target) => target == element || element.Contains(target);

        private void OnCancel(NavigationCancelEvent evt)
        {
            if (!Queue.IsOpen)
            {
                return;
            }

            evt.StopPropagation();
            Close();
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

        /// <summary>Centres the camera on the shown notification's place, then closes the drawer.</summary>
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
            if (icon == null)
            {
                return;
            }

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
            if (current.keyword != StyleKeyword.Undefined || Mathf.Abs(current.value.value - height) > 0.5f)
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
