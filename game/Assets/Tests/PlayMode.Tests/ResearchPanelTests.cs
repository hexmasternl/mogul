using System.Collections;
using Mogul.Simulation.Research;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using Mogul.UI.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The Research entry and panel (game-play-research-panel task 4.1; game-play-research-parallel-projects tasks 5.2 to
    /// 5.4, spec research-panel): the list of available projects with their switches.
    /// </summary>
    public sealed class ResearchPanelTests : HudFixture
    {
        private const string Triple = ResearchCatalogue.TripleChairLiftId;
        private const string Maintenance = "research.operations.lift-maintenance";
        private const string Quad = "research.lifts.quad-chair";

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
            yield return TapTheResortPill(touch);
            yield return Settle();
            Assert.IsTrue(Menu.IsOpen, "the menu opened");
            Click(Menu.EntryButton(ResearchPanel.EntryId), touch);
            yield return Settle();
        }

        /// <summary>Taps a row's switch (scrolled into view first); the rows are rebuilt afterwards.</summary>
        private static IEnumerator TapSwitch(string projectId, bool touch = true)
        {
            yield return ScrollInto(Panel.SwitchOf(projectId));
            Click(Panel.SwitchOf(projectId), touch);
            yield return Frames(2);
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
            yield return TapTheResortPill(touch);
            yield return Settle();
            Assert.GreaterOrEqual(Menu.EntryButton(ResearchPanel.EntryId).worldBound.height, 44f);
            Click(Menu.EntryButton(ResearchPanel.EntryId), touch);
            yield return Settle();
            Assert.IsFalse(Menu.IsOpen, "choosing the entry closes the menu");
            Assert.IsTrue(Panel.IsOpen, "and opens the panel");
        }

        [UnityTest]
        public IEnumerator NewGame_ListsTheTripleRow_SwitchedOff_AndNoLockedOrPlannedRows()
        {
            // research-panel "T-bar card in a new game", "Locked and planned projects are not listed".
            yield return NewGame();
            yield return OpenFromTheMenu(true);
            Assert.IsTrue(Panel.IsSelected(ResearchBudget.None));
            StringAssert.StartsWith("✓ None · Tl 0 / month", Panel.BudgetButton(ResearchBudget.None).text, "selected by a check mark, not colour alone");
            Assert.AreEqual("Status: Paused (no budget)", Panel.Status.text);
            Assert.IsNull(Panel.RowOf("research.lifts.tbar"), "no T-bar row");
            Assert.AreEqual("Triple chairlift", Panel.TextOf(Triple, "name").text);
            Assert.AreEqual("Unlocks: Triple chairlift", Panel.TextOf(Triple, "unlocks").text);
            Assert.AreEqual("0 %", Panel.TextOf(Triple, "percent").text);
            Assert.AreEqual(ResearchPanel.SwitchedOffText, Panel.TextOf(Triple, "estimate").text);
            Assert.IsFalse(Panel.SwitchOf(Triple).value);
            Assert.AreEqual("Off", Panel.SwitchOf(Triple).text, "the state is written, not shown by colour alone");
            if (ResearchCatalogue.Tree.Find(Triple).Description.Length > 0)
            {
                Assert.IsNotNull(Panel.TextOf(Triple, "description"), "a short description");
            }

            Assert.IsNull(Panel.RowOf(Quad), "the Quad chairlift is locked");
            Assert.IsNull(Panel.RowOf("research.snow.snowmaking"), "Snowmaking is Coming soon");
            Assert.AreEqual(ResearchPanel.ListOrder(Game.Research).Count, Panel.Rows.childCount);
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
        public IEnumerator SwitchTwoProjectsOn_ShowsOnAndEstimates_AndADayChangeUpdatesBoth([Values(false, true)] bool touch)
        {
            // research-panel "Switch two projects on", "Day change while open".
            yield return NewGame();
            yield return OpenFromTheMenu(touch);
            Click(Panel.BudgetButton(ResearchBudget.Medium), touch);
            yield return Frames(2);
            yield return TapSwitch(Triple, touch);
            yield return TapSwitch(Maintenance, touch);
            Assert.IsTrue(Game.Research.IsOn(Triple));
            Assert.IsTrue(Game.Research.IsOn(Maintenance));
            Assert.AreEqual("On", Panel.SwitchOf(Triple).text);
            Assert.AreEqual("On", Panel.SwitchOf(Maintenance).text);
            Assert.IsTrue(Panel.SwitchOf(Triple).value);
            StringAssert.StartsWith("Done by ", Panel.TextOf(Triple, "estimate").text);
            Assert.AreEqual("Status: Researching", Panel.Status.text);
            Assert.AreEqual("Spent this month: Tl 0", Panel.SpentMonth.text);

            var refreshes = Panel.Refreshes;
            StepToNextDay();
            yield return Frames(2);
            Assert.Greater(Panel.Refreshes, refreshes);
            Assert.AreEqual(1.666 / 2, Game.Research.PointsOf(Triple), 1e-9, "the day's points are split over both");
            Assert.AreEqual(1.666 / 2, Game.Research.PointsOf(Maintenance), 1e-9);
            Assert.AreEqual("1 %", Panel.TextOf(Triple, "percent").text, "0.833 of 60 points");
            Assert.AreEqual("Spent this month: Tl 1,666", Panel.SpentMonth.text);

            Game.SetResearchBudget(ResearchBudget.None);
            yield return Frames(2);
            Assert.AreEqual(ResearchPanel.NoEstimateText, Panel.TextOf(Triple, "estimate").text);
        }

        [UnityTest]
        public IEnumerator NothingSwitchedOn_IdleStatus_AndTheHintComesAndGoes([Values(false, true)] bool touch)
        {
            // research-panel "Nothing switched on", "Hint appears", "Hint goes" (game-play-research-parallel-projects task 5.3).
            yield return NewGame();
            Game.SetResearchBudget(ResearchBudget.Medium);
            yield return OpenFromTheMenu(touch);
            Assert.AreEqual("Status: Idle (no project)", Panel.Status.text);
            Assert.IsTrue(Panel.HintShown);
            Assert.AreEqual("No research selected: points are being saved", Panel.Hint.text);
            Assert.Less(Panel.Hint.worldBound.yMin, Panel.RowOf(Triple).worldBound.yMin, "above the list");

            yield return TapSwitch(Triple, touch);
            Assert.IsFalse(Panel.HintShown, "the hint goes once a project is switched on");
            Assert.AreEqual("Status: Researching", Panel.Status.text);

            yield return TapSwitch(Triple, touch);
            Assert.IsFalse(Game.Research.IsOn(Triple));
            Assert.IsTrue(Panel.HintShown, "the hint is back when the last project is switched off");
            Assert.AreEqual("Status: Idle (no project)", Panel.Status.text);
        }

        [UnityTest]
        public IEnumerator QuadChairlift_AppearsWhenTheTripleIsInvented()
        {
            // research-panel "Quad chairlift appears".
            yield return NewGame();
            Game.SetResearchOn(Triple, true);
            yield return OpenFromTheMenu(false);
            Assert.IsNull(Panel.RowOf(Quad));
            Game.Research.Distribute(60);
            yield return Frames(2);
            Assert.IsNull(Panel.RowOf(Triple), "the invented project leaves the list");
            StringAssert.Contains("Invented (1)", Panel.InventedToggle.text);
            Assert.IsNotNull(Panel.RowOf(Quad), "the Quad chairlift appears");
            Assert.IsFalse(Panel.SwitchOf(Quad).value);
            Assert.AreEqual("Off", Panel.SwitchOf(Quad).text);
            var order = ResearchPanel.ListOrder(Game.Research);
            Assert.AreEqual(order.FindIndex(p => p.Id == Quad), Panel.Rows.IndexOf(Panel.RowOf(Quad)), "in its catalogue position");
        }

        [UnityTest]
        public IEnumerator Progress_IsABarAndAPercentage()
        {
            // research-panel "Progress as a percentage".
            yield return NewGame();
            Game.SetResearchOn(Triple, true);
            Game.Research.Distribute(15);
            yield return OpenFromTheMenu(false);
            yield return Frames(2);
            Assert.AreEqual("25 %", Panel.TextOf(Triple, "percent").text);
            var fill = Panel.RowOf(Triple).Q(ResearchPanel.RowName(Triple) + "-bar-fill");
            var bar = Panel.RowOf(Triple).Q(ResearchPanel.RowName(Triple) + "-bar");
            Assert.AreEqual(0.25f, fill.worldBound.width / bar.worldBound.width, 0.02f, "a quarter full");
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
            Assert.IsNull(Panel.RowOf(Triple), "an invented project has no row");
            Assert.IsFalse(Panel.InventedExpanded);
            Assert.IsFalse(IsShown(Panel.InventedList));
            StringAssert.Contains("Invented (1)", Panel.InventedToggle.text);
            yield return ScrollInto(Panel.InventedToggle); // below the rows
            Click(Panel.InventedToggle, touch);
            yield return Frames(2);
            Assert.IsTrue(Panel.InventedExpanded);
            Assert.AreEqual("Triple chairlift", Panel.InventedList.Q<Label>().text);
        }

        [UnityTest]
        public IEnumerator At1280x720_AndTheLargestScale_EverythingIsReachable_ClearOfTheHud_With44PxTargets()
        {
            // research-panel "Small window" (game-play-research-parallel-projects task 5.4).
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
        public IEnumerator SwitchAndHint_AreReadable_InDayAndNight([Values(Theme.Day, Theme.Night)] Theme theme)
        {
            // game-play-research-parallel-projects task 5.4: the knob stands out from the track, and the On/Off text and
            // the hint from their backgrounds, in both themes.
            yield return NewGame();
            App.Settings.Set(App.Settings.Current.WithTheme(theme));
            try
            {
                yield return OpenFromTheMenu(false);
                Game.SetResearchOn(Maintenance, true);
                yield return Frames(3);
                foreach (var id in new[] { Triple, Maintenance })
                {
                    var toggle = Panel.SwitchOf(id);
                    var track = toggle.Q(className: Toggle.checkmarkUssClassName);
                    var knob = toggle.Q(className: "research__switch-knob");
                    var text = toggle.Q<Label>(className: Toggle.textUssClassName);
                    Assert.AreNotEqual(track.resolvedStyle.backgroundColor, knob.resolvedStyle.backgroundColor, id + " knob on the track");
                    Assert.AreNotEqual(Panel.RowOf(id).resolvedStyle.backgroundColor, text.resolvedStyle.color, id + " On/Off text");
                }

                Assert.AreEqual("On", Panel.SwitchOf(Maintenance).text);
                Assert.AreEqual("Off", Panel.SwitchOf(Triple).text);
                Game.SetResearchOn(Maintenance, false);
                yield return Frames(2);
                Assert.AreNotEqual(Panel.Hint.resolvedStyle.backgroundColor, Panel.Hint.resolvedStyle.color, "the hint text");
            }
            finally
            {
                App.Settings.Set(App.Settings.Current.WithTheme(Theme.Day));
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
            foreach (var name in new[] { "hud-top-area", "build", "camera-controls-strip", "debug-stack", "notification-line" })
            {
                var e = HudRoot.Q(name);
                if (e != null && IsShown(e) && e.worldBound.width > 0f)
                {
                    AssertNoOverlap(frame, e.worldBound, name);
                }
            }

            foreach (var control in new VisualElement[]
                     {
                         Panel.CloseButton, Panel.BudgetButton(ResearchBudget.None), Panel.BudgetButton(ResearchBudget.High),
                         Panel.SwitchOf(Triple), Panel.SwitchOf(Maintenance), Panel.InventedToggle,
                     })
            {
                Assert.GreaterOrEqual(control.worldBound.width, 44f, control.name);
                Assert.GreaterOrEqual(control.worldBound.height, 44f, control.name);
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
        /// research-panel "Keyboard only" and "Switch off by keyboard": focus and Submit choose a budget, switch two
        /// projects on and one off again, and Cancel closes.
        /// </summary>
        [UnityTest]
        public IEnumerator KeyboardOnly_ChooseABudget_SwitchTwoOn_OneOff_AndClose()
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
            Assert.IsTrue(medium.canGrabFocus && Panel.SwitchOf(Triple).canGrabFocus && Panel.CloseButton.canGrabFocus, "every control takes focus");
            medium.Focus();
            Send(NavigationSubmitEvent.GetPooled(), medium);
            yield return Frames(2);
            Assert.AreEqual(ResearchBudget.Medium, Game.Research.Budget);
            Assert.AreSame(Panel.BudgetButton(ResearchBudget.Medium), Panel.Panel.focusController.focusedElement, "focus stays on the control after the refresh");

            foreach (var id in new[] { Triple, Maintenance })
            {
                var toggle = Panel.SwitchOf(id);
                toggle.Focus();
                Send(NavigationSubmitEvent.GetPooled(), toggle);
                yield return Frames(2);
                Assert.IsTrue(Game.Research.IsOn(id), id + " switched on by Submit");
            }

            var triple = Panel.SwitchOf(Triple);
            triple.Focus();
            Send(NavigationSubmitEvent.GetPooled(), triple);
            yield return Frames(2);
            Assert.IsFalse(Game.Research.IsOn(Triple), "switched off by Submit");
            Assert.AreEqual("Off", Panel.SwitchOf(Triple).text);
            Assert.AreSame(Panel.SwitchOf(Triple), Panel.Panel.focusController.focusedElement, "focus stays on the switch after the rows are rebuilt");
            Assert.IsTrue(Game.Research.IsOn(Maintenance));

            Send(NavigationCancelEvent.GetPooled(), Panel.Panel);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen);
        }
    }
}
