using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Charts
{
    /// <summary>How a <see cref="SeriesChart"/> draws its series.</summary>
    public enum SeriesChartKind
    {
        /// <summary>One bar per point; the series stack on top of each other, the first at the bottom.</summary>
        StackedBars,

        /// <summary>One line per series.</summary>
        Lines,
    }

    /// <summary>One series of a <see cref="SeriesChart"/>: a value per point (NaN: no value at that point).</summary>
    public sealed class ChartSeries
    {
        public ChartSeries(string name, double[] values, Color color, bool dashed = false, bool patterned = false)
        {
            Name = name;
            Values = values ?? new double[0];
            Color = color;
            Dashed = dashed;
            Patterned = patterned;
        }

        public string Name { get; }

        public double[] Values { get; }

        public Color Color { get; }

        /// <summary>A line drawn dashed (lines), so series differ by more than colour.</summary>
        public bool Dashed { get; }

        /// <summary>A bar part filled with stripes (bars), so stacked parts differ by more than colour.</summary>
        public bool Patterned { get; }
    }

    /// <summary>
    /// A chart of the Statistics panel (game-play-statistics-panel design §6), built on the Finance panel's chart base:
    /// stacked bars (one part striped) or several lines (solid or dashed) over dated points, 4 labelled y intervals and
    /// x labels of day numbers (up to 7 points) or month initials. A tap or click selects the point in the column under
    /// the pointer (columns at least 44 reference px wide; with more points than fit, the point nearest the column's
    /// centre); Left/Right move the selection; hovering does nothing. With no closed entries yet a message in words
    /// shows instead of an empty axis, with today so far still drawn.
    /// </summary>
    public sealed class SeriesChart : FinanceChart
    {
        public const string NoHistoryText = "No history yet: the first day is recorded tonight";

        private static readonly string[] MonthInitial = { "J", "F", "M", "A", "M", "J", "J", "A", "S", "O", "N", "D" };

        private readonly List<DateTime> _dates = new List<DateTime>();
        private readonly List<ChartSeries> _series = new List<ChartSeries>();
        private readonly List<Label> _xLabels = new List<Label>();
        private readonly List<int> _xLabelPoints = new List<int>();
        private readonly Label _empty;
        private Func<int, string> _caption;

        public SeriesChart(string chartName, SeriesChartKind kind)
        {
            name = chartName;
            Kind = kind;
            AddToClassList("stats-chart");
            _empty = new Label(NoHistoryText) { name = chartName + "-empty", pickingMode = PickingMode.Ignore };
            _empty.AddToClassList("label");
            _empty.AddToClassList("stats-chart__empty");
            _empty.style.display = DisplayStyle.None;
            Add(_empty);
            Legend = new VisualElement { name = chartName + "-legend" };
            Legend.AddToClassList("stats-chart__legend");
        }

        public SeriesChartKind Kind { get; }

        /// <summary>The legend (line styles or patterns with names); the panel places it under the chart.</summary>
        public VisualElement Legend { get; }

        public IReadOnlyList<ChartSeries> Series => _series;

        public IReadOnlyList<DateTime> Dates => _dates;

        public int PointCount => _dates.Count;

        /// <summary>The selected point, -1 for none.</summary>
        public int SelectedIndex { get; private set; } = -1;

        /// <summary>Whether the no-history message shows.</summary>
        public bool ShowsNoHistory => _empty.style.display == DisplayStyle.Flex;

        public string NoHistoryMessage => _empty.text;

        /// <summary>The texts of the x labels, left to right.</summary>
        public IReadOnlyList<string> XLabelTexts
        {
            get
            {
                var t = new List<string>();
                foreach (var l in _xLabels)
                {
                    if (l.style.display != DisplayStyle.None)
                    {
                        t.Add(l.text);
                    }
                }

                return t;
            }
        }

        /// <summary>The number of tap columns across the plot (at most one per point).</summary>
        public int ColumnCount => Math.Max(1, Math.Min(Math.Max(1, PointCount), Mathf.FloorToInt(PlotWidth / TapColumn)));

        public override float ColumnWidth => PlotWidth / ColumnCount;

        protected override long MinAxisStep => 1;

        protected override string FormatTick(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

        protected override float XOfMonthLabel(int month) => 0f;

        /// <summary>
        /// Sets the points and series. <paramref name="caption"/> gives the caption of a point; <paramref name="noHistory"/>
        /// shows the no-history message. A selection on a point that still exists is kept (live updates).
        /// </summary>
        public void SetData(IReadOnlyList<DateTime> dates, IReadOnlyList<ChartSeries> series, Func<int, string> caption, bool noHistory)
        {
            _dates.Clear();
            _dates.AddRange(dates);
            _series.Clear();
            _series.AddRange(series);
            _caption = caption;
            _empty.style.display = noHistory ? DisplayStyle.Flex : DisplayStyle.None;

            double max = 0;
            for (var i = 0; i < PointCount; i++)
            {
                double stack = 0;
                foreach (var s in _series)
                {
                    var v = i < s.Values.Length ? s.Values[i] : double.NaN;
                    if (double.IsNaN(v))
                    {
                        continue;
                    }

                    if (Kind == SeriesChartKind.StackedBars)
                    {
                        stack += Math.Max(0, v);
                    }
                    else
                    {
                        max = Math.Max(max, v);
                    }
                }

                max = Math.Max(max, stack);
            }

            SetAxis(0, (long)Math.Ceiling(Math.Max(1, max)));
            BuildXLabels();
            BuildLegend();
            if (SelectedIndex >= PointCount)
            {
                SelectedIndex = -1;
            }

            if (SelectedIndex >= 0)
            {
                RaiseSelection(_caption?.Invoke(SelectedIndex) ?? string.Empty);
            }
            else
            {
                CaptionText = string.Empty;
                MarkDirtyRepaint();
            }
        }

        /// <summary>The x (pixels from the chart's left edge) of point <paramref name="index"/>.</summary>
        public float XOfPoint(int index) => LeftMargin + PlotWidth * (index + 0.5f) / Math.Max(1, PointCount);

        public override void SelectAtX(float x)
        {
            if (PointCount == 0)
            {
                return;
            }

            // the column under the pointer is at least 44 px wide; within it, the point nearest the pointer
            var index = Mathf.Clamp(Mathf.RoundToInt((x - LeftMargin) / PlotWidth * PointCount - 0.5f), 0, PointCount - 1);
            Select(index);
        }

        public override void MoveSelection(int delta)
        {
            if (PointCount == 0)
            {
                return;
            }

            Select(SelectedIndex < 0 ? PointCount - 1 : Mathf.Clamp(SelectedIndex + delta, 0, PointCount - 1));
        }

        public void Select(int index)
        {
            if (index < 0 || index >= PointCount)
            {
                return;
            }

            SelectedIndex = index;
            RaiseSelection(_caption?.Invoke(index) ?? string.Empty);
        }

        private void BuildXLabels()
        {
            _xLabelPoints.Clear();
            var lastX = float.NegativeInfinity;
            var days = PointCount <= 7;
            for (var i = 0; i < PointCount; i++)
            {
                var newMonth = i == 0 || _dates[i].Month != _dates[i - 1].Month;
                if (!days && !newMonth)
                {
                    continue;
                }

                var x = XOfPoint(i);
                if (x - lastX < 26f)
                {
                    continue;
                }

                lastX = x;
                _xLabelPoints.Add(i);
            }

            while (_xLabels.Count < _xLabelPoints.Count)
            {
                var l = new Label { pickingMode = PickingMode.Ignore };
                l.AddToClassList("label");
                l.AddToClassList("finance-chart__x-label");
                _xLabels.Add(l);
                Add(l);
            }

            for (var i = 0; i < _xLabels.Count; i++)
            {
                var shown = i < _xLabelPoints.Count;
                _xLabels[i].style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
                if (shown)
                {
                    var d = _dates[_xLabelPoints[i]];
                    _xLabels[i].text = days ? d.Day.ToString(CultureInfo.InvariantCulture) : MonthInitial[d.Month - 1];
                }
            }

            PositionLabels();
        }

        private void BuildLegend()
        {
            Legend.Clear();
            Legend.style.display = _series.Count > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var s in _series)
            {
                var item = new VisualElement();
                item.AddToClassList("stats-chart__legend-item");
                item.Add(new LegendSwatch(s, Kind));
                var label = new Label(s.Name);
                label.AddToClassList("label");
                item.Add(label);
                Legend.Add(item);
            }
        }

        protected override void PositionOwnLabels()
        {
            if (_xLabelPoints == null || _xLabels == null)
            {
                return;
            }

            for (var i = 0; i < _xLabelPoints.Count && i < _xLabels.Count; i++)
            {
                var l = _xLabels[i];
                l.style.position = Position.Absolute;
                l.style.width = 24f;
                l.style.left = XOfPoint(_xLabelPoints[i]) - 12f;
                l.style.top = EffectiveHeight - BottomMargin + 3f;
            }
        }

        private float YOfValue(double value)
        {
            var span = (float)(Ticks[4] - Ticks[0]);
            var f = span <= 0f ? 0f : (float)((value - Ticks[0]) / span);
            return TopMargin + PlotHeight * (1f - Mathf.Clamp01(f));
        }

        protected override void DrawContent(Painter2D p)
        {
            if (PointCount == 0)
            {
                return;
            }

            if (SelectedIndex >= 0)
            {
                var c = resolvedStyle.color;
                var x = XOfPoint(SelectedIndex);
                p.fillColor = new Color(c.r, c.g, c.b, 0.12f);
                var w = Math.Max(4f, PlotWidth / PointCount);
                FillRect(p, x - w * 0.5f, TopMargin, w, PlotHeight);
            }

            if (Kind == SeriesChartKind.StackedBars)
            {
                DrawBars(p);
            }
            else
            {
                DrawLines(p);
            }
        }

        private void DrawBars(Painter2D p)
        {
            var slot = PlotWidth / PointCount;
            var width = Math.Max(1f, Math.Min(slot * 0.75f, 28f));
            for (var i = 0; i < PointCount; i++)
            {
                double bottom = 0;
                foreach (var s in _series)
                {
                    var v = i < s.Values.Length ? s.Values[i] : double.NaN;
                    if (double.IsNaN(v) || v <= 0)
                    {
                        continue;
                    }

                    var y0 = YOfValue(bottom);
                    var y1 = YOfValue(bottom + v);
                    var x = XOfPoint(i) - width * 0.5f;
                    p.fillColor = s.Color;
                    FillRect(p, x, y1, width, y0 - y1);
                    if (s.Patterned)
                    {
                        Stripes(p, x, y1, width, y0 - y1);
                    }

                    bottom += v;
                }
            }
        }

        private static void Stripes(Painter2D p, float x, float y, float w, float h)
        {
            p.strokeColor = new Color(1f, 1f, 1f, 0.55f);
            p.lineWidth = 1f;
            for (var sy = y + 3f; sy < y + h; sy += 4f)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(x, sy));
                p.LineTo(new Vector2(x + w, sy));
                p.Stroke();
            }
        }

        private void DrawLines(Painter2D p)
        {
            foreach (var s in _series)
            {
                p.strokeColor = s.Color;
                p.fillColor = s.Color;
                p.lineWidth = 2f;
                var previous = (Vector2?)null;
                for (var i = 0; i < PointCount; i++)
                {
                    var v = i < s.Values.Length ? s.Values[i] : double.NaN;
                    if (double.IsNaN(v))
                    {
                        previous = null;
                        continue;
                    }

                    var point = new Vector2(XOfPoint(i), YOfValue(v));
                    if (previous.HasValue)
                    {
                        Segment(p, previous.Value, point, s.Dashed);
                    }
                    else
                    {
                        p.BeginPath();
                        p.Arc(point, 2.5f, 0f, 360f);
                        p.Fill();
                    }

                    previous = point;
                }
            }
        }

        internal static void Segment(Painter2D p, Vector2 a, Vector2 b, bool dashed)
        {
            if (!dashed)
            {
                p.BeginPath();
                p.MoveTo(a);
                p.LineTo(b);
                p.Stroke();
                return;
            }

            var length = Vector2.Distance(a, b);
            const float dash = 6f;
            const float gap = 4f;
            for (var t = 0f; t < length; t += dash + gap)
            {
                var end = Mathf.Min(length, t + dash);
                p.BeginPath();
                p.MoveTo(Vector2.Lerp(a, b, t / length));
                p.LineTo(Vector2.Lerp(a, b, end / length));
                p.Stroke();
            }
        }

        private static void FillRect(Painter2D p, float x, float y, float w, float h)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(x, y));
            p.LineTo(new Vector2(x + w, y));
            p.LineTo(new Vector2(x + w, y + h));
            p.LineTo(new Vector2(x, y + h));
            p.ClosePath();
            p.Fill();
        }

        /// <summary>A legend sample: a short solid or dashed line, or a plain or striped block.</summary>
        private sealed class LegendSwatch : VisualElement
        {
            private readonly ChartSeries _series;
            private readonly SeriesChartKind _kind;

            public LegendSwatch(ChartSeries series, SeriesChartKind kind)
            {
                _series = series;
                _kind = kind;
                pickingMode = PickingMode.Ignore;
                AddToClassList("stats-chart__swatch");
                generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    var w = float.IsNaN(resolvedStyle.width) ? 24f : resolvedStyle.width;
                    var h = float.IsNaN(resolvedStyle.height) ? 12f : resolvedStyle.height;
                    if (_kind == SeriesChartKind.Lines)
                    {
                        p.strokeColor = _series.Color;
                        p.lineWidth = 2f;
                        Segment(p, new Vector2(0f, h * 0.5f), new Vector2(w, h * 0.5f), _series.Dashed);
                    }
                    else
                    {
                        p.fillColor = _series.Color;
                        FillRect(p, 0f, 0f, w, h);
                        if (_series.Patterned)
                        {
                            Stripes(p, 0f, 0f, w, h);
                        }
                    }
                };
            }
        }
    }
}
