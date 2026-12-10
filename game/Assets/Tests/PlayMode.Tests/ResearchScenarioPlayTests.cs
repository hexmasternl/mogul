using System;
using System.Collections;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Research;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using Mogul.Tools.Lifts;
using Mogul.UI.Build;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The research integration check in the Game scene (game-play-research-panel task 7.1): a new game on 1 November
    /// 2026 with the T-bar free, Research opened from the Resort menu, Medium chosen and Triple chairlift started, then day
    /// changes to 8 December: an instalment each day, the invention at the end of 7 December, Show in build menu, and
    /// the Triple chairlift unlocked. The save-and-continue half runs through the session in ResearchScenarioTests.
    /// </summary>
    public sealed class ResearchScenarioPlayTests : HudFixture
    {
        private static TowLiftBuildTool Tool => UnityEngine.Object.FindAnyObjectByType<TowLiftBuildTool>();

        private static GameSession Game => GameUi.Game;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private static void CrossMidnight()
        {
            var day = GameCalendar.DayIndexAt(Game.Calendar.GameSeconds);
            Game.Calendar.Set((day + 1) * GameCalendar.SecondsPerDay - 1);
            for (var guard = 0; GameCalendar.DayIndexAt(Game.Calendar.GameSeconds) == day && guard < 100; guard++)
            {
                Game.Step();
            }
        }

        [UnityTest]
        public IEnumerator NewGame_ResearchTheTripleAtMedium_InventedAtTheEndOfSevenDecember()
        {
            yield return NewGame();
            Assert.AreEqual(new DateTime(2026, 11, 1), Game.Today);

            // The T-bar is a start lift; the gondolas are locked in the tow lift picker.
            Click(GameUi.BuildMenu.BuildButton);
            yield return null;
            Click(GameUi.BuildMenu.TileOf(BuildCategory.Lifts));
            yield return Frames(2);
            Assert.IsFalse(Tool.Picker.IsLocked(TowLiftCatalogue.TBar));
            Assert.IsTrue(Tool.Picker.IsLocked(Mogul.Simulation.Lifts.Gondola.GondolaLiftCatalogue.All[0]));
            Click(Tool.Picker.CancelButton);
            yield return Frames(2);

            // Research from the Resort menu: Medium, switch Triple chairlift on.
            Click(GameUi.ResortMenu.Pill, touch: true);
            yield return Settle();
            Click(GameUi.ResortMenu.EntryButton(ResearchPanel.EntryId), touch: true);
            yield return Settle();
            var panel = GameUi.Research;
            Assert.IsTrue(panel.IsOpen);
            Click(panel.BudgetButton(ResearchBudget.Medium), touch: true);
            yield return Frames(2);
            yield return ResearchPanelTests.ScrollInto(panel.SwitchOf(ResearchCatalogue.TripleChairLiftId));
            Click(panel.SwitchOf(ResearchCatalogue.TripleChairLiftId), touch: true);
            yield return Frames(2);
            Assert.IsTrue(Game.Research.IsOn(ResearchCatalogue.TripleChairLiftId), "switched on by a tap");
            Click(panel.CloseButton, touch: true);
            yield return Frames(2);

            // Day changes to 8 December.
            while (Game.Today < new DateTime(2026, 12, 8))
            {
                var ending = Game.Today;
                var before = Game.BalanceTaler;
                CrossMidnight();
                Assert.AreEqual(before - ResearchBudgetPresets.DailyInstalmentTaler(ResearchBudget.Medium, ending), Game.BalanceTaler,
                    "the instalment at the end of " + ending.ToShortDateString());
                Assert.AreEqual(ending >= new DateTime(2026, 12, 7), Game.Research.IsInvented(ResearchCatalogue.TripleChairLiftId), ending.ToShortDateString());
            }

            yield return Frames(3);
            var drawer = Hud.Drawer;
            var invented = System.Linq.Enumerable.FirstOrDefault(Hud.Notifications.Entries, e => e.Notification.Title == "Triple chairlift invented");
            Assert.IsNotNull(invented, "the invention is in the notification history");
            yield return new WaitForSecondsRealtime(0.5f); // the pill's entry animation, if this is the first notification
            Click(drawer.Pill.Handle, touch: true);
            yield return Frames(3);
            Click(UnityEngine.UIElements.UQueryExtensions.Q(drawer.List, "notification-row-" + invented.Notification.Id), touch: true);
            yield return Frames(3);
            Assert.AreEqual("Triple chairlift invented", drawer.Shown?.Title);
            Click(drawer.ActionButton, touch: true);
            yield return Frames(3);
            Assert.IsTrue(GameUi.BuildMenu.IsOpen, "Show in build menu opens the build row");

            Click(GameUi.BuildMenu.TileOf(BuildCategory.Lifts), touch: true);
            yield return Frames(2);
            Assert.IsTrue(Game.IsUnlocked(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.TripleId), "the Triple chairlift is no longer locked");
            Assert.IsFalse(Tool.Picker.IsLocked(TowLiftCatalogue.TBar));
            Click(Tool.Picker.CardOf(TowLiftCatalogue.TBar), touch: true);
            yield return Frames(2);
            Assert.AreEqual(TowLiftToolState.PlaceBase, Tool.State, "the lift picker still works");
            Tool.End();
        }
    }
}
