using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors.Reviews;
using Mogul.UI.Details;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Guest reviews panel (guest-reviews spec "Guest reviews panel", design §5), opened from the Resort menu: the average
    /// stars (one decimal) and the number of reviews, then the reviews of the groups that left, newest first. Anchored to the
    /// left screen edge between the top HUD row and the bottom bar, scrollable, closed by its Close button, a tap outside it
    /// or Escape. While open it follows the feed, refreshing at most twice a second.
    /// </summary>
    public sealed class GuestReviewsPanel
    {
        public const string EntryId = "guest-reviews";
        public const string EntryLabel = "Guest reviews";
        public const string IconClass = "hud-icon--reviews";
        public const string InstanceName = "guest-reviews-instance";
        public const string HiddenClass = "hud--hidden";
        public const string EmptyText = "No guest has written a review yet.";
        public const string StarOnClass = "guest-reviews__star--on";

        /// <summary>The least real time between two refreshes while open (ms).</summary>
        public const int RefreshIntervalMs = 500;

        /// <summary>Gap kept to the HUD elements around the panel (px).</summary>
        public const float Gap = 8f;

        public const float MaxWidth = 440f;

        private readonly Func<GameSession> _session;
        private readonly VisualElement _hud;
        private readonly List<Review> _shown = new List<Review>();
        private IVisualElementScheduledItem _timer;
        private ReviewFeed _feed;
        private bool _dirty;

        /// <param name="root">The HUD document root.</param>
        /// <param name="session">The running game.</param>
        public GuestReviewsPanel(VisualElement root, Func<GameSession> session)
        {
            _hud = root;
            _session = session;
            Container = root.Q(InstanceName);
            Frame = Container.Q("guest-reviews-frame");
            Panel = Container.Q("guest-reviews-panel");
            CloseButton = Container.Q<Button>("guest-reviews-close");
            Body = Container.Q<ScrollView>("guest-reviews-body");
            EmptyLabel = Container.Q<Label>("guest-reviews-empty");
            AverageLabel = Container.Q<Label>("guest-reviews-average");
            CountLabel = Container.Q<Label>("guest-reviews-count");
            List = Container.Q("guest-reviews-list");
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

        public Label AverageLabel { get; }

        public Label CountLabel { get; }

        /// <summary>The review cards, newest first.</summary>
        public VisualElement List { get; }

        public bool IsOpen { get; private set; }

        /// <summary>Times the content was rebuilt (for tests: at most twice a second).</summary>
        public int Refreshes { get; private set; }

        /// <summary>The listed reviews, newest first.</summary>
        public IReadOnlyList<Review> Shown => _shown;

        public int CardCount => _shown.Count;

        public event Action Opened;

        public event Action Closed;

        /// <summary>The sentence of the listed card at <paramref name="index"/> (newest first).</summary>
        public string CardText(int index) => List[index].Q<Label>(className: "guest-reviews__text").text;

        /// <summary>The writer line of the listed card at <paramref name="index"/>.</summary>
        public string WriterText(int index) => List[index].Q<Label>(className: "guest-reviews__writer").text;

        public void Open()
        {
            if (IsOpen || _session() == null)
            {
                return;
            }

            IsOpen = true;
            Bind(_session().Visitors.Reviews);
            Refresh();
            Container.RemoveFromClassList(HiddenClass);
            Container.style.display = DisplayStyle.Flex;
            Body.scrollOffset = Vector2.zero;
            Layout();
            Panel.Focus();
            _timer = Container.schedule.Execute(RefreshIfChanged).Every(RefreshIntervalMs);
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
            Bind(null);
            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        /// <summary>Rebuilds the summary and the cards from the feed.</summary>
        public void Refresh()
        {
            var session = _session();
            if (session == null || !IsOpen)
            {
                return;
            }

            if (_feed != session.Visitors.Reviews)
            {
                Bind(session.Visitors.Reviews);
            }

            _dirty = false;
            Refreshes++;
            _shown.Clear();
            foreach (var review in _feed.NewestFirst())
            {
                _shown.Add(review);
            }

            AverageLabel.text = AverageText(_shown);
            CountLabel.text = CountText(_shown.Count);
            EmptyLabel.text = EmptyText;
            EmptyLabel.style.display = _shown.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            List.Clear();
            for (var i = 0; i < _shown.Count; i++)
            {
                List.Add(Card(_shown[i], i));
            }
        }

        /// <summary>"3.4": the mean stars of <paramref name="reviews"/> to one decimal; "–" when there are none.</summary>
        public static string AverageText(IReadOnlyList<Review> reviews)
        {
            if (reviews == null || reviews.Count == 0)
            {
                return "–";
            }

            var sum = 0;
            foreach (var r in reviews)
            {
                sum += r.Stars;
            }

            return ((double)sum / reviews.Count).ToString("0.0", CultureInfo.InvariantCulture);
        }

        /// <summary>"1 review", "57 reviews".</summary>
        public static string CountText(int count) => count == 1 ? "1 review" : count.ToString(CultureInfo.InvariantCulture) + " reviews";

        /// <summary>"Lena K. · Intermediate · Standard · Stay guest · 4 days".</summary>
        public static string WriterLine(Review r) => r.WriterName + " · " + r.Skill + " · " + r.Budget + " · " + r.KindText + " · " + r.DaysText;

        private VisualElement Card(Review review, int index)
        {
            var card = new VisualElement { name = "guest-reviews-card-" + index };
            card.AddToClassList("guest-reviews__card");
            var top = new VisualElement { pickingMode = PickingMode.Ignore };
            top.AddToClassList("guest-reviews__card-top");
            var stars = new VisualElement { pickingMode = PickingMode.Ignore };
            stars.AddToClassList("guest-reviews__stars");
            for (var s = 1; s <= 5; s++)
            {
                var star = new VisualElement { pickingMode = PickingMode.Ignore };
                star.AddToClassList("guest-reviews__star");
                if (s <= review.Stars)
                {
                    star.AddToClassList(StarOnClass);
                }

                stars.Add(star);
            }

            var date = new Label(LiftCertificateBlock.DateText(review.Time)) { pickingMode = PickingMode.Ignore };
            date.AddToClassList("caption");
            date.AddToClassList("guest-reviews__date");
            top.Add(stars);
            top.Add(date);
            var text = new Label(review.Text) { pickingMode = PickingMode.Ignore };
            text.AddToClassList("body");
            text.AddToClassList("guest-reviews__text");
            var bottom = new VisualElement { pickingMode = PickingMode.Ignore };
            bottom.AddToClassList("guest-reviews__card-bottom");
            var writer = new Label(WriterLine(review)) { pickingMode = PickingMode.Ignore };
            writer.AddToClassList("caption");
            writer.AddToClassList("guest-reviews__writer");
            bottom.Add(writer);
            card.Add(top);
            card.Add(text);
            card.Add(bottom);
            return card;
        }

        private void Bind(ReviewFeed feed)
        {
            if (_feed != null)
            {
                _feed.Changed -= OnFeedChanged;
            }

            _feed = feed;
            if (_feed != null)
            {
                _feed.Changed += OnFeedChanged;
            }
        }

        private void OnFeedChanged() => _dirty = true;

        private void RefreshIfChanged()
        {
            if (_dirty || _feed != _session()?.Visitors.Reviews)
            {
                Refresh();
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
