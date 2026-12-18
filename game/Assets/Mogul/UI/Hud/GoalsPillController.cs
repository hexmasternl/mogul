using System;
using System.Globalization;
using Mogul.Simulation.Milestones;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Goals pill (milestones-panel spec; game-play-milestones design §6): a button right of the money pill that
    /// opens the Milestones panel, with a badge counting the completed milestones whose reward was not claimed yet.
    /// </summary>
    public sealed class GoalsPillController
    {
        public const string HiddenClass = "hud--hidden";
        public const string OpenClass = "goals-pill--open";

        private MilestoneSystem _milestones;

        public GoalsPillController(VisualElement pill)
        {
            Pill = pill as Button ?? throw new ArgumentException("The Goals pill is a button.", nameof(pill));
            Badge = pill.Q<Label>("goals-badge");
            Reserved = new ReservedWidth(Badge, HudFormat.BadgeTemplate) { Minimum = BadgeMinimum };
            Pill.clicked += () => Clicked?.Invoke();
            ShowCount(0);
        }

        public Button Pill { get; }

        public Label Badge { get; }

        /// <summary>The count shown on the badge (0 while hidden).</summary>
        public int Count { get; private set; }

        public bool BadgeVisible => !Badge.ClassListContains(HiddenClass);

        /// <summary>Raised when the pill is tapped, clicked or submitted.</summary>
        public event Action Clicked;

        /// <summary>Follows <paramref name="milestones"/> (null: none) from now on.</summary>
        public void Use(MilestoneSystem milestones)
        {
            if (_milestones != null)
            {
                _milestones.Changed -= Refresh;
            }

            _milestones = milestones;
            if (_milestones != null)
            {
                _milestones.Changed += Refresh;
            }

            Refresh();
        }

        /// <summary>Shows the current unclaimed count.</summary>
        public void Refresh() => ShowCount(_milestones?.UnclaimedCount ?? 0);

        /// <summary>
        /// Compact: the "Goals" caption is hidden because the top row has no room for it even with the weather pill
        /// compact (a narrow window at a large UI scale). The icon and the badge stay, and the pill keeps its hit target.
        /// </summary>
        public bool Compact { get; private set; }

        /// <summary>The width the caption takes on the pill, measured before it was hidden.</summary>
        public float CaptionWidth { get; private set; }

        public void SetCompact(bool compact)
        {
            var caption = Pill.Q<Label>(className: "goals-pill__caption");
            if (compact == Compact || caption == null)
            {
                return;
            }

            if (compact)
            {
                var bound = caption.worldBound;
                CaptionWidth = float.IsNaN(bound.width) ? 0f : bound.width + 8f;
            }

            Compact = compact;
            caption.style.display = compact ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>Marks the pill while its panel is open.</summary>
        public void SetOpen(bool open) => Pill.EnableInClassList(OpenClass, open);

        /// <summary>The badge's text: the count, or <c>99+</c> above 99 (milestones-panel spec "Unclaimed badge").</summary>
        public static string BadgeText(int count) =>
            count > MaxShown ? MaxShown.ToString(CultureInfo.InvariantCulture) + "+" : count.ToString(CultureInfo.InvariantCulture);

        /// <summary>The badge's own minimum (its height, so a one-digit count stays a disc; <c>.goals-pill__badge</c>).</summary>
        public const float BadgeMinimum = 22f;

        /// <summary>Counts above this read <c>99+</c>.</summary>
        public const int MaxShown = 99;

        /// <summary>The badge's width reservation (template <c>00</c>, game-ui-hud-stable-widths design §5).</summary>
        public ReservedWidth Reserved { get; }

        /// <summary>
        /// Shows <paramref name="count"/> on the badge (hidden at 0). The text is written only when it changes; used by
        /// <see cref="Refresh"/>, and by tests to show a count without completing milestones.
        /// </summary>
        public void ShowCount(int count)
        {
            Count = count;
            var text = BadgeText(count);
            if (Badge.text != text)
            {
                Badge.text = text;
                Reserved?.Grow();
            }

            Badge.EnableInClassList(HiddenClass, count <= 0);
        }
    }
}
