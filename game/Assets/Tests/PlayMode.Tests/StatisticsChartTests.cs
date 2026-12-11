using System;
using System.Collections.Generic;
using Mogul.UI.Charts;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Statistics panel's chart elements in Mogul.UI.Charts (game-play-statistics-panel task 4.1).</summary>
    public sealed class StatisticsChartTests
    {
        private static readonly Color Stay = new Color(0.2f, 0.4f, 0.7f);
        private static readonly Color DayColour = new Color(0.8f, 0.5f, 0.2f);

        private static SeriesChart Arrivals(int days, out List<DateTime> dates, bool noHistory = false)
        {
            dates = new List<DateTime>();
            var stay = new double[days];
            var day = new double[days];
            for (var i = 0; i < days; i++)
            {
                dates.Add(new DateTime(2026, 11, 1).AddDays(i));
                stay[i] = 100 + i;
                day[i] = 50 + i;
            }

            var chart = new SeriesChart("arrivals", SeriesChartKind.StackedBars);
            var d = dates;
            chart.SetData(dates, new[] { new ChartSeries("Stay guests", stay, Stay, patterned: true), new ChartSeries("Day visitors", day, DayColour) },
                i => StatisticsFormat.ArrivalsCaption(d[i], (int)stay[i], (int)day[i]), noHistory);
            return chart;
        }

        [Test]
        public void TapABar_ShowsTheDate_AndTheTotalStayAndDayArrivals()
        {
            var chart = Arrivals(75, out var dates);
            Assert.AreEqual(new DateTime(2027, 1, 14), dates[74]);
            Assert.GreaterOrEqual(chart.ColumnWidth, FinanceChart.TapColumn);
            chart.SelectAtX(chart.XOfPoint(74));
            Assert.AreEqual(74, chart.SelectedIndex);
            Assert.AreEqual("Thu 14 Jan · 298 arrivals (174 stay, 124 day)", chart.CaptionText);
            Assert.IsTrue(chart.CaptionText.StartsWith("Thu 14 Jan"));
            Assert.Greater(chart.XLabelTexts.Count, 1, "month initials");
            Assert.GreaterOrEqual(chart.YLabelTexts.Count, 4);
            Assert.IsTrue(chart.Series[0].Patterned, "stay and day differ by pattern as well as colour");
            Assert.AreEqual(DisplayStyle.Flex, chart.Legend.style.display.value);
        }

        [Test]
        public void ThisWeek_LabelsDayNumbers_AndEveryColumnIs44Wide()
        {
            var chart = Arrivals(7, out _);
            CollectionAssert.AreEqual(new[] { "1", "2", "3", "4", "5", "6", "7" }, chart.XLabelTexts);
            Assert.GreaterOrEqual(chart.ColumnWidth, FinanceChart.TapColumn);
            chart.SelectAtX(chart.XOfPoint(2) + chart.ColumnWidth * 0.4f);
            Assert.AreEqual(2, chart.SelectedIndex, "anywhere in the column selects its point");
        }

        [Test]
        public void HoverDoesNothing_ButLeftAndRightMoveTheSelection()
        {
            var chart = Arrivals(7, out _);
            using (var move = PointerMoveEvent.GetPooled())
            {
                chart.SendEvent(move);
            }

            Assert.AreEqual(string.Empty, chart.CaptionText, "hover shows no caption");
            Assert.AreEqual(-1, chart.SelectedIndex, "and selects nothing");
            Assert.IsTrue(chart.focusable);
            chart.MoveSelection(-1);
            Assert.AreEqual(6, chart.SelectedIndex, "the first move starts at the last point");
            chart.MoveSelection(-1);
            Assert.AreEqual(5, chart.SelectedIndex);
            chart.MoveSelection(5);
            Assert.AreEqual(6, chart.SelectedIndex);
        }

        [Test]
        public void FirstDayOfANewGame_ShowsTheNoHistoryMessage_AndTodaySoFar()
        {
            var chart = Arrivals(1, out _, noHistory: true);
            Assert.IsTrue(chart.ShowsNoHistory);
            Assert.AreEqual(SeriesChart.NoHistoryText, chart.NoHistoryMessage);
            Assert.AreEqual(1, chart.PointCount, "today so far");
            var empty = Arrivals(5, out _);
            Assert.IsFalse(empty.ShowsNoHistory);
        }

        [Test]
        public void Lines_DifferByStyle_AndKeepTheSelectionOverNewData()
        {
            var chart = new SeriesChart("satisfaction", SeriesChartKind.Lines);
            var dates = new List<DateTime> { new DateTime(2027, 1, 13), new DateTime(2027, 1, 14) };
            chart.SetData(dates, new[]
            {
                new ChartSeries("Reputation", new[] { 50.0, 52.0 }, Stay),
                new ChartSeries("Resort value", new[] { 40.0, 41.0 }, DayColour, dashed: true),
            }, i => "p" + i, false);
            Assert.IsTrue(chart.Series[1].Dashed);
            Assert.AreEqual(2, chart.Legend.childCount);
            chart.Select(0);
            dates.Add(new DateTime(2027, 1, 15));
            chart.SetData(dates, new[] { new ChartSeries("Reputation", new[] { 50.0, 52.0, 53.0 }, Stay) }, i => "p" + i, false);
            Assert.AreEqual(0, chart.SelectedIndex);
            Assert.AreEqual("p0", chart.CaptionText);
        }
    }
}
