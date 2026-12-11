using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.Finance;
using Mogul.UI.Hud;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Charts
{
    /// <summary>
    /// A chart of the Finance panel (game-play-finance-panel design §5): drawn with Painter2D, labelled with child labels
    /// (y-axis ticks in short Taler, month initials), at least 160 reference pixels tall. Values show only after a tap or
    /// click (pointer down) or with Left/Right while focused, never on hover; the value text goes to
    /// <see cref="CaptionText"/> and <see cref="SelectionChanged"/>. Every tap column is at least
    /// <see cref="TapColumn"/> wide.
    /// </summary>
    public abstract class FinanceChart : VisualElement
    {
        public const float TapColumn = 44f;
        public const float MinHeight = 160f;
        public const float LeftMargin = 64f;
        public const float RightMargin = 8f;
        public const float TopMargin = 10f;
        public const float BottomMargin = 22f;

        /// <summary>The width used when layout has not run yet (tests): wide enough for twelve 44-pixel columns.</summary>
        public const float FallbackWidth = LeftMargin + RightMargin + 12 * TapColumn;

        private readonly List<Label> _yLabels = new List<Label>();
        private readonly List<Label> _xLabels = new List<Label>();

        protected FinanceChart()
        {
            focusable = true;
            tabIndex = 0;
            AddToClassList("finance-chart");
            generateVisualContent += Draw;
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<KeyDownEvent>(OnKeyDown);
        }

        /// <summary>The value text of the selection, empty when nothing is selected.</summary>
        public string CaptionText { get; protected set; } = string.Empty;

        public event Action<string> SelectionChanged;

        /// <summary>The width of the chart: from layout, or <see cref="FallbackWidth"/> before it ran.</summary>
        public float EffectiveWidth => float.IsNaN(resolvedStyle.width) || resolvedStyle.width <= 1f ? FallbackWidth : resolvedStyle.width;

        public float EffectiveHeight => float.IsNaN(resolvedStyle.height) || resolvedStyle.height <= 1f ? MinHeight : resolvedStyle.height;

        public float PlotWidth => EffectiveWidth - LeftMargin - RightMargin;

        public float PlotHeight => EffectiveHeight - TopMargin - BottomMargin;

        /// <summary>The y-axis tick values, bottom first (5 values: 4 intervals).</summary>
        public long[] Ticks { get; protected set; } = new long[5];

        /// <summary>Texts of the y-axis labels, bottom first.</summary>
        public IReadOnlyList<string> YLabelTexts
        {
            get
            {
                var t = new List<string>();
                foreach (var l in _yLabels)
                {
                    t.Add(l.text);
                }

                return t;
            }
        }

        public int XLabelCount => _xLabels.Count;

        /// <summary>The width of one tap column.</summary>
        public abstract float ColumnWidth { get; }

        /// <summary>Selects what lies at plot-relative x (pixels from the chart's left edge); no-op when nothing is there.</summary>
        public abstract void SelectAtX(float x);

        /// <summary>Moves the selection by <paramref name="delta"/> items (keyboard).</summary>
        public abstract void MoveSelection(int delta);

        /// <summary>
        /// The smallest "nice" axis (1, 2 or 5 times a power of ten) with four equal intervals that covers
        /// <paramref name="min"/> to <paramref name="max"/> and includes zero: its lowest tick and the step.
        /// </summary>
        public static (long Lo, long Step) NiceAxis(long min, long max) => NiceAxis(min, max, 100);

        /// <summary>As <see cref="NiceAxis(long, long)"/> with the smallest step <paramref name="minStep"/> (a power of ten).</summary>
        public static (long Lo, long Step) NiceAxis(long min, long max, long minStep)
        {
            min = Math.Min(min, 0);
            max = Math.Max(max, 0);
            long step = minStep;
            for (long p = minStep; p < 1_000_000_000_000_000L; p *= 10)
            {
                foreach (var m in new[] { 1L, 2L, 5L })
                {
                    step = m * p;
                    var lo = (long)Math.Floor(min / (double)step) * step;
                    if (lo + 4 * step >= max)
                    {
                        return (lo, step);
                    }
                }
            }

            return ((long)Math.Floor(min / (double)step) * step, step);
        }

        protected void SetAxis(long min, long max)
        {
            var (lo, step) = NiceAxis(min, max, MinAxisStep);
            for (var i = 0; i < 5; i++)
            {
                Ticks[i] = lo + i * step;
            }

            while (_yLabels.Count < 5)
            {
                var l = NewLabel("finance-chart__y-label");
                _yLabels.Add(l);
                Add(l);
            }

            for (var i = 0; i < 5; i++)
            {
                _yLabels[i].text = FormatTick(Ticks[i]);
                _yLabels[i].userData = i;
            }

            PositionLabels();
        }

        protected void SetMonthLabels()
        {
            if (_xLabels.Count == 0)
            {
                for (var i = 0; i < 12; i++)
                {
                    var l = NewLabel("finance-chart__x-label");
                    l.text = FinanceFormat.MonthInitials[i];
                    _xLabels.Add(l);
                    Add(l);
                }
            }

            PositionLabels();
        }

        /// <summary>y (pixels from the chart's top) of <paramref name="value"/> on the current axis.</summary>
        protected float YOf(long value)
        {
            var span = (float)(Ticks[4] - Ticks[0]);
            var f = span <= 0f ? 0f : (value - Ticks[0]) / span;
            return TopMargin + PlotHeight * (1f - f);
        }

        protected abstract float XOfMonthLabel(int month);

        /// <summary>The text of a y-axis tick: short Taler by default.</summary>
        protected virtual string FormatTick(long value) => FinanceFormat.ShortTaler(value);

        /// <summary>The smallest y-axis step (a power of ten): 100 for money.</summary>
        protected virtual long MinAxisStep => 100;

        /// <summary>Places labels a derived chart owns (called with the axis labels before every draw).</summary>
        protected virtual void PositionOwnLabels()
        {
        }

        protected void PositionLabels()
        {
            PositionOwnLabels();
            for (var i = 0; i < _yLabels.Count; i++)
            {
                var l = _yLabels[i];
                l.style.position = Position.Absolute;
                l.style.left = 0;
                l.style.width = LeftMargin - 6f;
                l.style.top = YOf(Ticks[i]) - 9f;
            }

            for (var i = 0; i < _xLabels.Count; i++)
            {
                var l = _xLabels[i];
                l.style.position = Position.Absolute;
                l.style.width = 24f;
                l.style.left = XOfMonthLabel(i) - 12f;
                l.style.top = EffectiveHeight - BottomMargin + 3f;
            }
        }

        protected abstract void DrawContent(Painter2D p);

        protected void RaiseSelection(string caption)
        {
            CaptionText = caption;
            SelectionChanged?.Invoke(caption);
            MarkDirtyRepaint();
        }

        protected void DrawGrid(Painter2D p)
        {
            var color = resolvedStyle.color;
            for (var i = 0; i < 5; i++)
            {
                var y = YOf(Ticks[i]);
                var zero = Ticks[i] == 0;
                p.strokeColor = new Color(color.r, color.g, color.b, zero ? 0.95f : 0.2f);
                p.lineWidth = zero ? 2f : 1f;
                p.BeginPath();
                p.MoveTo(new Vector2(LeftMargin, y));
                p.LineTo(new Vector2(LeftMargin + PlotWidth, y));
                p.Stroke();
            }
        }

        private void Draw(MeshGenerationContext ctx)
        {
            PositionLabels();
            DrawGrid(ctx.painter2D);
            DrawContent(ctx.painter2D);
        }

        private Label NewLabel(string cls)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            l.AddToClassList("label");
            l.AddToClassList(cls);
            return l;
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            Focus();
            SelectAtX(evt.localPosition.x);
            evt.StopPropagation();
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.LeftArrow)
            {
                MoveSelection(-1);
                evt.StopPropagation();
            }
            else if (evt.keyCode == KeyCode.RightArrow)
            {
                MoveSelection(1);
                evt.StopPropagation();
            }
        }
    }

    /// <summary>The closing balance per day of the season year so far, with today's balance as the last point.</summary>
    public sealed class BalanceChart : FinanceChart
    {
        public const int DaysInSeason = 365;

        private readonly List<(int Day, long Value)> _points = new List<(int, long)>();
        private DateTime _seasonStart;

        public BalanceChart() => name = "finance-balance-chart";

        /// <summary>The recorded points (day of the season year, balance), oldest first; today's balance is last.</summary>
        public IReadOnlyList<(int Day, long Value)> Points => _points;

        /// <summary>The selected day of the season year, or -1.</summary>
        public int SelectedDay { get; private set; } = -1;

        public override float ColumnWidth => PlotWidth / Mathf.Max(1, Mathf.FloorToInt(PlotWidth / TapColumn));

        public void SetData(long[] closing, int todayIndex, long currentBalance, DateTime seasonStart)
        {
            _seasonStart = seasonStart;
            _points.Clear();
            for (var i = 0; i < todayIndex && i < closing.Length; i++)
            {
                if (closing[i] != FinanceRecords.NoBalance)
                {
                    _points.Add((i, closing[i]));
                }
            }

            _points.Add((todayIndex, currentBalance));
            long min = 0, max = 0;
            foreach (var (_, v) in _points)
            {
                min = Math.Min(min, v);
                max = Math.Max(max, v);
            }

            SetAxis(min, max);
            SetMonthLabels();
            var still = SelectedDay >= 0 && _points.Exists(p => p.Day == SelectedDay);
            if (!still)
            {
                SelectedDay = -1;
                CaptionText = string.Empty;
            }
            else
            {
                CaptionText = CaptionOf(SelectedDay);
            }

            MarkDirtyRepaint();
        }

        public override void SelectAtX(float x)
        {
            if (_points.Count == 0)
            {
                return;
            }

            var col = ColumnWidth;
            var column = Mathf.Clamp(Mathf.FloorToInt((x - LeftMargin) / col), 0, Mathf.Max(0, Mathf.FloorToInt(PlotWidth / col + 0.001f) - 1));
            var from = LeftMargin + column * col;
            var to = from + col;
            var best = -1;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < _points.Count; i++)
            {
                var px = XOfDay(_points[i].Day);
                if (px >= from && px < to + (column == Mathf.FloorToInt(PlotWidth / col + 0.001f) - 1 ? 1f : 0f))
                {
                    var d = Mathf.Abs(px - x);
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        best = i;
                    }
                }
            }

            if (best < 0)
            {
                var centre = (from + to) * 0.5f;
                for (var i = 0; i < _points.Count; i++)
                {
                    var d = Mathf.Abs(XOfDay(_points[i].Day) - centre);
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        best = i;
                    }
                }
            }

            Select(_points[best].Day);
        }

        public override void MoveSelection(int delta)
        {
            if (_points.Count == 0)
            {
                return;
            }

            var index = _points.FindIndex(p => p.Day == SelectedDay);
            index = index < 0 ? _points.Count - 1 : Mathf.Clamp(index + delta, 0, _points.Count - 1);
            Select(_points[index].Day);
        }

        /// <summary>Selects a day that has a point.</summary>
        public void Select(int day)
        {
            if (!_points.Exists(p => p.Day == day))
            {
                return;
            }

            SelectedDay = day;
            RaiseSelection(CaptionOf(day));
        }

        public float XOfDay(int day) => LeftMargin + PlotWidth * Mathf.Clamp01(day / (float)DaysInSeason);

        protected override float XOfMonthLabel(int month) => LeftMargin + PlotWidth * ((month + 0.5f) / 12f);

        private string CaptionOf(int day) =>
            FinanceFormat.BalanceCaption(_seasonStart.AddDays(day), _points.Find(p => p.Day == day).Value);

        protected override void DrawContent(Painter2D p)
        {
            if (_points.Count == 0)
            {
                return;
            }

            var color = resolvedStyle.color;
            p.strokeColor = color;
            p.lineWidth = 2f;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            for (var i = 0; i < _points.Count; i++)
            {
                var pt = new Vector2(XOfDay(_points[i].Day), YOf(_points[i].Value));
                if (i == 0)
                {
                    p.MoveTo(pt);
                }
                else
                {
                    p.LineTo(pt);
                }
            }

            p.Stroke();
            var last = _points[_points.Count - 1];
            DrawDot(p, XOfDay(last.Day), YOf(last.Value), 3f, color);
            if (SelectedDay >= 0)
            {
                var s = _points.Find(q => q.Day == SelectedDay);
                var x = XOfDay(s.Day);
                p.strokeColor = new Color(color.r, color.g, color.b, 0.5f);
                p.lineWidth = 1f;
                p.BeginPath();
                p.MoveTo(new Vector2(x, TopMargin));
                p.LineTo(new Vector2(x, TopMargin + PlotHeight));
                p.Stroke();
                DrawDot(p, x, YOf(s.Value), 5f, color);
            }
        }

        private static void DrawDot(Painter2D p, float x, float y, float r, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.Arc(new Vector2(x, y), r, 0f, 360f);
            p.Fill();
        }
    }

    /// <summary>The result (income minus expenses) of each month of the season year, November first; losses hang below the zero line, hatched.</summary>
    public sealed class ResultChart : FinanceChart
    {
        public static readonly Color ProfitColor = new Color(0.22f, 0.55f, 0.36f, 1f);
        public static readonly Color LossColor = new Color(0.75f, 0.27f, 0.22f, 1f);

        private readonly long[] _results = new long[12];
        private int _lastMonth = -1;

        public ResultChart() => name = "finance-result-chart";

        /// <summary>The month results, November first.</summary>
        public IReadOnlyList<long> Results => _results;

        /// <summary>The last month with a bar (the current month), or -1.</summary>
        public int LastMonth => _lastMonth;

        /// <summary>The selected month (0 = November), or -1.</summary>
        public int SelectedMonth { get; private set; } = -1;

        public override float ColumnWidth => PlotWidth / 12f;

        public void SetData(long[] results, int lastMonth)
        {
            Array.Copy(results, _results, 12);
            _lastMonth = lastMonth;
            long min = 0, max = 0;
            for (var i = 0; i <= lastMonth && i < 12; i++)
            {
                min = Math.Min(min, _results[i]);
                max = Math.Max(max, _results[i]);
            }

            SetAxis(min, max);
            SetMonthLabels();
            if (SelectedMonth > lastMonth)
            {
                SelectedMonth = -1;
                CaptionText = string.Empty;
            }
            else if (SelectedMonth >= 0)
            {
                CaptionText = FinanceFormat.MonthCaption(SelectedMonth, _results[SelectedMonth]);
            }

            MarkDirtyRepaint();
        }

        public override void SelectAtX(float x)
        {
            var month = Mathf.FloorToInt((x - LeftMargin) / ColumnWidth);
            if (month >= 0 && month <= _lastMonth && month < 12)
            {
                Select(month);
            }
        }

        public override void MoveSelection(int delta)
        {
            if (_lastMonth < 0)
            {
                return;
            }

            Select(SelectedMonth < 0 ? _lastMonth : Mathf.Clamp(SelectedMonth + delta, 0, _lastMonth));
        }

        /// <summary>Selects a month that has a bar.</summary>
        public void Select(int month)
        {
            if (month < 0 || month > _lastMonth || month >= 12)
            {
                return;
            }

            SelectedMonth = month;
            RaiseSelection(FinanceFormat.MonthCaption(month, _results[month]));
        }

        protected override float XOfMonthLabel(int month) => LeftMargin + ColumnWidth * (month + 0.5f);

        protected override void DrawContent(Painter2D p)
        {
            var zeroY = YOf(0);
            for (var i = 0; i <= _lastMonth && i < 12; i++)
            {
                var value = _results[i];
                if (value == 0)
                {
                    continue;
                }

                var x0 = LeftMargin + ColumnWidth * i + ColumnWidth * 0.2f;
                var x1 = LeftMargin + ColumnWidth * (i + 1) - ColumnWidth * 0.2f;
                var y = YOf(value);
                var top = Mathf.Min(y, zeroY);
                var bottom = Mathf.Max(y, zeroY);
                if (value > 0)
                {
                    p.fillColor = ProfitColor;
                    p.BeginPath();
                    Rect(p, x0, top, x1, bottom);
                    p.Fill();
                }
                else
                {
                    DrawLossBar(p, x0, top, x1, bottom);
                }

                if (i == SelectedMonth)
                {
                    p.strokeColor = resolvedStyle.color;
                    p.lineWidth = 2f;
                    p.BeginPath();
                    Rect(p, x0 - 2f, top - 2f, x1 + 2f, bottom + 2f);
                    p.Stroke();
                }
            }
        }

        private void DrawLossBar(Painter2D p, float x0, float y0, float x1, float y1)
        {
            p.strokeColor = LossColor;
            p.lineWidth = 2f;
            p.BeginPath();
            Rect(p, x0, y0, x1, y1);
            p.Stroke();
            // The hatching: 45-degree lines, so a loss is recognisable without colour.
            var w = x1 - x0;
            var h = y1 - y0;
            p.lineWidth = 1.5f;
            p.BeginPath();
            for (var d = -h; d < w; d += 7f)
            {
                var t0 = Mathf.Max(0f, -d / h);
                var t1 = Mathf.Min(1f, (w - d) / h);
                if (t1 <= t0)
                {
                    continue;
                }

                p.MoveTo(new Vector2(x0 + d + h * t0, y0 + h * t0));
                p.LineTo(new Vector2(x0 + d + h * t1, y0 + h * t1));
            }

            p.Stroke();
        }

        private static void Rect(Painter2D p, float x0, float y0, float x1, float y1)
        {
            p.MoveTo(new Vector2(x0, y0));
            p.LineTo(new Vector2(x1, y0));
            p.LineTo(new Vector2(x1, y1));
            p.LineTo(new Vector2(x0, y1));
            p.ClosePath();
        }
    }
}
