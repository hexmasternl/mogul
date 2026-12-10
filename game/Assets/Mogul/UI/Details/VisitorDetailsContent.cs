using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using Mogul.Simulation.Visitors.Appearance;
using Mogul.UI.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// A visitor's details (visitor-inspection "Visitor details panel"): name, sport and level, kind, mood band with a bar
    /// and an icon, budget, what they are doing, their day plan, spending, their latest thoughts and the other members of
    /// their group as buttons, with a Follow button. Everything is visible without hovering; every control is at least
    /// 44 x 44 px. Refreshes while open; closes when the visitor leaves the resort. Rows for later needs and moods
    /// (guest amenities, ski school) are added by appending to <see cref="Root"/> in the content's own Refresh.
    /// </summary>
    public sealed class VisitorDetailsContent : IDetailsContent
    {
        public const string MoodBarName = "visitor-mood-bar";

        private readonly Func<GameSession> _session;
        private readonly VisitorFollow _follow;
        private readonly ulong _seed;
        private readonly List<int> _shownMembers = new List<int>();

        public VisitorDetailsContent(Func<GameSession> session, int visitorId, VisitorFollow follow = null)
        {
            _session = session;
            _follow = follow;
            VisitorId = visitorId;
            _seed = Visitor?.AppearanceSeed ?? 0;
            Root = new VisualElement { name = "visitor-details" };
            SportLabel = DetailsRows.Row(Root, "Sport", "visitor-sport");
            KindLabel = DetailsRows.Row(Root, "Guest", "visitor-kind");
            MoodLabel = DetailsRows.Row(Root, "Mood", "visitor-mood");
            var bar = new VisualElement { name = MoodBarName, pickingMode = PickingMode.Ignore };
            bar.style.height = 10;
            bar.style.marginBottom = 6;
            bar.style.backgroundColor = new Color(0f, 0f, 0f, 0.25f);
            MoodFill = new VisualElement { name = "visitor-mood-fill", pickingMode = PickingMode.Ignore };
            MoodFill.style.height = Length.Percent(100f);
            MoodFill.style.backgroundColor = new Color(0.85f, 0.7f, 0.25f, 1f);
            bar.Add(MoodFill);
            Root.Add(bar);
            BudgetLabel = DetailsRows.Row(Root, "Budget", "visitor-budget");
            ActivityLabel = DetailsRows.Row(Root, "Doing", "visitor-activity");
            DetailsRows.Section(Root, "Day plan");
            HomeLabel = DetailsRows.Row(Root, "Sleeps at", "visitor-home");
            StayLabel = DetailsRows.Row(Root, "Stay", "visitor-stay");
            PlanLabel = DetailsRows.Row(Root, "Today", "visitor-plan");
            PlanLabel.style.whiteSpace = WhiteSpace.Normal;
            DetailsRows.Section(Root, "Spending");
            SpentStayLabel = DetailsRows.Row(Root, "This stay", "visitor-spent-stay");
            SpentTodayLabel = DetailsRows.Row(Root, "Today", "visitor-spent-today");
            DetailsRows.Section(Root, "Thoughts");
            Thoughts = new VisualElement { name = "visitor-thoughts", pickingMode = PickingMode.Ignore };
            Root.Add(Thoughts);
            GroupSection = DetailsRows.Section(Root, "Travelling with");
            Group = new VisualElement { name = "visitor-group", pickingMode = PickingMode.Ignore };
            Root.Add(Group);
            FollowButton = DetailsRows.WideButton(Root, VisitorFollow.FollowText, "visitor-follow", ToggleFollow);
            FollowButton.style.minHeight = 48;
        }

        public int VisitorId { get; }

        public VisualElement Root { get; }

        public Label SportLabel { get; }

        public Label KindLabel { get; }

        public Label MoodLabel { get; }

        public VisualElement MoodFill { get; }

        public Label BudgetLabel { get; }

        public Label ActivityLabel { get; }

        public Label HomeLabel { get; }

        public Label StayLabel { get; }

        public Label PlanLabel { get; }

        public Label SpentStayLabel { get; }

        public Label SpentTodayLabel { get; }

        public VisualElement Thoughts { get; }

        public Label GroupSection { get; }

        public VisualElement Group { get; }

        public Button FollowButton { get; }

        /// <summary>The thought sentences shown, newest first, each "10:42 — Waited 18 minutes at Dorfbahn.".</summary>
        public IReadOnlyList<string> ThoughtTexts
        {
            get
            {
                var texts = new List<string>();
                foreach (var child in Thoughts.Children())
                {
                    if (child is Label label)
                    {
                        texts.Add(label.text);
                    }
                }

                return texts;
            }
        }

        /// <summary>The buttons of the other group members, in order.</summary>
        public IReadOnlyList<Button> MemberButtons
        {
            get
            {
                var buttons = new List<Button>();
                foreach (var child in Group.Children())
                {
                    if (child is Button button)
                    {
                        buttons.Add(button);
                    }
                }

                return buttons;
            }
        }

        private Visitor Visitor
        {
            get
            {
                var v = _session()?.Visitors.Registry.Find(VisitorId);
                return v != null && (_seed == 0 || v.AppearanceSeed == _seed) ? v : null; // an id may be given to a new visitor
            }
        }

        public string Title => Visitor?.Name ?? "Visitor";

        public bool IsValid => Visitor != null;

        /// <summary>Switches the panel to another member of the group (a tap on their button).</summary>
        public void SelectMember(int memberId) => WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Visitor, memberId));

        /// <summary>Taps the Follow / Stop following button.</summary>
        public void ToggleFollow()
        {
            _follow?.Toggle(VisitorId);
            UpdateFollowButton();
        }

        public void Refresh()
        {
            var session = _session();
            var v = Visitor;
            if (session == null || v == null)
            {
                return;
            }

            var system = session.Visitors;
            var now = session.Calendar.GameSeconds;
            SportLabel.text = (v.Sport == VisitorSport.Ski ? "Skier" : "Snowboarder") + " · " + v.Skill;
            KindLabel.text = v.Kind == VisitorKind.StayGuest ? "Stay guest" : "Day visitor";
            var band = v.MoodBand;
            MoodLabel.text = MoodIcon(band) + " " + VisitorMood.BandName(band) + " · " + Mathf.RoundToInt(v.Mood).ToString(CultureInfo.InvariantCulture);
            MoodFill.style.width = Length.Percent(Mathf.Clamp(v.Mood, 0f, 100f));
            var group = system.Registry.FindGroup(v.GroupId);
            BudgetLabel.text = BudgetName(group?.Budget ?? VisitorBudget.Standard);
            ActivityLabel.text = system.ActivityText(v);
            HomeLabel.text = system.HomeName(v);
            StayLabel.text = system.StayText(v, now);
            var plan = system.PlanToday(v, now);
            PlanLabel.text = plan.Count == 0 ? "Nothing more today" : string.Join("\n", plan);
            SpentStayLabel.text = HudFormat.Taler(v.SpentStay);
            SpentTodayLabel.text = HudFormat.Taler(v.SpentToday);
            ShowThoughts(system, v);
            ShowGroup(system, v, group);
            UpdateFollowButton();
        }

        /// <summary>An icon beside the mood band, so the band is never shown by colour alone.</summary>
        public static string MoodIcon(VisitorMoodBand band) => band switch
        {
            VisitorMoodBand.Delighted => ":D",
            VisitorMoodBand.Happy => ":)",
            VisitorMoodBand.Ok => ":|",
            VisitorMoodBand.Unhappy => ":(",
            _ => ":'(",
        };

        public static string BudgetName(VisitorBudget budget) => budget switch
        {
            VisitorBudget.Economy => "Economy",
            VisitorBudget.Premium => "Premium",
            VisitorBudget.Luxury => "Luxury",
            _ => "Standard",
        };

        private void ShowThoughts(VisitorSystem system, Visitor v)
        {
            var wanted = new List<string>();
            foreach (var t in v.Thoughts.NewestFirst())
            {
                wanted.Add(GameTime(t.Time) + " — " + system.Text(t));
            }

            if (wanted.Count == 0)
            {
                wanted.Add("Nothing on their mind yet.");
            }

            var shown = ThoughtTexts;
            var same = shown.Count == wanted.Count;
            for (var i = 0; same && i < wanted.Count; i++)
            {
                same = shown[i] == wanted[i];
            }

            if (same)
            {
                return;
            }

            Thoughts.Clear();
            foreach (var text in wanted)
            {
                var label = new Label(text) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("body");
                label.style.whiteSpace = WhiteSpace.Normal;
                Thoughts.Add(label);
            }
        }

        private void ShowGroup(VisitorSystem system, Visitor v, VisitorGroup group)
        {
            var others = new List<int>();
            if (group != null)
            {
                foreach (var id in group.Members)
                {
                    if (id != v.Id)
                    {
                        others.Add(id);
                    }
                }
            }

            GroupSection.style.display = others.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            Group.style.display = others.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            var same = others.Count == _shownMembers.Count;
            for (var i = 0; same && i < others.Count; i++)
            {
                same = others[i] == _shownMembers[i];
            }

            if (same)
            {
                return;
            }

            _shownMembers.Clear();
            _shownMembers.AddRange(others);
            Group.Clear();
            foreach (var id in others)
            {
                var memberId = id;
                var member = system.Registry.Find(id);
                var button = new Button(() => SelectMember(memberId))
                {
                    name = "visitor-member-" + id, text = member?.Name ?? "Visitor",
                };
                button.AddToClassList("mogul-button");
                button.style.minHeight = 48;
                button.style.minWidth = 48;
                Group.Add(button);
            }
        }

        private void UpdateFollowButton() =>
            FollowButton.text = _follow != null && _follow.Follows(VisitorId) ? VisitorFollow.StopFollowingText : VisitorFollow.FollowText;

        private static string GameTime(long gameSeconds) =>
            Mogul.Simulation.Time.GameCalendar.LocalDateTimeAt(gameSeconds).ToString("HH:mm", CultureInfo.InvariantCulture);
    }
}
