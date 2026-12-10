using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using Mogul.Simulation.Visitors.Reviews;
using Mogul.UI.Details;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>The four filters of the Guest reviews panel (guest-reviews "Filters").</summary>
    public enum GuestReviewFilter
    {
        Stars,
        Skill,
        Budget,
        Topic,
    }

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
        public const string NoMatchText = "No reviews match these filters.";
        public const string ClearFiltersText = "Clear filters";
        public const string AllText = "All";
        public const string ShowMeText = "Show me";
        public const string FilterOpenClass = "guest-reviews__filter--open";
        public const string FilterSetClass = "guest-reviews__filter--set";
        public const string OptionSelectedClass = "guest-reviews__option--selected";

        private static readonly GuestReviewFilter[] Filters = { GuestReviewFilter.Stars, GuestReviewFilter.Skill, GuestReviewFilter.Budget, GuestReviewFilter.Topic };

        /// <summary>The least real time between two refreshes while open (ms).</summary>
        public const int RefreshIntervalMs = 500;

        /// <summary>Gap kept to the HUD elements around the panel (px).</summary>
        public const float Gap = 8f;

        public const float MaxWidth = 440f;

        private readonly Func<GameSession> _session;
        private readonly VisualElement _hud;
        private readonly List<Review> _shown = new List<Review>();
        private IVisualElementScheduledItem _timer;
        private readonly Dictionary<GuestReviewFilter, Button> _filterButtons = new Dictionary<GuestReviewFilter, Button>();

        /// <summary>The chosen option per filter; -1 is All (stars 1–5, otherwise the enum value).</summary>
        private readonly Dictionary<GuestReviewFilter, int> _chosen = new Dictionary<GuestReviewFilter, int>();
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
            NoMatchLabel = Container.Q<Label>("guest-reviews-no-match");
            ClearFiltersButton = Container.Q<Button>("guest-reviews-clear");
            Options = Container.Q("guest-reviews-options");
            var filters = Container.Q("guest-reviews-filters");
            foreach (var f in Filters)
            {
                _chosen[f] = -1;
                var filter = f;
                var button = new Button(() => ToggleOptions(filter)) { name = "guest-reviews-filter-" + f.ToString().ToLowerInvariant() };
                button.AddToClassList("mogul-button");
                button.AddToClassList("guest-reviews__filter");
                _filterButtons[f] = button;
                filters.Add(button);
            }

            ClearFiltersButton.clicked += ClearFilters;
            ShowOptions(null);
            UpdateFilterButtons();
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

        public Label NoMatchLabel { get; }

        public Button ClearFiltersButton { get; }

        /// <summary>The options of the open filter (44 px buttons); empty when none is open.</summary>
        public VisualElement Options { get; }

        /// <summary>The filter whose options are showing, or null.</summary>
        public GuestReviewFilter? OpenFilter { get; private set; }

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

        /// <summary>The button of <paramref name="filter"/> in the filter row ("Stars: All").</summary>
        public Button FilterButton(GuestReviewFilter filter) => _filterButtons[filter];

        /// <summary>The option button labelled <paramref name="label"/> of the open filter, or null.</summary>
        public Button OptionButton(string label) => Options.Query<Button>().Where(b => b.text == label).First();

        /// <summary>The chosen option of <paramref name="filter"/> as shown ("All", "1 star", "Beginner", "Lifts &amp; queues").</summary>
        public string ChosenText(GuestReviewFilter filter) => OptionText(filter, _chosen[filter]);

        /// <summary>Whether any filter is set.</summary>
        public bool IsFiltered
        {
            get
            {
                foreach (var f in Filters)
                {
                    if (_chosen[f] >= 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Sets <paramref name="filter"/> to <paramref name="value"/> (-1: All), closes its options and refreshes.</summary>
        public void Choose(GuestReviewFilter filter, int value)
        {
            _chosen[filter] = value;
            ShowOptions(null);
            UpdateFilterButtons();
            Refresh();
        }

        /// <summary>Back to all reviews (Clear filters).</summary>
        public void ClearFilters()
        {
            foreach (var f in Filters)
            {
                _chosen[f] = -1;
            }

            ShowOptions(null);
            UpdateFilterButtons();
            Refresh();
        }

        /// <summary>Whether <paramref name="review"/> passes every chosen filter.</summary>
        public bool Matches(Review review)
        {
            var stars = _chosen[GuestReviewFilter.Stars];
            var skill = _chosen[GuestReviewFilter.Skill];
            var budget = _chosen[GuestReviewFilter.Budget];
            var topic = _chosen[GuestReviewFilter.Topic];
            return (stars < 0 || review.Stars == stars)
                   && (skill < 0 || (int)review.Skill == skill)
                   && (budget < 0 || (int)review.Budget == budget)
                   && (topic < 0 || (review.HasTopic && (int)review.Topic == topic));
        }

        /// <summary>The option values of a filter in order, All (-1) first.</summary>
        public static IReadOnlyList<int> OptionValues(GuestReviewFilter filter)
        {
            var values = new List<int> { -1 };
            switch (filter)
            {
                case GuestReviewFilter.Stars:
                    for (var s = 1; s <= 5; s++)
                    {
                        values.Add(s);
                    }

                    break;
                case GuestReviewFilter.Skill:
                    foreach (VisitorSkill s in Enum.GetValues(typeof(VisitorSkill)))
                    {
                        values.Add((int)s);
                    }

                    break;
                case GuestReviewFilter.Budget:
                    foreach (VisitorBudget b in Enum.GetValues(typeof(VisitorBudget)))
                    {
                        values.Add((int)b);
                    }

                    break;
                default:
                    foreach (var t in ReviewTopics.All)
                    {
                        values.Add((int)t);
                    }

                    break;
            }

            return values;
        }

        /// <summary>The text of an option: "All", "1 star", "3 stars", "Beginner", "Economy", "Lifts &amp; queues".</summary>
        public static string OptionText(GuestReviewFilter filter, int value)
        {
            if (value < 0)
            {
                return AllText;
            }

            return filter switch
            {
                GuestReviewFilter.Stars => value == 1 ? "1 star" : value.ToString(CultureInfo.InvariantCulture) + " stars",
                GuestReviewFilter.Skill => ((VisitorSkill)value).ToString(),
                GuestReviewFilter.Budget => ((VisitorBudget)value).ToString(),
                _ => ReviewTopics.Name((ReviewTopic)value),
            };
        }

        public static string FilterName(GuestReviewFilter filter) => filter.ToString();

        private void ToggleOptions(GuestReviewFilter filter) => ShowOptions(OpenFilter == filter ? (GuestReviewFilter?)null : filter);

        private void ShowOptions(GuestReviewFilter? filter)
        {
            OpenFilter = filter;
            Options.Clear();
            if (filter.HasValue)
            {
                var f = filter.Value;
                foreach (var value in OptionValues(f))
                {
                    var v = value;
                    var option = new Button(() => Choose(f, v)) { name = "guest-reviews-option-" + f.ToString().ToLowerInvariant() + "-" + v, text = OptionText(f, v) };
                    option.AddToClassList("mogul-button");
                    option.AddToClassList("guest-reviews__option");
                    if (_chosen[f] == v)
                    {
                        option.AddToClassList(OptionSelectedClass);
                    }

                    Options.Add(option);
                }
            }

            Options.style.display = filter.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var pair in _filterButtons)
            {
                pair.Value.EnableInClassList(FilterOpenClass, filter == pair.Key);
            }
        }

        private void UpdateFilterButtons()
        {
            foreach (var pair in _filterButtons)
            {
                pair.Value.text = FilterName(pair.Key) + ": " + ChosenText(pair.Key);
                pair.Value.EnableInClassList(FilterSetClass, _chosen[pair.Key] >= 0);
            }
        }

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
            ShowOptions(null);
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
                if (Matches(review))
                {
                    _shown.Add(review);
                }
            }

            AverageLabel.text = AverageText(_shown);
            CountLabel.text = CountText(_shown.Count);
            EmptyLabel.text = EmptyText;
            NoMatchLabel.text = NoMatchText;
            var none = _feed.Count == 0;
            var noMatch = !none && _shown.Count == 0;
            EmptyLabel.style.display = none ? DisplayStyle.Flex : DisplayStyle.None;
            NoMatchLabel.style.display = noMatch ? DisplayStyle.Flex : DisplayStyle.None;
            ClearFiltersButton.style.display = noMatch && IsFiltered ? DisplayStyle.Flex : DisplayStyle.None;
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

        /// <summary>The Show me button of the listed card at <paramref name="index"/>, or null when its place is gone or it has none.</summary>
        public Button ShowMeButton(int index) => List[index].Q<Button>(className: "guest-reviews__show");

        /// <summary>Whether <paramref name="review"/> names a place that still exists (it gets a Show me button).</summary>
        public bool CanShow(Review review) =>
            review != null && review.HasPlace && _session()?.Visitors.SubjectPosition(review.PlaceKind, review.PlaceId).HasValue == true;

        /// <summary>
        /// Show me (guest-reviews "Show me from a review"): closes the panel, selects the place so its details panel opens
        /// (lifts and buildings; slopes and parking lots have no details panel) and moves the camera to it — a lift's base
        /// station, a slope's start, a building. False when the place is gone.
        /// </summary>
        public bool ShowMe(Review review)
        {
            var point = review != null && review.HasPlace ? _session()?.Visitors.SubjectPosition(review.PlaceKind, review.PlaceId) : null;
            if (!point.HasValue)
            {
                return false;
            }

            Close();
            if (TrySelection(review.PlaceKind, review.PlaceId, out var target))
            {
                WorldSelectionHub.Select(target);
            }

            CameraControls.Current?.FocusOn(point.Value);
            return true;
        }

        /// <summary>The selection of a review's place: a lift (a gondola leg selects its gondola) or a building; false for the rest.</summary>
        public static bool TrySelection(ThoughtSubjectKind kind, long id, out SelectionTarget target)
        {
            target = default;
            switch (kind)
            {
                case ThoughtSubjectKind.Lift:
                {
                    var lift = (int)id;
                    if (GondolaLegs.TryDecode(lift, out var gondola, out _, out _))
                    {
                        lift = gondola;
                    }

                    target = new SelectionTarget(SelectionKind.Lift, lift);
                    return true;
                }

                case ThoughtSubjectKind.Hotel:
                    target = new SelectionTarget(SelectionKind.Hotel, (int)id);
                    return true;
                case ThoughtSubjectKind.Apartment:
                    target = new SelectionTarget(SelectionKind.Apartment, (int)id);
                    return true;
                case ThoughtSubjectKind.Lodging:
                    target = new SelectionTarget(SelectionKind.Lodging, (int)id);
                    return true;
                case ThoughtSubjectKind.Venue:
                    target = new SelectionTarget(SelectionKind.Venue, (int)id);
                    return true;
                default:
                    return false;
            }
        }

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
            if (CanShow(review))
            {
                var show = new Button(() => ShowMe(review)) { name = "guest-reviews-show-" + index, text = ShowMeText };
                show.AddToClassList("mogul-button");
                show.AddToClassList("guest-reviews__show");
                bottom.Add(show);
            }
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
