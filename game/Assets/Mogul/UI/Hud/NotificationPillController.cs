using System;
using Mogul.Simulation.Views;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// Renders the <see cref="NotificationHistory"/> on the notification pill (game-ui-notification-pill design §3, spec
    /// player-notifications): hidden until the first notification; in the normal state the unread count; in the takeover
    /// state the latest notification's severity icon and title (snow fill, brand text) and OK. The centred handle and the
    /// title raise <see cref="HandleClicked"/> and <see cref="TitleClicked"/>; the drawer acts on them.
    /// </summary>
    public sealed class NotificationPillController
    {
        public const string HiddenClass = "hud--hidden";
        public const string TakeoverClass = "notification-pill--takeover";
        public const string OpenClass = "notification-pill--open";
        public const string EnteringClass = "notification-pill--entering";

        /// <summary>How long the entry transition runs (USS), in seconds; it ends within the spec's 0.5 s.</summary>
        public const float EntrySeconds = 0.4f;

        /// <summary>The start pose is held for one layout pass before the transition starts (ms).</summary>
        private const long EntryDelayMs = 16;

        private static readonly NotificationSeverity[] Severities =
        {
            NotificationSeverity.Info, NotificationSeverity.Warning, NotificationSeverity.Urgent,
        };

        public NotificationPillController(VisualElement pill, NotificationHistory history)
        {
            Root = pill ?? throw new ArgumentNullException(nameof(pill));
            History = history ?? throw new ArgumentNullException(nameof(history));
            Body = pill.Q("notification-pill-body");
            TitleButton = pill.Q<Button>("notification-pill-title");
            Icon = pill.Q("notification-pill-icon");
            Label = pill.Q<Label>("notification-pill-label");
            OkButton = pill.Q<Button>("notification-pill-ok");
            Handle = pill.Q<Button>("notification-pill-handle");
            Reserved = new ReservedWidth(Label, CountTemplates);

            TitleButton.clicked += () => TitleClicked?.Invoke();
            Handle.clicked += () => HandleClicked?.Invoke();
            OkButton.clicked += () => History.Acknowledge();
            History.Changed += Render;
            Render();
        }

        public NotificationHistory History { get; }

        /// <summary>The whole pill (display: none until the first notification of the session).</summary>
        public VisualElement Root { get; }

        public VisualElement Body { get; }

        /// <summary>The left half: the unread count, or the takeover's icon and title. Tapping it opens the drawer.</summary>
        public Button TitleButton { get; }

        public VisualElement Icon { get; }

        public Label Label { get; }

        /// <summary>OK, shown in the takeover state only: the notification is read and the pill shows the count again.</summary>
        public Button OkButton { get; }

        /// <summary>The drawer handle at the pill's horizontal centre.</summary>
        public Button Handle { get; }

        /// <summary>The title (or count) was tapped.</summary>
        public event Action TitleClicked;

        /// <summary>The drawer handle was tapped.</summary>
        public event Action HandleClicked;

        /// <summary>True once the pill has appeared (it is laid out and takes input).</summary>
        public bool Visible => !Root.ClassListContains(HiddenClass);

        public bool IsTakeover => Root.ClassListContains(TakeoverClass);

        /// <summary>
        /// The count state's width templates (game-ui-hud-stable-widths design §6): the wider of the two is reserved, so
        /// the pill keeps its width while the unread count changes.
        /// </summary>
        public static readonly string[] CountTemplates = { CountText(0), "00 Unread notifications" };

        /// <summary>The label's width reservation; on in the count state, suspended in the takeover.</summary>
        public ReservedWidth Reserved { get; }

        /// <summary>"No new notifications", "1 Unread notification" or "N Unread notifications".</summary>
        public static string CountText(int unread) => unread switch
        {
            <= 0 => "No new notifications",
            1 => "1 Unread notification",
            _ => unread + " Unread notifications",
        };

        /// <summary>
        /// The entry animation (design §4): the pill is laid out in its start pose (narrow, above its place, transparent)
        /// and released on the next scheduler tick, so the USS transition (0.4 s, ease-out) brings it into place.
        /// </summary>
        private void Enter()
        {
            Root.AddToClassList(EnteringClass);
            Root.RemoveFromClassList(HiddenClass);
            Root.schedule.Execute(() => Root.RemoveFromClassList(EnteringClass)).StartingIn(EntryDelayMs);
        }

        /// <summary>True while the pill is in its entry start pose, before the transition runs.</summary>
        public bool Entering => Root.ClassListContains(EnteringClass);

        /// <summary>Marks the handle as pointing up while the drawer is open.</summary>
        public void SetOpen(bool open) => Root.EnableInClassList(OpenClass, open);

        public void Render()
        {
            if (!History.HasAppeared)
            {
                Root.AddToClassList(HiddenClass);
            }
            else if (Root.ClassListContains(HiddenClass))
            {
                Enter();
            }

            var takeover = History.Takeover;
            Root.EnableInClassList(TakeoverClass, takeover != null);
            SetOpen(History.IsOpen);
            OkButton.style.display = takeover != null ? DisplayStyle.Flex : DisplayStyle.None;
            Icon.style.display = takeover != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (takeover != null)
            {
                foreach (var s in Severities)
                {
                    Icon.EnableInClassList(NotificationDrawerController.IconClass(s), s == takeover.Severity);
                }

                // The takeover keeps its own rules (flexible, ellipsis): its title never widens the top bar.
                Reserved.Enabled = false;
                Label.text = takeover.Title;
            }
            else
            {
                Reserved.Enabled = true;
                var text = CountText(History.UnreadCount);
                if (Label.text != text)
                {
                    Label.text = text;
                    Reserved.Grow();
                }
            }
        }
    }
}
