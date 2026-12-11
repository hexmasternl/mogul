using System;
using System.Collections.Generic;
using Mogul.Simulation.Session;
using Mogul.Simulation.Statistics;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Viewing;
using Mogul.UI.Charts;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>The tabs of the Statistics panel.</summary>
    public enum StatisticsTab
    {
        Visitors,
        Satisfaction,
        Lifts,
        Slopes,
    }

    /// <summary>The columns of the Lifts table.</summary>
    public enum LiftColumn
    {
        Name,
        Rides,
        AverageWait,
        PeakWait,
        Uptime,
        Complaints,
    }

    /// <summary>The columns of the Slopes table.</summary>
    public enum SlopeColumn
    {
        Name,
        Colour,
        Runs,
        Complaints,
    }

    /// <summary>One row of the Lifts table: an existing lift's figures over the range.</summary>
    public sealed class LiftStatsRow
    {
        public int Id;
        public string Name;
        public int Rides;
        public double? AverageWaitMinutes;
        public int PeakWaitSeconds;
        public double? Uptime;
        public int Complaints;
    }

    /// <summary>One row of the Slopes table: an existing slope's figures over the range.</summary>
    public sealed class SlopeStatsRow
    {
        public int Id;
        public string Name;
        public string Colour;
        public int ColourRank;
        public int Runs;
        public int Complaints;
    }

    /// <summary>
    /// The Statistics panel (statistics-panel spec, game-play-statistics-panel design §6): Visitors, Satisfaction, Lifts and
    /// Slopes tabs over a range (This week, This season, All seasons) chosen once for every tab. Charts show values on a tap,
    /// click or Left/Right, never on hover; the lift and slope tables sort by any column and a row opens its structure like
    /// Show me. Anchored to the left edge inside the safe area, it scrolls, and closes with Close, a tap outside or Escape.
    /// While open it redraws once per game hour and when a day closes, keeping tab, range, sort and chart selections.
    /// </summary>
    public sealed class StatisticsPanel
    {
        public const string EntryId = "statistics";
        public const string EntryLabel = "Statistics";
        public const string IconClass = "hud-icon--statistics";
        public const string InstanceName = "statistics-instance";
        public const string HiddenClass = "hud--hidden";
        public const string TabSelectedClass = "statistics__tab--selected";
        public const string SortedClass = "statistics__header-cell--sorted";
        public const string ChartHint = "Tap a bar or point to see its values";
        public const string NoComplaintsText = "No complaints in this period.";
        public const string NoRatingsText = "No day ratings in this period yet.";
        public const string DescendingGlyph = " ▼";
        public const string AscendingGlyph = " ▲";

        /// <summary>How often (real milliseconds) the open panel checks whether a game hour passed.</summary>
        public const int PollIntervalMs = 250;

        public const float Gap = 8f;

        public const float MaxWidth = 640f;

        private static readonly StatisticsTab[] Tabs = { StatisticsTab.Visitors, StatisticsTab.Satisfaction, StatisticsTab.Lifts, StatisticsTab.Slopes };
        private static readonly StatRange[] Ranges = { StatRange.ThisWeek, StatRange.ThisSeason, StatRange.AllSeasons };
        private static readonly string[] SkillNames = { "Beginner", "Novice", "Intermediate", "Advanced", "Expert" };

        private static readonly Color StayColour = new Color(0.18f, 0.42f, 0.72f, 1f);
        private static readonly Color DayColour = new Color(0.85f, 0.55f, 0.18f, 1f);
        private static readonly Color ReputationColour = new Color(0.22f, 0.55f, 0.36f, 1f);
        private static readonly Color ValueColour = new Color(0.55f, 0.32f, 0.70f, 1f);

        private readonly Func<GameSession> _session;
        private readonly VisualElement _hud;
        private readonly Button[] _tabs = new Button[4];
        private readonly Button[] _ranges = new Button[3];
        private readonly VisualElement[] _sections = new VisualElement[4];
        private readonly Dictionary<LiftColumn, Button> _liftHeaders = new Dictionary<LiftColumn, Button>();
        private readonly Dictionary<SlopeColumn, Button> _slopeHeaders = new Dictionary<SlopeColumn, Button>();
        private readonly List<Label> _skillLabels = new List<Label>();
        private readonly List<LiftStatsRow> _liftRows = new List<LiftStatsRow>();
        private readonly List<SlopeStatsRow> _slopeRows = new List<SlopeStatsRow>();
        private readonly List<Button> _liftRowButtons = new List<Button>();
        private readonly List<Button> _slopeRowButtons = new List<Button>();
        private readonly List<Label> _complaintLabels = new List<Label>();
        private GameSession _open;
        private ResortStatistics _stats;
        private long _lastHour = long.MinValue;
        private IVisualElementScheduledItem _poll;

        public StatisticsPanel(VisualElement root, Func<GameSession> session)
        {
            _hud = root;
            _session = session;
            Container = root.Q(InstanceName);
            Frame = Container.Q("statistics-frame");
            Panel = Container.Q("statistics-panel");
            CloseButton = Container.Q<Button>("statistics-close");
            Body = Container.Q<ScrollView>("statistics-body");

            var tabs = Container.Q("statistics-tabs");
            for (var i = 0; i < Tabs.Length; i++)
            {
                var tab = Tabs[i];
                _tabs[i] = new Button(() => SelectTab(tab)) { name = "statistics-tab-" + tab.ToString().ToLowerInvariant(), text = tab.ToString() };
                _tabs[i].AddToClassList("mogul-button");
                _tabs[i].AddToClassList("statistics__tab");
                tabs.Add(_tabs[i]);
            }

            var ranges = Container.Q("statistics-ranges");
            for (var i = 0; i < Ranges.Length; i++)
            {
                var range = Ranges[i];
                _ranges[i] = new Button(() => SelectRange(range)) { name = "statistics-range-" + i, text = RangeName(range) };
                _ranges[i].AddToClassList("mogul-button");
                _ranges[i].AddToClassList("statistics__tab");
                ranges.Add(_ranges[i]);
            }

            for (var i = 0; i < _sections.Length; i++)
            {
                _sections[i] = new VisualElement { name = "statistics-section-" + Tabs[i].ToString().ToLowerInvariant() };
                Body.Add(_sections[i]);
            }

            BuildVisitors(_sections[0]);
            BuildSatisfaction(_sections[1]);
            BuildLifts(_sections[2]);
            BuildSlopes(_sections[3]);

            CloseButton.clicked += Close;
            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Panel.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Container.RegisterCallback<PointerDownEvent>(OnPointerDown); // a tap outside the frame closes
            Container.RegisterCallback<GeometryChangedEvent>(_ => Layout());
            Container.style.display = DisplayStyle.None;
            UpdateButtons();
        }

        public VisualElement Container { get; }

        public VisualElement Frame { get; }

        public VisualElement Panel { get; }

        public Button CloseButton { get; }

        public ScrollView Body { get; }

        public bool IsOpen { get; private set; }

        public StatisticsTab SelectedTab { get; private set; } = StatisticsTab.Visitors;

        public StatRange SelectedRange { get; private set; } = StatRange.ThisSeason;

        /// <summary>How often the open panel redrew (tests: live updates are not every frame).</summary>
        public int Refreshes { get; private set; }

        public SeriesChart ArrivalsChart { get; private set; }

        public SeriesChart PeakChart { get; private set; }

        public SeriesChart SatisfactionChart { get; private set; }

        public SeriesChart RatingChart { get; private set; }

        public SeriesChart RidesChart { get; private set; }

        public SeriesChart RunsChart { get; private set; }

        public Label RatingNote { get; private set; }

        /// <summary>Whether the day rating line shows (only when the range has ratings).</summary>
        public bool ShowsRatingLine => RatingChart.parent.style.display != DisplayStyle.None;

        public VisualElement ComplaintList { get; private set; }

        /// <summary>The texts of the top complaints list, first row first (or the no-complaints sentence).</summary>
        public IReadOnlyList<string> ComplaintTexts
        {
            get
            {
                var t = new List<string>();
                foreach (var l in _complaintLabels)
                {
                    t.Add(l.text);
                }

                return t;
            }
        }

        /// <summary>The skill mix lines ("Beginner 20 %"), Beginner first.</summary>
        public IReadOnlyList<string> SkillTexts
        {
            get
            {
                var t = new List<string>();
                foreach (var l in _skillLabels)
                {
                    t.Add(l.text);
                }

                return t;
            }
        }

        /// <summary>The skill shares (0–1) of the range's arrivals, Beginner first; all 0 with no arrivals.</summary>
        public double[] SkillShares { get; private set; } = new double[PeriodFigures.SkillCount];

        public IReadOnlyList<LiftStatsRow> LiftRows => _liftRows;

        public IReadOnlyList<SlopeStatsRow> SlopeRows => _slopeRows;

        public IReadOnlyList<Button> LiftRowButtons => _liftRowButtons;

        public IReadOnlyList<Button> SlopeRowButtons => _slopeRowButtons;

        public LiftColumn LiftSort { get; private set; } = LiftColumn.Rides;

        public bool LiftDescending { get; private set; } = true;

        public SlopeColumn SlopeSort { get; private set; } = SlopeColumn.Runs;

        public bool SlopeDescending { get; private set; } = true;

        public event Action Opened;

        public event Action Closed;

        public Button Tab(StatisticsTab tab) => _tabs[Array.IndexOf(Tabs, tab)];

        public Button RangeButton(StatRange range) => _ranges[Array.IndexOf(Ranges, range)];

        public VisualElement Section(StatisticsTab tab) => _sections[Array.IndexOf(Tabs, tab)];

        public Button LiftHeader(LiftColumn column) => _liftHeaders[column];

        public Button SlopeHeader(SlopeColumn column) => _slopeHeaders[column];

        /// <summary>The charts of a tab.</summary>
        public IReadOnlyList<SeriesChart> ChartsOf(StatisticsTab tab) => tab switch
        {
            StatisticsTab.Visitors => new[] { ArrivalsChart, PeakChart },
            StatisticsTab.Satisfaction => new[] { SatisfactionChart, RatingChart },
            StatisticsTab.Lifts => new[] { RidesChart },
            _ => new[] { RunsChart },
        };

        public static string RangeName(StatRange range) => range switch
        {
            StatRange.ThisWeek => "This week",
            StatRange.ThisSeason => "This season",
            _ => "All seasons",
        };

        /// <summary>Opens on the Visitors tab with This season (statistics-panel "Open the panel").</summary>
        public void Open()
        {
            var session = _session();
            if (IsOpen || session == null)
            {
                return;
            }

            IsOpen = true;
            _open = session;
            _stats = session.Statistics;
            _stats.DayClosed += OnDayClosed;
            SelectedTab = StatisticsTab.Visitors;
            SelectedRange = StatRange.ThisSeason;
            foreach (var tab in Tabs)
            {
                foreach (var chart in ChartsOf(tab))
                {
                    chart.Blur();
                }
            }

            _lastHour = HourOf(session);
            UpdateButtons();
            Refresh();
            Container.RemoveFromClassList(HiddenClass);
            Container.style.display = DisplayStyle.Flex;
            Body.scrollOffset = Vector2.zero;
            Layout();
            _poll ??= Container.schedule.Execute(Tick).Every(PollIntervalMs);
            _poll.Resume();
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
            if (_stats != null)
            {
                _stats.DayClosed -= OnDayClosed;
            }

            _stats = null;
            _open = null;
            _poll?.Pause();
            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        /// <summary>Shows <paramref name="tab"/> with the chosen range.</summary>
        public void SelectTab(StatisticsTab tab)
        {
            SelectedTab = tab;
            UpdateButtons();
            Refresh();
        }

        /// <summary>Uses <paramref name="range"/> on every tab until the panel closes.</summary>
        public void SelectRange(StatRange range)
        {
            SelectedRange = range;
            UpdateButtons();
            Refresh();
        }

        /// <summary>Sorts the Lifts table by <paramref name="column"/>; the sorted column again flips the order.</summary>
        public void SortLifts(LiftColumn column)
        {
            LiftDescending = column == LiftSort ? !LiftDescending : column != LiftColumn.Name;
            LiftSort = column;
            Refresh();
        }

        /// <summary>Sorts the Slopes table by <paramref name="column"/>; the sorted column again flips the order.</summary>
        public void SortSlopes(SlopeColumn column)
        {
            SlopeDescending = column == SlopeSort ? !SlopeDescending : column != SlopeColumn.Name;
            SlopeSort = column;
            Refresh();
        }

        /// <summary>Checks the game clock (scheduled while open): redraws once per game hour.</summary>
        public void Tick()
        {
            var session = _open;
            if (!IsOpen || session == null)
            {
                return;
            }

            var hour = HourOf(session);
            if (hour != _lastHour)
            {
                _lastHour = hour;
                Refresh();
            }
        }

        /// <summary>Redraws the selected tab from the statistics, keeping tab, range, sort and chart selections.</summary>
        public void Refresh()
        {
            var session = _open ?? _session();
            if (session == null)
            {
                return;
            }

            var stats = session.Statistics;
            Refreshes++;
            for (var i = 0; i < _sections.Length; i++)
            {
                _sections[i].style.display = Tabs[i] == SelectedTab ? DisplayStyle.Flex : DisplayStyle.None;
            }

            var points = stats.Range(SelectedRange);
            var noHistory = points.Count <= 1;
            var dates = new List<DateTime>(points.Count);
            foreach (var p in points)
            {
                dates.Add(p.Date);
            }

            switch (SelectedTab)
            {
                case StatisticsTab.Visitors:
                    RefreshVisitors(stats, points, dates, noHistory);
                    break;
                case StatisticsTab.Satisfaction:
                    RefreshSatisfaction(stats, points, dates, noHistory);
                    break;
                case StatisticsTab.Lifts:
                    RefreshLifts(session, stats, points, dates, noHistory);
                    break;
                default:
                    RefreshSlopes(session, stats, points, dates, noHistory);
                    break;
            }
        }

        /// <summary>Closes the panel, selects lift <paramref name="liftId"/> so its details open, and moves the camera to it like Show me.</summary>
        public void ChooseLift(int liftId)
        {
            var session = _open ?? _session();
            Close();
            WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Lift, liftId));
            var position = session == null ? null : FinancePanel.PositionOf(session, new StructureRef(StructureKind.Lift, liftId));
            if (position.HasValue)
            {
                CameraControls.Current?.FocusOn(position.Value);
            }
        }

        /// <summary>Closes the panel, selects slope <paramref name="slopeId"/> and moves the camera to its middle.</summary>
        public void ChooseSlope(int slopeId)
        {
            var session = _open ?? _session();
            Close();
            WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Slope, slopeId));
            var slope = session?.SlopeNetwork.FindSlope(slopeId);
            if (slope != null && slope.ControlPoints.Count > 0)
            {
                CameraControls.Current?.FocusOn(slope.ControlPoints[slope.ControlPoints.Count / 2]);
            }
        }

        /// <summary>
        /// Keeps the panel left-anchored below the top HUD row, above the bottom bar, the Main menu button and the debug
        /// toggles, and left of the camera controls, at any window shape and UI scale.
        /// </summary>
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

        // --- building ----------------------------------------------------------------------------------------------

        private static Label Caption(VisualElement parent, string text, string cls = "caption")
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.AddToClassList(cls);
            l.AddToClassList(cls == "caption" ? "statistics__caption" : "statistics__value-caption");
            parent.Add(l);
            return l;
        }

        private static SeriesChart AddChart(VisualElement parent, string title, string chartName, SeriesChartKind kind)
        {
            var host = new VisualElement { name = chartName + "-host" };
            Caption(host, title);
            var chart = new SeriesChart(chartName, kind);
            host.Add(chart);
            host.Add(chart.Legend);
            var value = Caption(host, ChartHint, "label");
            value.name = chartName + "-caption";
            chart.SelectionChanged += text => value.text = text;
            parent.Add(host);
            return chart;
        }

        /// <summary>The caption label under a chart.</summary>
        public static Label CaptionOf(SeriesChart chart) => chart.parent.Q<Label>(chart.name + "-caption");

        private void BuildVisitors(VisualElement section)
        {
            ArrivalsChart = AddChart(section, "Arrivals: stay guests (striped) and day visitors", "statistics-arrivals", SeriesChartKind.StackedBars);
            PeakChart = AddChart(section, "Most visitors in the resort at once", "statistics-peak", SeriesChartKind.Lines);
            Caption(section, "Skill levels of the arrivals");
            for (var i = 0; i < PeriodFigures.SkillCount; i++)
            {
                var l = new Label { name = "statistics-skill-" + i, pickingMode = PickingMode.Ignore };
                l.AddToClassList("body");
                l.AddToClassList("statistics__line");
                _skillLabels.Add(l);
                section.Add(l);
            }
        }

        private void BuildSatisfaction(VisualElement section)
        {
            SatisfactionChart = AddChart(section, "Reputation and resort value", "statistics-satisfaction", SeriesChartKind.Lines);
            RatingChart = AddChart(section, "Average visitor day rating", "statistics-rating", SeriesChartKind.Lines);
            RatingNote = Caption(section, NoRatingsText, "label");
            RatingNote.name = "statistics-rating-note";
            Caption(section, "Top complaints");
            ComplaintList = new VisualElement { name = "statistics-complaints", pickingMode = PickingMode.Ignore };
            section.Add(ComplaintList);
        }

        private void BuildLifts(VisualElement section)
        {
            RidesChart = AddChart(section, "Lift rides", "statistics-rides", SeriesChartKind.StackedBars);
            var table = Table(section, "statistics-lift-table");
            foreach (LiftColumn column in Enum.GetValues(typeof(LiftColumn)))
            {
                var c = column;
                var b = HeaderCell(table, () => SortLifts(c), column == LiftColumn.Name);
                b.name = "statistics-lift-header-" + column.ToString().ToLowerInvariant();
                _liftHeaders[column] = b;
            }
        }

        private void BuildSlopes(VisualElement section)
        {
            RunsChart = AddChart(section, "Slope runs", "statistics-runs", SeriesChartKind.StackedBars);
            var table = Table(section, "statistics-slope-table");
            foreach (SlopeColumn column in Enum.GetValues(typeof(SlopeColumn)))
            {
                var c = column;
                var b = HeaderCell(table, () => SortSlopes(c), column == SlopeColumn.Name);
                b.name = "statistics-slope-header-" + column.ToString().ToLowerInvariant();
                _slopeHeaders[column] = b;
            }
        }

        private static VisualElement Table(VisualElement section, string tableName)
        {
            var table = new VisualElement { name = tableName };
            table.AddToClassList("statistics__table");
            var header = new VisualElement { name = tableName + "-header" };
            header.AddToClassList("statistics__table-header");
            table.Add(header);
            var rows = new VisualElement { name = tableName + "-rows" };
            table.Add(rows);
            section.Add(table);
            return header;
        }

        private static Button HeaderCell(VisualElement header, Action sort, bool first)
        {
            var b = new Button(sort);
            b.AddToClassList("mogul-button");
            b.AddToClassList("statistics__header-cell");
            if (first)
            {
                b.AddToClassList("statistics__first-column");
            }

            header.Add(b);
            return b;
        }

        // --- refreshing --------------------------------------------------------------------------------------------

        private void RefreshVisitors(ResortStatistics stats, List<PeriodFigures> points, List<DateTime> dates, bool noHistory)
        {
            var stay = new double[points.Count];
            var day = new double[points.Count];
            var peak = new double[points.Count];
            for (var i = 0; i < points.Count; i++)
            {
                stay[i] = points[i].StayArrivals;
                day[i] = points[i].DayArrivals;
                peak[i] = points[i].PeakInResort;
            }

            ArrivalsChart.SetData(dates, new[]
            {
                new ChartSeries("Stay guests", stay, StayColour, patterned: true),
                new ChartSeries("Day visitors", day, DayColour),
            }, i => StatisticsFormat.Point(points[i]) + " · " + StatisticsFormat.Count(points[i].Arrivals) + " arrivals ("
                    + StatisticsFormat.Count(points[i].StayArrivals) + " stay, " + StatisticsFormat.Count(points[i].DayArrivals) + " day)", noHistory);
            PeakChart.SetData(dates, new[] { new ChartSeries("Visitors present", peak, StayColour) },
                i => StatisticsFormat.Point(points[i]) + " · " + StatisticsFormat.Count(points[i].PeakInResort) + " visitors at the busiest moment", noHistory);

            var sum = stats.Sum(SelectedRange);
            var total = 0;
            foreach (var n in sum.ArrivalsBySkill)
            {
                total += n;
            }

            // whole percentages by the largest remainder, so the shown shares add up to 100 %
            var percents = new int[PeriodFigures.SkillCount];
            if (total > 0)
            {
                var remainders = new double[PeriodFigures.SkillCount];
                var given = 0;
                for (var i = 0; i < PeriodFigures.SkillCount; i++)
                {
                    var exact = sum.ArrivalsBySkill[i] * 100.0 / total;
                    percents[i] = (int)Math.Floor(exact);
                    remainders[i] = exact - percents[i];
                    given += percents[i];
                }

                for (; given < 100; given++)
                {
                    var best = 0;
                    for (var i = 1; i < PeriodFigures.SkillCount; i++)
                    {
                        if (remainders[i] > remainders[best])
                        {
                            best = i;
                        }
                    }

                    percents[best]++;
                    remainders[best] = -1;
                }
            }

            SkillShares = new double[PeriodFigures.SkillCount];
            for (var i = 0; i < PeriodFigures.SkillCount; i++)
            {
                SkillShares[i] = total > 0 ? sum.ArrivalsBySkill[i] / (double)total : 0.0;
                _skillLabels[i].text = SkillNames[i] + "  " + (total > 0 ? percents[i] + " %" : StatisticsFormat.NoData)
                    + "  (" + StatisticsFormat.Count(sum.ArrivalsBySkill[i]) + ")";
            }
        }

        private void RefreshSatisfaction(ResortStatistics stats, List<PeriodFigures> points, List<DateTime> dates, bool noHistory)
        {
            var reputation = new double[points.Count];
            var value = new double[points.Count];
            var rating = new double[points.Count];
            var anyRating = false;
            for (var i = 0; i < points.Count; i++)
            {
                var closed = !ReferenceEquals(points[i], stats.Today) && !IsTodaysWeek(stats, points[i]);
                reputation[i] = closed ? points[i].Reputation : double.NaN; // judged at night: today has none yet
                value[i] = closed ? points[i].ResortValue : double.NaN;
                var avg = points[i].AverageDayRating;
                rating[i] = avg ?? double.NaN;
                anyRating |= avg.HasValue;
            }

            SatisfactionChart.SetData(dates, new[]
            {
                new ChartSeries("Reputation", reputation, ReputationColour),
                new ChartSeries("Resort value", value, ValueColour, dashed: true),
            }, i => StatisticsFormat.Point(points[i]) + (double.IsNaN(reputation[i])
                ? " · judged tonight"
                : " · reputation " + reputation[i].ToString("0") + " · resort value " + value[i].ToString("0")), noHistory);

            RatingChart.parent.style.display = anyRating ? DisplayStyle.Flex : DisplayStyle.None;
            RatingNote.style.display = anyRating ? DisplayStyle.None : DisplayStyle.Flex;
            RatingChart.SetData(dates, anyRating ? new[] { new ChartSeries("Day rating", rating, ReputationColour) } : new ChartSeries[0],
                i => StatisticsFormat.Point(points[i]) + (double.IsNaN(rating[i]) ? " · no ratings" : " · day rating " + rating[i].ToString("0")), noHistory);

            ComplaintList.Clear();
            _complaintLabels.Clear();
            var top = stats.TopComplaints(SelectedRange, 5);
            if (top.Count == 0)
            {
                AddComplaintLine(NoComplaintsText);
            }

            var session = _open ?? _session();
            foreach (var c in top)
            {
                AddComplaintLine(StatisticsFormat.Complaint(c.Kind, PlaceName(session, c.Place), stats.LongWaitMinutes) + " — " + StatisticsFormat.Count(c.Count));
            }
        }

        private static bool IsTodaysWeek(ResortStatistics stats, PeriodFigures p) =>
            p is WeekEntry && ResortStatistics.WeekStartOf(p.Date) == ResortStatistics.WeekStartOf(stats.Today.Date)
            && p.Date.AddDays(p.DayCount - 1) == stats.Today.Date;

        private void AddComplaintLine(string text)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.AddToClassList("body");
            l.AddToClassList("statistics__line");
            _complaintLabels.Add(l);
            ComplaintList.Add(l);
        }

        private void RefreshLifts(GameSession session, ResortStatistics stats, List<PeriodFigures> points, List<DateTime> dates, bool noHistory)
        {
            var rides = new double[points.Count];
            for (var i = 0; i < points.Count; i++)
            {
                rides[i] = points[i].Rides;
            }

            RidesChart.SetData(dates, new[] { new ChartSeries("Lift rides", rides, StayColour) },
                i => StatisticsFormat.Point(points[i]) + " · " + StatisticsFormat.Count(points[i].Rides) + " lift rides", noHistory);

            var sum = stats.Sum(SelectedRange);
            _liftRows.Clear();
            var query = new StructureFactsQuery(session);
            foreach (var condition in session.Maintenance.Conditions)
            {
                var id = condition.LiftId;
                var f = sum.LiftOf(id);
                _liftRows.Add(new LiftStatsRow
                {
                    Id = id,
                    Name = query.For(new StructureRef(StructureKind.Lift, id))?.Name ?? "Lift " + id,
                    Rides = f?.Rides ?? 0,
                    AverageWaitMinutes = f?.AverageWaitMinutes,
                    PeakWaitSeconds = f?.PeakWaitSeconds ?? 0,
                    Uptime = f?.Uptime,
                    Complaints = sum.ComplaintsAt(StatPlace.Lift(id)),
                });
            }

            _liftRows.Sort((a, b) =>
            {
                var c = LiftSort switch
                {
                    LiftColumn.Name => string.CompareOrdinal(a.Name, b.Name),
                    LiftColumn.Rides => a.Rides.CompareTo(b.Rides),
                    LiftColumn.AverageWait => (a.AverageWaitMinutes ?? -1).CompareTo(b.AverageWaitMinutes ?? -1),
                    LiftColumn.PeakWait => a.PeakWaitSeconds.CompareTo(b.PeakWaitSeconds),
                    LiftColumn.Uptime => (a.Uptime ?? -1).CompareTo(b.Uptime ?? -1),
                    _ => a.Complaints.CompareTo(b.Complaints),
                };
                c = LiftDescending ? -c : c;
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });

            UpdateHeaders(_liftHeaders, LiftSort, LiftDescending, LiftHeaderText);
            var rows = Section(StatisticsTab.Lifts).Q("statistics-lift-table-rows");
            rows.Clear();
            _liftRowButtons.Clear();
            foreach (var r in _liftRows)
            {
                var id = r.Id;
                var b = Row(rows, () => ChooseLift(id), r.Name, StatisticsFormat.Count(r.Rides), StatisticsFormat.Minutes(r.AverageWaitMinutes),
                    r.PeakWaitSeconds > 0 ? StatisticsFormat.Minutes(r.PeakWaitSeconds / 60.0) : StatisticsFormat.NoData,
                    StatisticsFormat.Percent(r.Uptime), StatisticsFormat.Count(r.Complaints));
                b.name = "statistics-lift-row-" + id;
                _liftRowButtons.Add(b);
            }
        }

        private void RefreshSlopes(GameSession session, ResortStatistics stats, List<PeriodFigures> points, List<DateTime> dates, bool noHistory)
        {
            var runs = new double[points.Count];
            for (var i = 0; i < points.Count; i++)
            {
                runs[i] = points[i].Runs;
            }

            RunsChart.SetData(dates, new[] { new ChartSeries("Slope runs", runs, DayColour) },
                i => StatisticsFormat.Point(points[i]) + " · " + StatisticsFormat.Count(points[i].Runs) + " slope runs", noHistory);

            var sum = stats.Sum(SelectedRange);
            _slopeRows.Clear();
            foreach (var slope in session.SlopeNetwork.Slopes)
            {
                _slopeRows.Add(new SlopeStatsRow
                {
                    Id = slope.Id,
                    Name = "Slope " + slope.Id,
                    Colour = Mogul.UI.Build.Terrain.SlopeEditText.DifficultyText(slope.Colour),
                    ColourRank = (int)slope.Colour,
                    Runs = sum.RunsOf(slope.Id),
                    Complaints = sum.ComplaintsAt(StatPlace.Slope(slope.Id)),
                });
            }

            _slopeRows.Sort((a, b) =>
            {
                var c = SlopeSort switch
                {
                    SlopeColumn.Name => a.Id.CompareTo(b.Id),
                    SlopeColumn.Colour => a.ColourRank.CompareTo(b.ColourRank),
                    SlopeColumn.Runs => a.Runs.CompareTo(b.Runs),
                    _ => a.Complaints.CompareTo(b.Complaints),
                };
                c = SlopeDescending ? -c : c;
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });

            UpdateHeaders(_slopeHeaders, SlopeSort, SlopeDescending, SlopeHeaderText);
            var rows = Section(StatisticsTab.Slopes).Q("statistics-slope-table-rows");
            rows.Clear();
            _slopeRowButtons.Clear();
            foreach (var r in _slopeRows)
            {
                var id = r.Id;
                var b = Row(rows, () => ChooseSlope(id), r.Name, r.Colour, StatisticsFormat.Count(r.Runs), StatisticsFormat.Count(r.Complaints));
                b.name = "statistics-slope-row-" + id;
                _slopeRowButtons.Add(b);
            }
        }

        public static string LiftHeaderText(LiftColumn column) => column switch
        {
            LiftColumn.Name => "Lift",
            LiftColumn.Rides => "Rides",
            LiftColumn.AverageWait => "Avg wait",
            LiftColumn.PeakWait => "Peak wait",
            LiftColumn.Uptime => "Uptime",
            _ => "Complaints",
        };

        public static string SlopeHeaderText(SlopeColumn column) => column switch
        {
            SlopeColumn.Name => "Slope",
            SlopeColumn.Colour => "Colour",
            SlopeColumn.Runs => "Runs",
            _ => "Complaints",
        };

        private static void UpdateHeaders<T>(Dictionary<T, Button> headers, T sorted, bool descending, Func<T, string> text)
        {
            foreach (var pair in headers)
            {
                var isSorted = EqualityComparer<T>.Default.Equals(pair.Key, sorted);
                pair.Value.text = text(pair.Key) + (isSorted ? descending ? DescendingGlyph : AscendingGlyph : string.Empty);
                pair.Value.EnableInClassList(SortedClass, isSorted);
            }
        }

        private static Button Row(VisualElement rows, Action choose, params string[] cells)
        {
            var b = new Button(choose);
            b.AddToClassList("mogul-button");
            b.AddToClassList("statistics__row");
            for (var i = 0; i < cells.Length; i++)
            {
                var l = new Label(cells[i]) { pickingMode = PickingMode.Ignore };
                l.AddToClassList("label");
                l.AddToClassList("statistics__cell");
                if (i == 0)
                {
                    l.AddToClassList("statistics__cell--name");
                    l.AddToClassList("statistics__first-column");
                }

                b.Add(l);
            }

            rows.Add(b);
            return b;
        }

        private static string PlaceName(GameSession session, StatPlace place)
        {
            if (place.Kind == StatPlaceKind.Slope)
            {
                return "Slope " + place.Id;
            }

            var name = session == null ? null : new StructureFactsQuery(session).For(new StructureRef(StructureKind.Lift, place.Id))?.Name;
            return name ?? "Lift " + place.Id;
        }

        private void UpdateButtons()
        {
            for (var i = 0; i < _tabs.Length; i++)
            {
                _tabs[i].EnableInClassList(TabSelectedClass, Tabs[i] == SelectedTab);
            }

            for (var i = 0; i < _ranges.Length; i++)
            {
                _ranges[i].EnableInClassList(TabSelectedClass, Ranges[i] == SelectedRange);
            }
        }

        private static long HourOf(GameSession session) => Mogul.Simulation.Time.GameCalendar.LocalSeconds(session.Calendar.GameSeconds) / 3600;

        private void OnDayClosed()
        {
            if (IsOpen)
            {
                _lastHour = _open != null ? HourOf(_open) : _lastHour;
                Refresh();
            }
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
