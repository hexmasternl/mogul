using System;
using System.Collections;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Structures;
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
    /// <summary>The Finances entry and panel (finance-panel spec; game-play-finance-panel tasks 5.1 to 5.4).</summary>
    public sealed class FinancePanelTests : HudFixture
    {
        private static ResortMenuController Menu => GameUi.ResortMenu;

        private static FinancePanel Panel => GameUi.Finance;

        private static Mogul.Simulation.Session.GameSession Session => GameUi.Game;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        private IEnumerator NewFinanceGame(int lifts = 0, int width = 1920, int height = 1080)
        {
            yield return NewGame();
            UseClearedScreenSize(width, height);
            if (lifts > 0)
            {
                Assert.AreEqual(lifts, SaveFixture.BuildTowLifts(lifts));
            }

            yield return Frames(3);
            Session.Finance.Clear();
        }

        private IEnumerator OpenFromTheMenu(bool touch)
        {
            Click(Menu.Pill, touch);
            yield return Settle();
            Assert.IsTrue(Menu.IsOpen, "the menu opened");
            Click(Menu.EntryButton(FinancePanel.EntryId), touch);
            yield return Settle();
        }

        [UnityTest]
        public IEnumerator Entry_44Tall_ClosesTheMenu_AndOpensThePanelOnToday([Values(false, true)] bool touch)
        {
            yield return NewFinanceGame();
            Click(Menu.Pill, touch);
            yield return Settle();
            Assert.GreaterOrEqual(Menu.EntryButton(FinancePanel.EntryId).worldBound.height, 44f);
            Click(Menu.EntryButton(FinancePanel.EntryId), touch);
            yield return Settle();
            Assert.IsFalse(Menu.IsOpen);
            Assert.IsTrue(Panel.IsOpen);
            Assert.AreEqual(FinancePeriod.Today, Panel.SelectedPeriod);
            Assert.IsTrue(Panel.Tab(FinancePeriod.Today).ClassListContains(FinancePanel.TabSelectedClass));
        }

        [UnityTest]
        public IEnumerator SwitchToSeason_MarksTheTab_AndShowsTheSeasonTotals()
        {
            yield return NewFinanceGame();
            Session.Ledger.Receive(7_000, FinanceCategory.LiftPasses);
            yield return OpenFromTheMenu(true);
            foreach (var p in new[] { FinancePeriod.Today, FinancePeriod.ThisMonth, FinancePeriod.Season })
            {
                Assert.GreaterOrEqual(Panel.Tab(p).worldBound.height, 44f);
                Assert.GreaterOrEqual(Panel.Tab(p).worldBound.width, 44f);
            }

            Session.Finance.Today.Clear();
            Click(Panel.Tab(FinancePeriod.Season), touch: true);
            yield return Frames(2);
            Assert.AreEqual(FinancePeriod.Season, Panel.SelectedPeriod);
            Assert.IsTrue(Panel.Tab(FinancePeriod.Season).ClassListContains(FinancePanel.TabSelectedClass));
            Assert.IsFalse(Panel.Tab(FinancePeriod.Today).ClassListContains(FinancePanel.TabSelectedClass));
            Assert.AreEqual("Income Tl 7,000", Panel.IncomeLabel.text);
        }

        [UnityTest]
        public IEnumerator ADayWithSales_ShowsSummary_AndOnlyTheCategoriesWithMoney()
        {
            yield return NewFinanceGame();
            Session.Ledger.Receive(12_000, FinanceCategory.LiftPasses);
            Session.Ledger.Book(3_400, FinanceCategory.RunningCosts);
            Session.Ledger.Book(460, FinanceCategory.Wages);
            yield return OpenFromTheMenu(false);
            Assert.AreEqual("Income Tl 12,000", Panel.IncomeLabel.text);
            Assert.AreEqual("Expenses Tl 3,860", Panel.ExpensesLabel.text);
            Assert.AreEqual("Profit +Tl 8,140", Panel.ResultLabel.text);
            CollectionAssert.AreEqual(new[] { FinanceCategory.LiftPasses, FinanceCategory.RunningCosts, FinanceCategory.Wages }, Panel.VisibleCategories);
            Assert.AreEqual("Tl 12,000", Panel.AmountText(FinanceCategory.LiftPasses));
            Assert.IsNull(Panel.AmountText(FinanceCategory.Rentals), "no row for Rentals");
        }

        [UnityTest]
        public IEnumerator CloseButton_TapOutside_AndEscape_CloseThePanel()
        {
            yield return NewFinanceGame();
            yield return OpenFromTheMenu(true);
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

        [UnityTest]
        public IEnumerator SalesWhileOpen_UpdateTheRowAndSummary_WithinASecond()
        {
            yield return NewFinanceGame();
            Session.Ledger.Receive(1_000, FinanceCategory.LiftPasses);
            yield return OpenFromTheMenu(false);
            Assert.AreEqual("Tl 1,000", Panel.AmountText(FinanceCategory.LiftPasses));
            Session.Ledger.Receive(500, FinanceCategory.LiftPasses);
            yield return new WaitForSecondsRealtime(1.4f);
            Assert.AreEqual("Tl 1,500", Panel.AmountText(FinanceCategory.LiftPasses));
            Assert.AreEqual("Income Tl 1,500", Panel.IncomeLabel.text);
        }

        [UnityTest]
        public IEnumerator Structures_AreSortedByProfit_AndTheSortButtonFlipsThem()
        {
            yield return NewFinanceGame(2);
            var a = new StructureRef(StructureKind.Lift, Session.Lifts.TowLifts[0].Id);
            var b = new StructureRef(StructureKind.Lift, Session.Lifts.TowLifts[1].Id);
            var hotel = new StructureRef(StructureKind.Hotel, 77);
            Session.Ledger.Receive(40_000, FinanceCategory.LiftPasses, a);
            Session.Ledger.Receive(3_000, FinanceCategory.Accommodation, hotel);
            Session.Ledger.Book(1_100, FinanceCategory.RunningCosts, hotel);
            Session.Ledger.Book(2_500, FinanceCategory.RunningCosts, b);
            yield return OpenFromTheMenu(false);
            Click(Panel.Tab(FinancePeriod.ThisMonth), touch: false);
            yield return Frames(2);
            CollectionAssert.AreEqual(new[] { a, hotel, b }, Panel.StructureOrder);
            Assert.AreEqual(FinancePanel.BestFirstText, Panel.SortButton.text);
            Assert.GreaterOrEqual(Panel.SortButton.worldBound.height, 44f);
            Assert.GreaterOrEqual(Panel.StructureRow(a).worldBound.height, 44f);
            StringAssert.Contains("shared over the lifts at the end of each day", Panel.StructuresNote.text);
            StringAssert.Contains("Loss", Panel.StructureRow(b).Q<Label>(className: "finance__structure-figures").text);

            Click(Panel.SortButton, touch: true);
            yield return Frames(2);
            CollectionAssert.AreEqual(new[] { b, hotel, a }, Panel.StructureOrder);
            Assert.AreEqual(FinancePanel.WorstFirstText, Panel.SortButton.text);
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

        [UnityTest]
        public IEnumerator TapALift_ClosesThePanel_SelectsIt_AndMovesTheCamera()
        {
            yield return NewFinanceGame(2);
            var b = new StructureRef(StructureKind.Lift, Session.Lifts.TowLifts[1].Id);
            Session.Ledger.Book(2_500, FinanceCategory.RunningCosts, b);
            var camera = new RecordingCamera();
            var real = CameraControls.Current;
            CameraControls.Current = camera;
            try
            {
                yield return OpenFromTheMenu(false);
                Click(Panel.StructureRow(b), touch: true);
                yield return Frames(4);
                Assert.IsFalse(Panel.IsOpen);
                Assert.IsTrue(WorldSelectionHub.Current.HasValue);
                Assert.AreEqual(new SelectionTarget(SelectionKind.Lift, b.Id), WorldSelectionHub.Current.Value);
                Assert.IsTrue(camera.Focused.HasValue, "the camera is asked to move");
                Assert.Less(Unity.Mathematics.math.distance(camera.Focused.Value, FinancePanel.PositionOf(Session, b).Value), 0.01f,
                    "to the middle of the lift, as Show me does");
            }
            finally
            {
                CameraControls.Current = real;
            }
        }

        [UnityTest]
        public IEnumerator At1280x720_AndTheLargestScale_EverythingIsReachable_ClearOfTheHud()
        {
            yield return NewFinanceGame(2, 1280, 720);
            var scales = GameSettings.AllowedUiScales;
            App.Settings.Set(App.Settings.Current.WithUiScale(scales[scales.Count - 1]));
            yield return Frames(4);
            Session.Ledger.Book(2_500, FinanceCategory.RunningCosts, new StructureRef(StructureKind.Lift, Session.Lifts.TowLifts[0].Id));
            yield return OpenFromTheMenu(false);
            yield return Frames(3);
            var frame = Panel.Frame.worldBound;
            AssertInside(HudRoot.worldBound, frame, "the panel stays on screen");
            foreach (var name in new[] { "hud-top-area", "main-menu", "build", "camera-controls-strip", "debug-stack" })
            {
                var e = HudRoot.Q(name);
                if (e != null && IsShown(e) && e.worldBound.width > 0f)
                {
                    AssertNoOverlap(frame, e.worldBound, name);
                }
            }

            Assert.GreaterOrEqual(Panel.CloseButton.worldBound.width, 44f);
            Assert.GreaterOrEqual(Panel.CloseButton.worldBound.height, 44f);
            Assert.GreaterOrEqual(Panel.Balance.layout.height, FinanceChart.MinHeight - 1f);
            Assert.GreaterOrEqual(Panel.Result.layout.height, FinanceChart.MinHeight - 1f);
            Panel.Body.scrollOffset = new Vector2(0f, 100000f);
            yield return Frames(3);
            var viewport = Panel.Body.contentViewport.worldBound;
            var last = Panel.Structures.worldBound;
            Assert.LessOrEqual(last.yMax, viewport.yMax + 1f, "the last row can be scrolled into view");
            App.Settings.Set(App.Settings.Current.WithUiScale(100));
        }

        [UnityTest]
        public IEnumerator At3840x2160_InBothThemes_ThePanelFitsOnScreen_AndPicturesAreWritten([Values(Theme.Day, Theme.Night)] Theme theme)
        {
            yield return NewGame();
            var texture = UseClearedScreenSize(3840, 2160);
            Assert.AreEqual(2, SaveFixture.BuildTowLifts(2));
            App.Settings.Set(App.Settings.Current.WithTheme(theme));
            yield return Frames(3);
            Session.Finance.Clear();
            Session.Ledger.Receive(40_000, FinanceCategory.LiftPasses, new StructureRef(StructureKind.Lift, Session.Lifts.TowLifts[0].Id));
            Session.Ledger.Book(2_500, FinanceCategory.RunningCosts, new StructureRef(StructureKind.Lift, Session.Lifts.TowLifts[1].Id));
            yield return OpenFromTheMenu(false);
            yield return Frames(3);
            AssertInside(HudRoot.worldBound, Panel.Frame.worldBound, "the panel stays on screen");
            Assert.GreaterOrEqual(Panel.Balance.layout.height, FinanceChart.MinHeight - 1f);
            Capture(texture, "finance-panel-3840x2160-" + theme);
            App.Settings.Set(App.Settings.Current.WithTheme(Theme.Day));
        }

        // --- the charts (no game needed) -----------------------------------------------------------------------

        [Test]
        public void NiceAxis_CoversTheRange_InFourEqualNiceIntervals()
        {
            var (lo, step) = FinanceChart.NiceAxis(-31_200, 12_000);
            Assert.LessOrEqual(lo, -31_200);
            Assert.GreaterOrEqual(lo + 4 * step, 12_000);
            Assert.AreEqual(0, lo % step, "zero is on a tick");
            var (lo2, step2) = FinanceChart.NiceAxis(0, 0);
            Assert.AreEqual(0, lo2);
            Assert.Greater(step2, 0);
        }

        [Test]
        public void ShortTaler_UsesKAndM_WithTheMinusSign()
        {
            Assert.AreEqual("Tl 1.2 M", FinanceFormat.ShortTaler(1_200_000));
            Assert.AreEqual("Tl 842.3 k", FinanceFormat.ShortTaler(842_300));
            Assert.AreEqual("−Tl 30 k", FinanceFormat.ShortTaler(-30_000));
            Assert.AreEqual("Tl 0", FinanceFormat.ShortTaler(0));
        }

        [Test]
        public void BalanceChart_MidSeason_HasOnePointPerRecordedDay_PlusToday()
        {
            var closing = new long[FinanceRecords.MaxDays];
            Array.Fill(closing, FinanceRecords.NoBalance);
            for (var d = 0; d < 75; d++)
            {
                closing[d] = 500_000 + d * 1_000;
            }

            var chart = new BalanceChart();
            chart.SetData(closing, 75, 842_300, new DateTime(2026, 11, 1));
            Assert.AreEqual(76, chart.Points.Count, "1 November to 14 January plus today");
            Assert.AreEqual(842_300, chart.Points[chart.Points.Count - 1].Value);
            Assert.GreaterOrEqual(chart.YLabelTexts.Count, 4);
            Assert.AreEqual(12, chart.XLabelCount);
            Assert.GreaterOrEqual(chart.ColumnWidth, FinanceChart.TapColumn);
            chart.SelectAtX(chart.XOfDay(74));
            Assert.AreEqual("14 Jan · Tl 574,000", chart.CaptionText);
        }

        [Test]
        public void BalanceChart_ANegativeBalance_DrawsBelowAVisibleZeroLine()
        {
            var closing = new long[FinanceRecords.MaxDays];
            Array.Fill(closing, FinanceRecords.NoBalance);
            closing[0] = 10_000;
            closing[1] = -50_000;
            var chart = new BalanceChart();
            chart.SetData(closing, 2, -20_000, new DateTime(2026, 11, 1));
            Assert.Less(chart.Ticks[0], 0);
            CollectionAssert.Contains(chart.Ticks, 0L, "the zero line is a tick");
        }

        [Test]
        public void BalanceChart_Keyboard_MovesTheSelection_AndHoverDoesNothing()
        {
            var closing = new long[FinanceRecords.MaxDays];
            Array.Fill(closing, FinanceRecords.NoBalance);
            closing[0] = 100;
            closing[1] = 200;
            var chart = new BalanceChart();
            chart.SetData(closing, 2, 300, new DateTime(2026, 11, 1));
            using (var move = PointerMoveEvent.GetPooled())
            {
                chart.SendEvent(move);
            }

            Assert.AreEqual(string.Empty, chart.CaptionText, "hover does nothing");
            chart.MoveSelection(-1);
            Assert.AreEqual("3 Nov · Tl 300", chart.CaptionText, "the first move starts at today");
            chart.MoveSelection(-1);
            Assert.AreEqual("2 Nov · Tl 200", chart.CaptionText);
            chart.MoveSelection(1);
            chart.MoveSelection(1);
            Assert.AreEqual(2, chart.SelectedDay);
        }

        [Test]
        public void ResultChart_ALossMonth_ShowsBelowZero_AndTapShowsTheCaption()
        {
            var results = new long[12];
            results[0] = -31_200;
            results[1] = 8_000;
            var chart = new ResultChart();
            chart.SetData(results, 1);
            Assert.Less(chart.Ticks[0], 0);
            Assert.GreaterOrEqual(chart.ColumnWidth, FinanceChart.TapColumn);
            chart.SelectAtX(FinanceChart.LeftMargin + chart.ColumnWidth * 0.5f);
            Assert.AreEqual("Nov · Loss −Tl 31,200", chart.CaptionText);
            chart.SelectAtX(FinanceChart.LeftMargin + chart.ColumnWidth * 1.5f);
            Assert.AreEqual("Dec · Profit +Tl 8,000", chart.CaptionText);
            chart.SelectAtX(FinanceChart.LeftMargin + chart.ColumnWidth * 5.5f);
            Assert.AreEqual("Dec · Profit +Tl 8,000", chart.CaptionText, "months to come show no bar");
            chart.MoveSelection(-1);
            Assert.AreEqual(0, chart.SelectedMonth);
        }
    }
}
