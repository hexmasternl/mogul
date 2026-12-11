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

        /// <summary>Gives the game <paramref name="days"/> closed days before today, each filled by <paramref name="fill"/>.</summary>
        private static void Seed(int days, Action<ResortStatistics, int> fill = null)
        {
            var stats = Session.Statistics;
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
            Send(PointerEnterEvent.GetPooled(), Menu.EntryButton(StatisticsPanel.EntryId));
            Send(PointerMoveEvent.GetPooled(), Menu.EntryButton(StatisticsPanel.EntryId));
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
