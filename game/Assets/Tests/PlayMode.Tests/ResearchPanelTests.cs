using System.Collections;
using Mogul.Simulation.Research;
using Mogul.Simulation.Session;
using Mogul.UI.Hud;
using Mogul.UI.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Research entry and panel (game-play-research-panel task 4.1, spec research-panel).</summary>
    public sealed class ResearchPanelTests : HudFixture
    {
        private const string Triple = ResearchCatalogue.TripleChairLiftId;

        private static ResortMenuController Menu => GameUi.ResortMenu;

        private static ResearchPanel Panel => GameUi.Research;

        private static GameSession Game => GameUi.Game;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        /// <summary>Scrolls the panel body to <paramref name="element"/> (taps go to what is under the pointer).</summary>
        internal static IEnumerator ScrollInto(VisualElement element)
        {
            Panel.Body.ScrollTo(element);
            yield return Frames(2);
        }

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        private static IEnumerator OpenFromTheMenu(bool touch)
        {
            Click(Menu.Pill, touch);
            yield return Settle();
            Assert.IsTrue(Menu.IsOpen, "the menu opened");
            Click(Menu.EntryButton(ResearchPanel.EntryId), touch);
            yield return Settle();
        }

        private static void StepToNextDay()
        {
            var day = Game.Calendar.Day;
            for (var guard = 0; Game.Calendar.Day == day && guard < 1_000_000; guard++)
            {
                Game.Step();
            }
        }

        [UnityTest]
        public IEnumerator Entry_AfterResortValue_44Tall_ClosesTheMenuAndOpensThePanel([Values(false, true)] bool touch)
        {
            yield return NewGame();
            var entries = Menu.Entries;
            int value = -1, research = -1;
            for (var i = 0; i < entries.Count; i++)
            {
                value = entries[i].Id == ResortValuePanel.EntryId ? i : value;
                research = entries[i].Id == ResearchPanel.EntryId ? i : research;
            }

            Assert.Greater(research, value, "Research comes after Resort value");
            Assert.AreEqual("Research", entries[research].Label);
            Assert.AreEqual(ResearchPanel.IconClass, entries[research].IconClass);
            Click(Menu.Pill, touch);
            yield return Settle();
            Assert.GreaterOrEqual(Menu.EntryButton(ResearchPanel.EntryId).worldBound.height, 44f);
            Click(Menu.EntryButton(ResearchPanel.EntryId), touch);
            yield return Settle();
            Assert.IsFalse(Menu.IsOpen, "choosing the entry closes the menu");
            Assert.IsTrue(Panel.IsOpen, "and opens the panel");
        }

        [UnityTest]
        public IEnumerator NewGame_ShowsTheTripleCard_NoneSelected_AndPausedNoBudget()
        {
            yield return NewGame();
            yield return OpenFromTheMenu(true);
            Assert.IsTrue(Panel.IsSelected(ResearchBudget.None));
            StringAssert.StartsWith("✓ None · Tl 0 / month", Panel.BudgetButton(ResearchBudget.None).text, "selected by a check mark, not colour alone");
            Assert.AreEqual("Medium · Tl 50,000 / month", Panel.BudgetButton(ResearchBudget.Medium).text);
            Assert.AreEqual("Status: Paused (no budget)", Panel.Status.text);
            var card = Panel.CardOf(Triple);
            var name = ResearchPanel.CardName(Triple);
            Assert.AreEqual("Triple chairlift", card.Q<Label>(name + "-name").text);
            Assert.AreEqual("Branch: Lifts", card.Q<Label>(name + "-branch").text);
            Assert.AreEqual("Unlocks: Triple chairlift", card.Q<Label>(name + "-unlocks").text);
            Assert.AreEqual("0 / 60 RP", card.Q<Label>(name + "-points").text);
            Assert.AreEqual("Prerequisites: none", card.Q<Label>(name + "-prerequisites").text);
            Assert.IsNotNull(Panel.ActionOf(Triple, "start"), "a Start button");
            Assert.IsNotNull(Panel.ActionOf(Triple, "queue"), "a Queue button");
        }

        [UnityTest]
        public IEnumerator ChooseHigh_SelectsIt_AndSetsTheBudget([Values(false, true)] bool touch)
        {
            yield return NewGame();
            yield return OpenFromTheMenu(touch);
            Click(Panel.BudgetButton(ResearchBudget.High), touch);
            yield return Frames(2);
            Assert.AreEqual(ResearchBudget.High, Game.Research.Budget);
            Assert.IsTrue(Panel.IsSelected(ResearchBudget.High));
            Assert.IsFalse(Panel.IsSelected(ResearchBudget.None));
            StringAssert.StartsWith("✓ High", Panel.BudgetButton(ResearchBudget.High).text);
        }

        [UnityTest]
        public IEnumerator Start_ShowsActive_Stop_AndTheEstimate_AndADayChangeUpdatesTheOpenPanel()
        {
            yield return NewGame();
            yield return OpenFromTheMenu(false);
            Click(Panel.BudgetButton(ResearchBudget.Medium));
            yield return Frames(2); // the cards are rebuilt and laid out again
            yield return ScrollInto(Panel.ActionOf(Triple, "start")); // the cards sit below the research tree (game-research-tree)
            Click(Panel.ActionOf(Triple, "start"));
            yield return Frames(2);
            var name = ResearchPanel.CardName(Triple);
            Assert.AreEqual(Triple, Game.Research.ActiveId);
            Assert.AreEqual("Active", Panel.CardOf(Triple).Q<Label>(name + "-tag").text);
            Assert.IsNotNull(Panel.ActionOf(Triple, "stop"));
            Assert.IsNull(Panel.ActionOf(Triple, "start"));
            Assert.AreEqual("Estimated finish: 7 December 2026", Panel.CardOf(Triple).Q<Label>(name + "-estimate").text);
            Assert.AreEqual("Status: Researching", Panel.Status.text);
            Assert.AreEqual("Spent this month: Tl 0", Panel.SpentMonth.text);
            StringAssert.Contains("Tl 1,666", Panel.Instalment.text);

            var refreshes = Panel.Refreshes;
            StepToNextDay();
            yield return Frames(2);
            Assert.Greater(Panel.Refreshes, refreshes);
            Assert.AreEqual("1.6 / 60 RP", Panel.CardOf(Triple).Q<Label>(name + "-points").text);
            Assert.AreEqual("Spent this month: Tl 1,666", Panel.SpentMonth.text);
            Assert.AreEqual("Spent this season: Tl 1,666", Panel.SpentSeason.text);

            Game.SetResearchBudget(ResearchBudget.None);
            yield return Frames(2);
            Assert.AreEqual(ResearchPanel.NoEstimateText, Panel.CardOf(Triple).Q<Label>(name + "-estimate").text);
        }

        [UnityTest]
        public IEnumerator ShortOfMoney_StatusReadsPausedNotEnoughMoney()
        {
            yield return NewGame();
            Game.SetResearchBudget(ResearchBudget.Medium);
            Game.BalanceTaler = 900;
            StepToNextDay();
            yield return OpenFromTheMenu(false);
            Assert.AreEqual("Status: Paused (not enough money)", Panel.Status.text);
            Assert.AreEqual(900, Game.BalanceTaler, "nothing paid");
        }

        [UnityTest]
        public IEnumerator InventedList_IsCollapsed_AndExpandsOnTap([Values(false, true)] bool touch)
        {
            yield return NewGame();
            Game.DebugInvent(Triple);
            yield return OpenFromTheMenu(touch);
            Assert.IsNull(Panel.CardOf(Triple), "an invented project has no card");
            Assert.IsFalse(Panel.InventedExpanded);
            Assert.IsFalse(IsShown(Panel.InventedList));
            StringAssert.Contains("Invented (1)", Panel.InventedToggle.text);
            yield return ScrollInto(Panel.InventedToggle); // below the research tree and the cards (game-research-tree)
            Click(Panel.InventedToggle, touch);
            yield return Frames(2);
            Assert.IsTrue(Panel.InventedExpanded);
            Assert.AreEqual("Triple chairlift", Panel.InventedList.Q<Label>().text);
        }

        [UnityTest]
        public IEnumerator At1280x720_AndTheLargestScale_EverythingIsReachable_ClearOfTheHud_With44PxTargets()
        {
            yield return NewGame();
            UseClearedScreenSize(1280, 720);
            var scales = GameSettings.AllowedUiScales;
            App.Settings.Set(App.Settings.Current.WithUiScale(scales[scales.Count - 1]));
            yield return Frames(4);
            try
            {
                yield return AssertFits();
            }
            finally
            {
                App.Settings.Set(App.Settings.Current.WithUiScale(100));
            }
        }

        [UnityTest]
        public IEnumerator At1440x1080_ThePanelFitsBesideTheHud()
        {
            yield return NewGame();
            UseClearedScreenSize(1440, 1080);
            yield return Frames(4);
            yield return AssertFits();
        }

        private IEnumerator AssertFits()
        {
            yield return OpenFromTheMenu(false);
            yield return Frames(3);
            var frame = Panel.Frame.worldBound;
            AssertInside(HudRoot.worldBound, frame, "the panel stays on screen");
            foreach (var name in new[] { "hud-top-area", "main-menu", "build", "camera-controls-strip", "debug-stack", "notification-line" })
            {
                var e = HudRoot.Q(name);
                if (e != null && IsShown(e) && e.worldBound.width > 0f)
                {
                    AssertNoOverlap(frame, e.worldBound, name);
                }
            }

            foreach (var button in new[]
                     {
                         Panel.CloseButton, Panel.BudgetButton(ResearchBudget.None), Panel.BudgetButton(ResearchBudget.High),
                         Panel.ActionOf(Triple, "start"), Panel.ActionOf(Triple, "queue"), Panel.InventedToggle,
                     })
            {
                Assert.GreaterOrEqual(button.worldBound.width, 44f, button.name);
                Assert.GreaterOrEqual(button.worldBound.height, 44f, button.name);
            }

            Panel.Body.scrollOffset = new Vector2(0f, 100000f);
            yield return Frames(3);
            var viewport = Panel.Body.contentViewport.worldBound;
            var last = Panel.InventedToggle.worldBound;
            Assert.LessOrEqual(last.yMax, viewport.yMax + 1f, "the last control can be scrolled into view");
            Assert.GreaterOrEqual(last.yMin, viewport.yMin - 1f);
        }

        [UnityTest]
        public IEnumerator CloseButton_TapOutside_AndEscape_CloseThePanel()
        {
            yield return NewGame();
            yield return OpenFromTheMenu(true);
            Click(Panel.CloseButton, touch: true);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "Close button");

            yield return OpenFromTheMenu(false);
            Click(Panel.Container, touch: true); // the screen centre, left of the right-anchored panel
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "tap outside");

            yield return OpenFromTheMenu(false);
            Send(NavigationCancelEvent.GetPooled(), Panel.Panel);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "Escape");
        }

        /// <summary>
        /// Keyboard only: focus and Submit choose a budget and start the project, and Cancel closes. The catalogue holds
        /// one project, so queueing a second one is covered by the session commands (ResearchProjectsTests) and the
        /// focusable Queue button here.
        /// </summary>
        [UnityTest]
        public IEnumerator KeyboardOnly_ChooseABudget_Start_AndClose()
        {
            yield return NewGame();
            Menu.Pill.Focus();
            Send(NavigationSubmitEvent.GetPooled(), Menu.Pill);
            yield return Settle();
            var entry = Menu.EntryButton(ResearchPanel.EntryId);
            entry.Focus();
            Send(NavigationSubmitEvent.GetPooled(), entry);
            yield return Settle();
            Assert.IsTrue(Panel.IsOpen, "opened from the Resort menu by focus and Submit");

            var medium = Panel.BudgetButton(ResearchBudget.Medium);
            var queue = Panel.ActionOf(Triple, "queue");
            Assert.IsTrue(medium.canGrabFocus && queue.canGrabFocus && Panel.CloseButton.canGrabFocus, "every control takes focus");
            medium.Focus();
            Send(NavigationSubmitEvent.GetPooled(), medium);
            yield return Frames(2);
            Assert.AreEqual(ResearchBudget.Medium, Game.Research.Budget);
            Assert.AreSame(Panel.BudgetButton(ResearchBudget.Medium), Panel.Panel.focusController.focusedElement, "focus stays on the control after the refresh");

            var start = Panel.ActionOf(Triple, "start");
            start.Focus();
            Send(NavigationSubmitEvent.GetPooled(), start);
            yield return Frames(2);
            Assert.AreEqual(Triple, Game.Research.ActiveId);

            var stop = Panel.ActionOf(Triple, "stop");
            Assert.IsTrue(stop.canGrabFocus);
            Send(NavigationCancelEvent.GetPooled(), Panel.Panel);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen);
        }
    }
}
