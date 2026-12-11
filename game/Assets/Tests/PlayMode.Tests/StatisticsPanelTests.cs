using System;
using System.Collections;
using System.Collections.Generic;
using Mogul.Simulation.Session;
using Mogul.Simulation.Statistics;
using Mogul.Simulation.Viewing;
using Mogul.UI.Charts;
using Mogul.UI.Hud;
using Mogul.UI.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Statistics entry and panel (statistics-panel spec; game-play-statistics-panel tasks 5.1 to 5.5).</summary>
    public sealed class StatisticsPanelTests : HudFixture
    {
        private static ResortMenuController Menu => GameUi.ResortMenu;

        private static StatisticsPanel Panel => GameUi.Statistics;

        private static GameSession Session => GameUi.Game;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        private IEnumerator NewStatisticsGame(int lifts = 0, int width = 1920, int height = 1080)
        {
            yield return NewGame();
            UseClearedScreenSize(width, height);
            if (lifts > 0)
            {
                Assert.AreEqual(lifts, SaveFixture.BuildTowLifts(lifts));
            }

            yield return Frames(3);
        }

        /// <summary>The day <see cref="Seed"/> moves the game to: mid-season, so the seeded days stay in one season year.</summary>
        private static readonly DateTime SeedToday = new DateTime(2027, 1, 15);

        /// <summary>Moves the game to 15 January 2027 and gives it <paramref name="days"/> closed days before, each filled by <paramref name="fill"/>.</summary>
        private static void Seed(int days, Action<ResortStatistics, int> fill = null)
        {
            var stats = Session.Statistics;
            Session.Calendar.Set(Mogul.Simulation.Maintenance.InspectionSystem.ToGameSeconds(SeedToday.AddHours(10)));
            var today = Session.Calendar.LocalDateTime.Date;
            stats.Restore(new DayEntry { Date = today.AddDays(-days) }, null, null);
            for (var i = 0; i < days; i++)
            {
                stats.RecordArrival(true, i % 5);
                stats.RecordArrival(false, (i + 2) % 5);
                fill?.Invoke(stats, i);
                stats.OnNight(today.AddDays(i - days), 50.0 + i, 40.0 + i);
            }
        }

        private IEnumerator OpenFromTheMenu(bool touch)
        {
            Click(Menu.Pill, touch);
            yield return Settle();
            Assert.IsTrue(Menu.IsOpen, "the menu opened");
            Click(Menu.EntryButton(StatisticsPanel.EntryId), touch);
            yield return Settle();
        }

        [UnityTest]
        public IEnumerator OpenThePanel_ClosesTheMenu_OnVisitorsWithThisSeason([Values(false, true)] bool touch)
        {
            yield return NewStatisticsGame();
            Click(Menu.Pill, touch);
            yield return Settle();
            Assert.GreaterOrEqual(Menu.EntryButton(StatisticsPanel.EntryId).worldBound.height, 44f);
            Click(Menu.EntryButton(StatisticsPanel.EntryId), touch);
            yield return Settle();
            Assert.IsFalse(Menu.IsOpen);
            Assert.IsTrue(Panel.IsOpen);
            Assert.AreEqual(StatisticsTab.Visitors, Panel.SelectedTab);
            Assert.AreEqual(StatRange.ThisSeason, Panel.SelectedRange);
            Assert.IsTrue(Panel.Tab(StatisticsTab.Visitors).ClassListContains(StatisticsPanel.TabSelectedClass));
            Assert.IsTrue(Panel.RangeButton(StatRange.ThisSeason).ClassListContains(StatisticsPanel.TabSelectedClass));
            foreach (StatisticsTab tab in Enum.GetValues(typeof(StatisticsTab)))
            {
                Assert.GreaterOrEqual(Panel.Tab(tab).worldBound.height, 44f);
                Assert.GreaterOrEqual(Panel.Tab(tab).worldBound.width, 44f);
            }

            foreach (StatRange range in Enum.GetValues(typeof(StatRange)))
            {
                Assert.GreaterOrEqual(Panel.RangeButton(range).worldBound.height, 44f);
                Assert.GreaterOrEqual(Panel.RangeButton(range).worldBound.width, 44f);
            }
        }

        [UnityTest]
        public IEnumerator Hover_DoesNotOpenThePanel()
        {
            yield return NewStatisticsGame();
            Click(Menu.Pill, false);
            yield return Settle();
            var entry = Menu.EntryButton(StatisticsPanel.EntryId);
            var move = new Event { type = EventType.MouseMove, mousePosition = entry.worldBound.center }; // a pooled event without a source has no pointer
            Send(PointerMoveEvent.GetPooled(move), entry);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen);
        }

        [UnityTest]
        public IEnumerator SwitchRange_ThisWeekThenLifts_BothShowTheLast7Days()
        {
            yield return NewStatisticsGame(1);
            Seed(20);
            yield return OpenFromTheMenu(true);
            Click(Panel.RangeButton(StatRange.ThisWeek), touch: true);
            yield return Frames(2);
            var week = Session.Statistics.Range(StatRange.ThisWeek);
            Assert.AreEqual(StatRange.ThisWeek, Panel.SelectedRange);
            Assert.AreEqual(week.Count, Panel.ArrivalsChart.PointCount);
            Assert.LessOrEqual(Panel.ArrivalsChart.PointCount, 7);
            Assert.AreEqual(Session.Statistics.Today.Date, Panel.ArrivalsChart.Dates[Panel.ArrivalsChart.PointCount - 1], "today so far is the last point");
            Assert.IsTrue(Panel.RangeButton(StatRange.ThisWeek).ClassListContains(StatisticsPanel.TabSelectedClass));
            Assert.IsFalse(Panel.RangeButton(StatRange.ThisSeason).ClassListContains(StatisticsPanel.TabSelectedClass));

            Click(Panel.Tab(StatisticsTab.Lifts), touch: true);
            yield return Frames(2);
            Assert.AreEqual(StatisticsTab.Lifts, Panel.SelectedTab);
            Assert.AreEqual(StatRange.ThisWeek, Panel.SelectedRange, "the range applies to every tab");
            Assert.AreEqual(week.Count, Panel.RidesChart.PointCount);
            Assert.AreEqual(DisplayStyle.None, Panel.Section(StatisticsTab.Visitors).style.display.value);
        }

        [UnityTest]
        public IEnumerator Close_ByTheButton_ATapOutside_AndEscape()
        {
            yield return NewStatisticsGame();
            yield return OpenFromTheMenu(true);
            Assert.GreaterOrEqual(Panel.CloseButton.worldBound.width, 44f);
            Click(Panel.CloseButton, touch: true);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "Close button");

            yield return OpenFromTheMenu(false);
            Assert.IsTrue(Panel.IsOpen);
            Click(Panel.Container, touch: true);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "tap outside");

            yield return OpenFromTheMenu(false);
            Assert.IsTrue(Panel.IsOpen);
            Send(NavigationCancelEvent.GetPooled(), Panel.Panel);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "Escape");
        }

        // --- Visitors and Satisfaction (task 5.2) --------------------------------------------------------------

        [UnityTest]
        public IEnumerator SeasonSoFar_OneBarPerDayToToday_AndSkillSharesAddUpTo100()
        {
            yield return NewStatisticsGame();
            Seed(75);
            yield return OpenFromTheMenu(false);
            var stats = Session.Statistics;
            Assert.AreEqual(stats.Days.Count + 1, Panel.ArrivalsChart.PointCount, "one bar per closed day of the season year plus today");
            for (var i = 1; i < Panel.ArrivalsChart.PointCount; i++)
            {
                Assert.AreEqual(Panel.ArrivalsChart.Dates[i - 1].AddDays(1), Panel.ArrivalsChart.Dates[i]);
            }

            Assert.AreEqual(new DateTime(2026, 11, 1), Panel.ArrivalsChart.Dates[0], "from 1 November");
            Assert.AreEqual(SeedToday, Panel.ArrivalsChart.Dates[Panel.ArrivalsChart.PointCount - 1], "to today");
            Assert.IsTrue(Panel.ArrivalsChart.Series[0].Patterned, "stay guests and day visitors differ by pattern");
            Assert.AreEqual(Panel.ArrivalsChart.PointCount, Panel.PeakChart.PointCount);
            var shares = 0.0;
            foreach (var s in Panel.SkillShares)
            {
                shares += s;
            }

            Assert.AreEqual(1.0, shares, 1e-9);
            var percents = 0;
            foreach (var text in Panel.SkillTexts)
            {
                var at = text.IndexOf(" %", StringComparison.Ordinal);
                Assert.Greater(at, 0, text);
                var start = text.LastIndexOf(' ', at - 1) + 1;
                percents += int.Parse(text.Substring(start, at - start));
            }

            Assert.AreEqual(100, percents, "the shown shares add up to 100 %");
        }

        [UnityTest]
        public IEnumerator ComplaintsListed_HighestCountFirst()
        {
            yield return NewStatisticsGame(2);
            var dorfbahn = Session.Lifts.TowLifts[0].Id;
            var gipfellift = Session.Lifts.TowLifts[1].Id;
            Seed(3, (s, i) =>
            {
                s.Complain(ComplaintKind.LongWait, StatPlace.Lift(dorfbahn), 14);
                s.Complain(ComplaintKind.LiftStopped, StatPlace.Lift(gipfellift), 4);
            });
            yield return OpenFromTheMenu(true);
            Click(Panel.RangeButton(StatRange.ThisWeek), touch: true);
            Click(Panel.Tab(StatisticsTab.Satisfaction), touch: true);
            yield return Frames(2);
            var texts = Panel.ComplaintTexts;
            Assert.AreEqual(2, texts.Count);
            var query = new Mogul.Simulation.Structures.StructureFactsQuery(Session);
            var first = query.For(new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Lift, dorfbahn)).Name;
            var second = query.For(new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Lift, gipfellift)).Name;
            Assert.AreEqual("Waited over 15 min at " + first + " — 42", texts[0]);
            Assert.AreEqual("Stuck when " + second + " stopped — 12", texts[1]);
        }

        [UnityTest]
        public IEnumerator NoComplaints_AreSaidInWords()
        {
            yield return NewStatisticsGame();
            yield return OpenFromTheMenu(false);
            Panel.SelectTab(StatisticsTab.Satisfaction);
            yield return Frames(1);
            CollectionAssert.AreEqual(new[] { StatisticsPanel.NoComplaintsText }, Panel.ComplaintTexts);
        }

        [UnityTest]
        public IEnumerator NoRatings_NoDayRatingLine_AndNoZeroLine()
        {
            yield return NewStatisticsGame();
            Seed(5);
            yield return OpenFromTheMenu(false);
            Panel.SelectTab(StatisticsTab.Satisfaction);
            yield return Frames(2);
            Assert.IsFalse(Panel.ShowsRatingLine);
            Assert.AreEqual(0, Panel.RatingChart.Series.Count, "no zero line pretending to be one");
            Assert.AreEqual(DisplayStyle.Flex, Panel.RatingNote.style.display.value);
            Assert.AreEqual(2, Panel.SatisfactionChart.Series.Count, "reputation and resort value");
            Assert.IsTrue(Panel.SatisfactionChart.Series[1].Dashed, "told apart by line style");

            Session.Statistics.RecordDayRating(80);
            Panel.Refresh();
            Assert.IsTrue(Panel.ShowsRatingLine, "with a rating the line shows");
        }


        // --- Lifts and Slopes (task 5.3) -----------------------------------------------------------------------

        [UnityTest]
        public IEnumerator RankedByUse_TheBusiestLiftFirst()
        {
            yield return NewStatisticsGame(2);
            var dorfbahn = Session.Lifts.TowLifts[0].Id;
            var gipfellift = Session.Lifts.TowLifts[1].Id;
            Seed(3, (s, i) =>
            {
                for (var r = 0; r < 300; r++)
                {
                    s.RecordRide(dorfbahn);
                    s.RecordBoarding(dorfbahn, 90);
                }

                for (var r = 0; r < 100; r++)
                {
                    s.RecordRide(gipfellift);
                }

                s.CountLiftMinutes(dorfbahn, 480, true);
            });
            yield return OpenFromTheMenu(false);
            Click(Panel.Tab(StatisticsTab.Lifts), touch: false);
            yield return Frames(2);
            Assert.AreEqual(LiftColumn.Rides, Panel.LiftSort);
            Assert.AreEqual(2, Panel.LiftRows.Count);
            Assert.AreEqual(dorfbahn, Panel.LiftRows[0].Id);
            Assert.AreEqual(900, Panel.LiftRows[0].Rides);
            Assert.AreEqual(1.5, Panel.LiftRows[0].AverageWaitMinutes.Value, 1e-9);
            Assert.AreEqual(1.0, Panel.LiftRows[0].Uptime.Value, 1e-9);
            Assert.AreEqual(gipfellift, Panel.LiftRows[1].Id);
            Assert.AreEqual(300, Panel.LiftRows[1].Rides);
            Assert.IsNull(Panel.LiftRows[1].Uptime, "no operating minutes: no data");
            StringAssert.EndsWith(StatisticsPanel.DescendingGlyph, Panel.LiftHeader(LiftColumn.Rides).text, "the sort is shown by a glyph");
            foreach (LiftColumn column in Enum.GetValues(typeof(LiftColumn)))
            {
                Assert.GreaterOrEqual(Panel.LiftHeader(column).worldBound.height, 44f);
                Assert.GreaterOrEqual(Panel.LiftHeader(column).worldBound.width, 44f);
            }

            Assert.GreaterOrEqual(Panel.LiftRowButtons[0].worldBound.height, 44f);
        }

        [UnityTest]
        public IEnumerator RankByComplaints_MostFirst_AndAgainLast()
        {
            yield return NewStatisticsGame(2);
            var a = Session.Lifts.TowLifts[0].Id;
            var b = Session.Lifts.TowLifts[1].Id;
            Seed(2, (s, i) =>
            {
                s.Complain(ComplaintKind.LongWait, StatPlace.Lift(a), 2);
                s.Complain(ComplaintKind.LiftStopped, StatPlace.Lift(b), 10);
                s.RecordRide(a);
            });
            yield return OpenFromTheMenu(true);
            Panel.SelectTab(StatisticsTab.Lifts);
            yield return Frames(2);
            Assert.AreEqual(a, Panel.LiftRows[0].Id, "by rides at first");
            Click(Panel.LiftHeader(LiftColumn.Complaints), touch: true);
            yield return Frames(2);
            Assert.AreEqual(b, Panel.LiftRows[0].Id, "most complaints first");
            Assert.AreEqual(20, Panel.LiftRows[0].Complaints);
            StringAssert.EndsWith(StatisticsPanel.DescendingGlyph, Panel.LiftHeader(LiftColumn.Complaints).text);
            Assert.IsFalse(Panel.LiftHeader(LiftColumn.Rides).text.EndsWith(StatisticsPanel.DescendingGlyph));
            Click(Panel.LiftHeader(LiftColumn.Complaints), touch: true);
            yield return Frames(2);
            Assert.AreEqual(b, Panel.LiftRows[Panel.LiftRows.Count - 1].Id, "tapping again puts it last");
            StringAssert.EndsWith(StatisticsPanel.AscendingGlyph, Panel.LiftHeader(LiftColumn.Complaints).text);
        }

        [UnityTest]
        public IEnumerator UnusedSlope_IsListedWith0Runs_AtTheBottom()
        {
            yield return NewStatisticsGame(1);
            var slope = SaveFixture.BuildSlopeBesideALift();
            Assert.IsNotNull(slope, "a slope beside the lift");
            Seed(2, (s, i) => s.RecordRun(slope.Id + 1_000)); // runs on a slope that no longer stands
            yield return OpenFromTheMenu(false);
            Panel.SelectTab(StatisticsTab.Slopes);
            yield return Frames(2);
            Assert.AreEqual(SlopeColumn.Runs, Panel.SlopeSort);
            Assert.AreEqual(Session.SlopeNetwork.Slopes.Count, Panel.SlopeRows.Count, "one row per existing slope only");
            var last = Panel.SlopeRows[Panel.SlopeRows.Count - 1];
            Assert.AreEqual(0, Panel.SlopeRows[Panel.SlopeRows.Count - 1].Runs);
            Assert.AreEqual(slope.Id, last.Id);
            StringAssert.Contains(Mogul.UI.Build.Terrain.SlopeEditText.ColourName(slope.Colour), last.Colour, "the colour in words");
            Assert.AreEqual(Session.Statistics.Range(StatRange.ThisSeason).Count, Panel.RunsChart.PointCount);
        }

        [UnityTest]
        public IEnumerator TapALift_ClosesThePanel_SelectsIt_AndMovesTheCamera()
        {
            yield return NewStatisticsGame(2);
            var b = Session.Lifts.TowLifts[1].Id;
            var camera = new RecordingCamera();
            var real = CameraControls.Current;
            CameraControls.Current = camera;
            try
            {
                yield return OpenFromTheMenu(false);
                Panel.SelectTab(StatisticsTab.Lifts);
                yield return Frames(2);
                Button row = null;
                foreach (var r in Panel.LiftRowButtons)
                {
                    row = r.name == "statistics-lift-row-" + b ? r : row;
                }

                Assert.IsNotNull(row);
                Click(row, touch: true);
                yield return Frames(4);
                Assert.IsFalse(Panel.IsOpen);
                Assert.IsTrue(WorldSelectionHub.Current.HasValue);
                Assert.AreEqual(new SelectionTarget(SelectionKind.Lift, b), WorldSelectionHub.Current.Value);
                Assert.IsTrue(camera.Focused.HasValue, "the camera is asked to move, as Show me does");
                var position = FinancePanel.PositionOf(Session, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Lift, b)).Value;
                Assert.Less(Unity.Mathematics.math.distance(camera.Focused.Value, position), 0.01f);
            }
            finally
            {
                CameraControls.Current = real;
            }
        }


        // --- live updates (task 5.4) ---------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator NightPassesWhileOpen_TheNewDayIsTheLastPoint_TabRangeAndSortUnchanged()
        {
            yield return NewStatisticsGame(2);
            Seed(10, (s, i) => s.RecordRide(Session.Lifts.TowLifts[0].Id));
            yield return OpenFromTheMenu(false);
            Panel.SelectRange(StatRange.ThisWeek);
            Panel.SelectTab(StatisticsTab.Lifts);
            Panel.SortLifts(LiftColumn.Complaints);
            Panel.RidesChart.Select(Panel.RidesChart.PointCount - 2);
            yield return Frames(2);
            var before = Panel.Refreshes;
            var today = Session.Statistics.Today.Date;

            Session.Statistics.OnNight(today, 60.0, 50.0); // the session closes the day the same way at the nightly update
            yield return Frames(2);

            Assert.Greater(Panel.Refreshes, before, "redrawn when the day closed");
            Assert.AreEqual(today.AddDays(1), Panel.RidesChart.Dates[Panel.RidesChart.PointCount - 1], "the new day is the last point");
            Assert.AreEqual(today, Panel.RidesChart.Dates[Panel.RidesChart.PointCount - 2]);
            Assert.AreEqual(StatisticsTab.Lifts, Panel.SelectedTab);
            Assert.AreEqual(StatRange.ThisWeek, Panel.SelectedRange);
            Assert.AreEqual(LiftColumn.Complaints, Panel.LiftSort);
            Assert.IsTrue(Panel.LiftDescending);
            Assert.GreaterOrEqual(Panel.RidesChart.SelectedIndex, 0, "the chart selection is kept");
        }

        [UnityTest]
        public IEnumerator WhileOpen_ItRedrawsOncePerGameHour_NotEveryFrame()
        {
            yield return NewStatisticsGame();
            Seed(3);
            yield return OpenFromTheMenu(false);
            var before = Panel.Refreshes;
            Panel.Tick();
            Panel.Tick();
            Assert.AreEqual(before, Panel.Refreshes, "no new game hour: no redraw");
            Session.Calendar.Set(Session.Calendar.GameSeconds + 3_600);
            Panel.Tick();
            Assert.AreEqual(before + 1, Panel.Refreshes, "a game hour passed: one redraw");
            Panel.Tick();
            Assert.AreEqual(before + 1, Panel.Refreshes);
        }


        // --- layout and input (task 5.5) -----------------------------------------------------------------------

        [UnityTest]
        public IEnumerator SmallWindow_At1280x720_AndTheLargestScale_EverythingIsReachable_ClearOfTheHud()
        {
            yield return NewStatisticsGame(2, 1280, 720);
            var scales = GameSettings.AllowedUiScales;
            App.Settings.Set(App.Settings.Current.WithUiScale(scales[scales.Count - 1]));
            yield return Frames(4);
            Seed(20, (s, i) => s.Complain(ComplaintKind.LongWait, StatPlace.Lift(Session.Lifts.TowLifts[i % 2].Id), 1 + i));
            yield return OpenFromTheMenu(true);
            yield return Frames(3);
            try
            {
                foreach (StatisticsTab tab in Enum.GetValues(typeof(StatisticsTab)))
                {
                    Click(Panel.Tab(tab), touch: true);
                    yield return Frames(3);
                    var frame = Panel.Frame.worldBound;
                    AssertInside(HudRoot.worldBound, frame, tab + ": the panel stays on screen");
                    foreach (var name in new[] { "hud-top-area", "main-menu", "build", "camera-controls-strip", "debug-stack" })
                    {
                        var e = HudRoot.Q(name);
                        if (e != null && IsShown(e) && e.worldBound.width > 0f)
                        {
                            AssertNoOverlap(frame, e.worldBound, tab + " / " + name);
                        }
                    }

                    Assert.GreaterOrEqual(Panel.Tab(tab).worldBound.height, 44f);
                    foreach (var chart in Panel.ChartsOf(tab))
                    {
                        if (IsShown(chart.parent))
                        {
                            Assert.GreaterOrEqual(chart.layout.height, FinanceChart.MinHeight - 1f, chart.name);
                        }
                    }

                    Panel.Body.scrollOffset = new Vector2(0f, 100000f);
                    yield return Frames(3);
                    var viewport = Panel.Body.contentViewport.worldBound;
                    var section = Panel.Section(tab).worldBound;
                    Assert.LessOrEqual(section.yMax, viewport.yMax + 1f, tab + ": the end of the tab can be scrolled into view");
                    Panel.Body.scrollOffset = Vector2.zero;
                    yield return Frames(1);
                }

                Assert.GreaterOrEqual(Panel.CloseButton.worldBound.width, 44f);
                Assert.GreaterOrEqual(Panel.CloseButton.worldBound.height, 44f);
            }
            finally
            {
                App.Settings.Set(App.Settings.Current.WithUiScale(100));
            }
        }

        [UnityTest]
        public IEnumerator KeyboardOnly_ChartsFocus_LeftRightSelect_AndEscapeCloses()
        {
            yield return NewStatisticsGame();
            Seed(5);
            yield return OpenFromTheMenu(false);
            var chart = Panel.ArrivalsChart;
            chart.Focus();
            Send(KeyDownEvent.GetPooled('\0', KeyCode.LeftArrow, EventModifiers.None), chart);
            yield return Frames(1);
            Assert.AreEqual(chart.PointCount - 1, chart.SelectedIndex, "the first Left selects the latest point");
            Send(KeyDownEvent.GetPooled('\0', KeyCode.LeftArrow, EventModifiers.None), chart);
            yield return Frames(1);
            Assert.AreEqual(chart.PointCount - 2, chart.SelectedIndex);
            StringAssert.Contains("arrivals", StatisticsPanel.CaptionOf(chart).text);
            Send(KeyDownEvent.GetPooled('\0', KeyCode.Escape, EventModifiers.None), chart);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen);
        }

        [UnityTest]
        public IEnumerator At3840x2160_InBothThemes_ThePanelFitsOnScreen_AndPicturesAreWritten([Values(Theme.Day, Theme.Night)] Theme theme)
        {
            yield return NewGame();
            var texture = UseClearedScreenSize(3840, 2160);
            Assert.AreEqual(2, SaveFixture.BuildTowLifts(2));
            App.Settings.Set(App.Settings.Current.WithTheme(theme));
            yield return Frames(3);
            Seed(30, (s, i) =>
            {
                s.RecordRide(Session.Lifts.TowLifts[0].Id);
                s.Complain(ComplaintKind.LiftStopped, StatPlace.Lift(Session.Lifts.TowLifts[1].Id), 3);
            });
            yield return OpenFromTheMenu(false);
            yield return Frames(3);
            try
            {
                AssertInside(HudRoot.worldBound, Panel.Frame.worldBound, "the panel stays on screen");
                Assert.GreaterOrEqual(Panel.ArrivalsChart.layout.height, FinanceChart.MinHeight - 1f);
                Capture(texture, "statistics-panel-3840x2160-" + theme);
            }
            finally
            {
                App.Settings.Set(App.Settings.Current.WithTheme(Theme.Day));
            }
        }

        /// <summary>Records the point the panel asks the camera to move to (Show me uses the same call).</summary>
        private sealed class RecordingCamera : ICameraControls
        {
            public Unity.Mathematics.float2? Focused;

            public CameraView View => default;

            public CameraView TargetView => default;

            public Unity.Mathematics.float3 FocusPosition => default;

            public Unity.Mathematics.float3 CameraPosition => default;

            public float ZoomLevel => 0f;

            public bool IgnoreLimits { get; set; }

            public void Zoom(float steps) { }

            public void Rotate(float degrees) { }

            public void Tilt(float degrees) { }

            public void ResetHeading() { }

            public void SetView(CameraView view) { }

            public void FocusOn(Unity.Mathematics.float2 point) => Focused = point;
        }
    }
}
