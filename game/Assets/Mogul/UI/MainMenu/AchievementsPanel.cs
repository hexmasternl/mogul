using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Achievements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.MainMenu
{
    /// <summary>
    /// The Achievements panel of the main menu (achievements-panel spec; game-play-achievements design §9): a full-height
    /// panel with the title, the unlocked count ("7 / 24 unlocked") and Back, and one row per achievement in catalogue
    /// order. A row shows its badge, name and description; on the right the unlock date, or the lock icon with "Locked"
    /// (and for a counted achievement a progress bar with "4,120 / 10,000"). A locked hidden achievement shows a "?"
    /// badge, "Hidden achievement" and "Keep playing to discover it.". Back, a tap on Back or Escape closes it. While
    /// open it follows <see cref="AchievementProfile.Changed"/>.
    /// </summary>
    public sealed class AchievementsPanel
    {
        public const string InstanceName = "achievements-instance";
        public const string Title = "Achievements";
        public const string HiddenName = "Hidden achievement";
        public const string HiddenDescription = "Keep playing to discover it.";
        public const string LockedText = "Locked";
        public const string UnlockedText = "Unlocked";
        public const string LockedClass = "achievement-row--locked";
        public const string HiddenClass = "achievement-row--hidden";

        /// <summary>The minimum row height in reference pixels (spec "Panel layout and input").</summary>
        public const float MinRowHeight = 64f;

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private readonly AchievementProfile _profile;
        private readonly Dictionary<string, Row> _rows = new Dictionary<string, Row>();

        /// <param name="root">The main menu document root (holds the panel instance).</param>
        /// <param name="profile">The player's achievements.</param>
        public AchievementsPanel(VisualElement root, AchievementProfile profile)
        {
            _profile = profile ?? throw new ArgumentNullException(nameof(profile));
            Container = root.Q(InstanceName) ?? throw new ArgumentException("The root has no " + InstanceName + ".", nameof(root));
            Frame = Container.Q("achievements-frame");
            Panel = Container.Q("achievements-panel");
            BackButton = Container.Q<Button>("achievements-back");
            CountLabel = Container.Q<Label>("achievements-count");
            List = Container.Q<ScrollView>("achievements-list");
            List.mode = ScrollViewMode.Vertical;
            List.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            List.verticalScrollerVisibility = ScrollerVisibility.Auto;
            List.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;

            BackButton.clicked += Close;
            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Panel.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Container.style.display = DisplayStyle.None;
        }

        public VisualElement Container { get; }

        public VisualElement Frame { get; }

        public VisualElement Panel { get; }

        public Button BackButton { get; }

        /// <summary>"7 / 24 unlocked".</summary>
        public Label CountLabel { get; }

        public ScrollView List { get; }

        public bool IsOpen { get; private set; }

        public event Action Opened;

        public event Action Closed;

        /// <summary>The row of achievement <paramref name="id"/> while open; null otherwise.</summary>
        public Row RowOf(string id) => _rows.TryGetValue(id, out var row) ? row : null;

        /// <summary>"7 / 24 unlocked".</summary>
        public static string CountText(int unlocked, int total) =>
            unlocked.ToString("N0", Invariant) + " / " + total.ToString("N0", Invariant) + " unlocked";

        /// <summary>"4,120 / 10,000" in the HUD number format.</summary>
        public static string ProgressText(long best, long target) =>
            Math.Min(best, target).ToString("N0", Invariant) + " / " + target.ToString("N0", Invariant);

        /// <summary>The unlock date in the player's time zone, as "3 March 2027".</summary>
        public static string DateText(DateTime utc) =>
            (utc.Kind == DateTimeKind.Local ? utc : DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime()).ToString("d MMMM yyyy", Invariant);

        public void Open()
        {
            if (IsOpen)
            {
                return;
            }

            IsOpen = true;
            _profile.Changed += Refresh;
            Refresh();
            Container.style.display = DisplayStyle.Flex;
            List.scrollOffset = Vector2.zero;
            Panel.Focus();
            Opened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            _profile.Changed -= Refresh;
            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        /// <summary>Rebuilds the count and the rows from the profile.</summary>
        public void Refresh()
        {
            CountLabel.text = CountText(_profile.UnlockedCount, _profile.Catalogue.Count);
            _rows.Clear();
            List.Clear();
            Row last = null;
            foreach (var a in _profile.Catalogue)
            {
                var row = new Row(a, _profile.UnlockedUtc(a.Id), _profile.BestProgress(a.Id));
                _rows[a.Id] = row;
                List.Add(row.Root);
                last = row;
            }

            last?.Root.AddToClassList("achievement-row--last");
        }

        private void OnCancel(NavigationCancelEvent evt)
        {
            evt.StopPropagation();
            Close();
        }

        private void OnKey(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape)
            {
                evt.StopPropagation();
                Close();
            }
        }

        /// <summary>One achievement: badge, name and description, and its state on the right.</summary>
        public sealed class Row
        {
            internal Row(AchievementDefinition a, DateTime? unlockedUtc, long best)
            {
                Id = a.Id;
                IsUnlocked = unlockedUtc.HasValue;
                IsMasked = a.Hidden && !IsUnlocked;
                Root = new VisualElement { name = "achievement-" + a.Id, pickingMode = PickingMode.Ignore };
                Root.AddToClassList("achievement-row");
                Root.EnableInClassList(LockedClass, !IsUnlocked);
                Root.EnableInClassList(HiddenClass, IsMasked);

                IconId = IsMasked ? AchievementCatalogue.HiddenIconId : a.IconId;
                Badge = new VisualElement { name = "achievement-badge", pickingMode = PickingMode.Ignore };
                Badge.AddToClassList("achievement-badge");
                BadgeIcon = new VisualElement { name = "achievement-badge-icon", pickingMode = PickingMode.Ignore };
                BadgeIcon.AddToClassList("achievement-badge__icon");
                BadgeIcon.AddToClassList("achievement-badge__icon--" + IconId);
                Badge.Add(BadgeIcon);
                Root.Add(Badge);

                var text = new VisualElement { pickingMode = PickingMode.Ignore };
                text.AddToClassList("achievement-row__text");
                Root.Add(text);
                Name = new Label(IsMasked ? HiddenName : a.Name) { name = "achievement-name", pickingMode = PickingMode.Ignore };
                Name.AddToClassList("achievement-row__name");
                text.Add(Name);
                Description = new Label(IsMasked ? HiddenDescription : a.Description) { name = "achievement-description", pickingMode = PickingMode.Ignore };
                Description.AddToClassList("label");
                Description.AddToClassList("achievement-row__description");
                text.Add(Description);

                var state = new VisualElement { pickingMode = PickingMode.Ignore };
                state.AddToClassList("achievement-row__state");
                Root.Add(state);
                var line = new VisualElement { pickingMode = PickingMode.Ignore };
                line.AddToClassList("achievement-row__state-line");
                state.Add(line);
                if (IsUnlocked)
                {
                    StateText = new Label(UnlockedText) { name = "achievement-state", pickingMode = PickingMode.Ignore };
                    StateText.AddToClassList("label");
                    StateText.AddToClassList("achievement-row__state-text");
                    line.Add(StateText);
                    Detail = new Label(DateText(unlockedUtc.Value)) { name = "achievement-date", pickingMode = PickingMode.Ignore };
                    Detail.AddToClassList("caption");
                    Detail.AddToClassList("achievement-row__detail");
                    state.Add(Detail);
                    return;
                }

                LockIcon = new VisualElement { name = "achievement-lock", pickingMode = PickingMode.Ignore };
                LockIcon.AddToClassList("achievement-row__state-icon");
                LockIcon.AddToClassList("achievement-row__state-icon--lock");
                line.Add(LockIcon);
                StateText = new Label(LockedText) { name = "achievement-state", pickingMode = PickingMode.Ignore };
                StateText.AddToClassList("label");
                StateText.AddToClassList("achievement-row__state-text");
                line.Add(StateText);
                if (!a.IsCounted || IsMasked)
                {
                    return;
                }

                Progress = a.Target <= 0 ? 0f : Mathf.Clamp01((float)Math.Min(best, a.Target) / a.Target);
                var bar = new VisualElement { name = "achievement-bar", pickingMode = PickingMode.Ignore };
                bar.AddToClassList("achievement-row__bar");
                BarFill = new VisualElement { name = "achievement-bar-fill", pickingMode = PickingMode.Ignore };
                BarFill.AddToClassList("achievement-row__bar-fill");
                BarFill.style.width = Length.Percent(Progress * 100f);
                bar.Add(BarFill);
                state.Add(bar);
                Detail = new Label(ProgressText(best, a.Target)) { name = "achievement-progress", pickingMode = PickingMode.Ignore };
                Detail.AddToClassList("caption");
                Detail.AddToClassList("achievement-row__detail");
                state.Add(Detail);
            }

            public string Id { get; }

            public VisualElement Root { get; }

            public bool IsUnlocked { get; }

            /// <summary>A hidden achievement that is still locked: its name, description and progress are masked.</summary>
            public bool IsMasked { get; }

            /// <summary>The badge icon shown: the achievement's own, or "hidden" (the "?" badge) while masked.</summary>
            public string IconId { get; }

            public VisualElement Badge { get; }

            public VisualElement BadgeIcon { get; }

            public Label Name { get; }

            public Label Description { get; }

            /// <summary>"Unlocked" or "Locked".</summary>
            public Label StateText { get; }

            /// <summary>The lock icon of a locked row; null when unlocked.</summary>
            public VisualElement LockIcon { get; }

            /// <summary>The unlock date ("3 March 2027") or the progress ("4,120 / 10,000"); null for a locked row without progress.</summary>
            public Label Detail { get; }

            /// <summary>The bar's fill share (a locked counted row only; 0 otherwise).</summary>
            public float Progress { get; }

            public VisualElement BarFill { get; }
        }
    }
}
