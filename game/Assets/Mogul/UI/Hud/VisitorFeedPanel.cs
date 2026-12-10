using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The What visitors say panel (visitor-feed spec), opened from the Resort menu: the thoughts of the last 24 game
    /// hours of the visitors in the resort grouped by kind and place, negative and positive separately (at most 8 each, the
    /// most visitors first), with the number of visitors, the average wait where there is one and a Show me button per
    /// group. Anchored to the left screen edge between the top HUD row and the bottom bar, scrollable, closed by its Close
    /// button, a tap outside it or Escape. While open it refreshes at most twice a second.
    /// </summary>
    public sealed class VisitorFeedPanel
    {
        public const string EntryId = "visitor-feed";
        public const string EntryLabel = "What visitors say";
        public const string IconClass = "hud-icon--visitors";
        public const string InstanceName = "visitor-feed-instance";
        public const string HiddenClass = "hud--hidden";
        public const string EmptyText = "Visitors have nothing to say yet.";
        public const string ShowMeText = "Show me";

        /// <summary>The least real time between two refreshes while open (ms).</summary>
        public const int RefreshIntervalMs = 500;

        /// <summary>Gap kept to the HUD elements around the panel (px).</summary>
        public const float Gap = 8f;

        public const float MaxWidth = 420f;

        private readonly Func<GameSession> _session;
        private readonly VisualElement _hud;
        private readonly List<(ThoughtFeedEntry Entry, Button ShowMe)> _rows = new List<(ThoughtFeedEntry, Button)>();
        private IVisualElementScheduledItem _timer;

        /// <param name="root">The HUD document root.</param>
        /// <param name="session">The running game.</param>
        public VisitorFeedPanel(VisualElement root, Func<GameSession> session)
        {
            _hud = root;
            _session = session;
            Container = root.Q(InstanceName);
            Frame = Container.Q("visitor-feed-frame");
            Panel = Container.Q("visitor-feed-panel");
            CloseButton = Container.Q<Button>("visitor-feed-close");
            Body = Container.Q<ScrollView>("visitor-feed-body");
            EmptyLabel = Container.Q<Label>("visitor-feed-empty");
            NegativeHeading = Container.Q<Label>("visitor-feed-negative-heading");
            PositiveHeading = Container.Q<Label>("visitor-feed-positive-heading");
            Negative = Container.Q("visitor-feed-negative");
            Positive = Container.Q("visitor-feed-positive");
            CloseButton.clicked += Close;
            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Panel.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Container.RegisterCallback<PointerDownEvent>(OnPointerDown); // a tap outside the frame closes
            Container.RegisterCallback<GeometryChangedEvent>(_ => Layout());
            Container.style.display = DisplayStyle.None;
        }

        public VisualElement Container { get; }

        public VisualElement Frame { get; }

        public VisualElement Panel { get; }

        public Button CloseButton { get; }

        public ScrollView Body { get; }

        public Label EmptyLabel { get; }

        public Label NegativeHeading { get; }

        public Label PositiveHeading { get; }

        public VisualElement Negative { get; }

        public VisualElement Positive { get; }

        public bool IsOpen { get; private set; }

        /// <summary>Times the content was refreshed (for tests: at most twice a second).</summary>
        public int Refreshes { get; private set; }

        public event Action Opened;

        public event Action Closed;

        /// <summary>The summary texts of the listed groups, negative first, each as shown ("Waited too long at Dorfbahn").</summary>
        public IReadOnlyList<string> SummaryTexts
        {
            get
            {
                var texts = new List<string>();
                foreach (var list in new[] { Negative, Positive })
                {
                    foreach (var row in list.Children())
                    {
                        texts.Add(row.Q<Label>(className: "visitor-feed__text").text);
                    }
                }

                return texts;
            }
        }

        /// <summary>The count and average text of a listed row ("34 visitors · avg 17 min").</summary>
        public string DetailText(int index)
        {
            var rows = new List<VisualElement>();
            rows.AddRange(Negative.Children());
            rows.AddRange(Positive.Children());
            return rows[index].Q<Label>(className: "visitor-feed__count").text;
        }

        /// <summary>The Show me button of the listed group at <paramref name="index"/> (negative first).</summary>
        public Button ShowMeButton(int index) => _rows[index].ShowMe;

        public int RowCount => _rows.Count;

        public void Open()
        {
            if (IsOpen || _session() == null)
            {
                return;
            }

            IsOpen = true;
            Refresh();
            Container.RemoveFromClassList(HiddenClass);
            Container.style.display = DisplayStyle.Flex;
            Body.scrollOffset = Vector2.zero;
            Layout();
            Panel.Focus();
            _timer = Container.schedule.Execute(Refresh).Every(RefreshIntervalMs);
            Opened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            _timer?.Pause();
            _timer = null;
            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        /// <summary>Shows the latest groups.</summary>
        public void Refresh()
        {
            var session = _session();
            if (session == null || !IsOpen)
            {
                return;
            }

            Refreshes++;
            var now = session.Calendar.GameSeconds;
            var feed = session.Visitors.Feed;
            var negative = feed.Top(now, false);
            var positive = feed.Top(now, true);
            _rows.Clear();
            Fill(Negative, negative, session.Visitors);
            Fill(Positive, positive, session.Visitors);
            var any = negative.Count + positive.Count > 0;
            EmptyLabel.style.display = any ? DisplayStyle.None : DisplayStyle.Flex;
            NegativeHeading.style.display = negative.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            PositiveHeading.style.display = positive.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>The line of a group: "34 visitors · avg 17 min" (the average only for waits).</summary>
        public static string DetailOf(ThoughtFeedEntry entry)
        {
            var text = entry.Visitors + (entry.Visitors == 1 ? " visitor" : " visitors");
            return ThoughtKinds.IsWait(entry.Kind)
                ? text + " · avg " + Mathf.RoundToInt(entry.AverageValue).ToString(CultureInfo.InvariantCulture) + " min"
                : text;
        }

        /// <summary>Moves the camera to the place group <paramref name="entry"/> concerns (Show me); false when it is gone.</summary>
        public bool ShowMe(ThoughtFeedEntry entry)
        {
            var point = _session()?.Visitors.SubjectPosition(entry.SubjectKind, entry.SubjectId);
            if (!point.HasValue)
            {
                return false;
            }

            CameraControls.Current?.FocusOn(point.Value);
            return true;
        }

        private void Fill(VisualElement list, List<ThoughtFeedEntry> entries, VisitorSystem system)
        {
            list.Clear();
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var row = new VisualElement { name = "visitor-feed-row-" + entry.Kind + "-" + entry.SubjectId };
                row.AddToClassList("visitor-feed__row");
                var text = new Label(ThoughtKinds.Summary(entry.Kind, system.SubjectName(entry.SubjectKind, entry.SubjectId))) { pickingMode = PickingMode.Ignore };
                text.AddToClassList("body");
                text.AddToClassList("visitor-feed__text");
                var count = new Label(DetailOf(entry)) { pickingMode = PickingMode.Ignore };
                count.AddToClassList("caption");
                count.AddToClassList("visitor-feed__count");
                var show = new Button(() => ShowMe(entry)) { name = "visitor-feed-show-" + entry.Kind + "-" + entry.SubjectId, text = ShowMeText };
                show.AddToClassList("mogul-button");
                show.AddToClassList("visitor-feed__show");
                row.Add(text);
                row.Add(count);
                row.Add(show);
                list.Add(row);
                _rows.Add((entry, show));
            }
        }

        public void Layout()
        {
            var area = Container.worldBound;
            if (float.IsNaN(area.width) || area.width <= 0f)
            {
                return;
            }

            var top = area.yMin + 24f;
            var bottom = area.yMax - 24f;
            var right = area.xMax - 24f;
            top = Mathf.Max(top, Bottom("hud-top-area"), Bottom("notification-line"));
            bottom = Mathf.Min(bottom, Top("build"), Top("main-menu"));
            var strip = _hud.Q("camera-controls-strip");
            if (strip != null && strip.resolvedStyle.display != DisplayStyle.None && strip.worldBound.width > 0f)
            {
                right = Mathf.Min(right, strip.worldBound.xMin - Gap);
            }

            var debug = _hud.Q("debug-stack");
            if (debug != null && debug.worldBound.width > 0f && debug.worldBound.yMin < bottom)
            {
                right = Mathf.Min(right, debug.worldBound.xMin - Gap);
            }

            Frame.style.top = top - area.yMin;
            Frame.style.bottom = area.yMax - bottom;
            Frame.style.left = 24f;
            Frame.style.width = Mathf.Max(0f, Mathf.Min(MaxWidth, right - area.xMin - 24f));
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (IsOpen && evt.target == Container)
            {
                evt.StopPropagation();
                Close();
            }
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

        private float Bottom(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.worldBound.height > 0f && !float.IsNaN(e.worldBound.yMax) ? e.worldBound.yMax + Gap : float.MinValue;
        }

        private float Top(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.worldBound.height > 0f && !float.IsNaN(e.worldBound.yMin) ? e.worldBound.yMin - Gap : float.MaxValue;
        }
    }
}
