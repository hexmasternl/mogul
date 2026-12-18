using System.Collections;
using System.Linq;
using Mogul.Simulation.Progression;
using Mogul.Simulation.Session;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Land entry, the level badge and the Expansion panel (game-play-area-unlocks tasks 6.1–6.3).</summary>
    public sealed class ExpansionPanelTests : HudFixture
    {
        private static ResortMenuController Menu => GameUi.ResortMenu;

        private static ExpansionPanel Panel => GameUi.Expansion;

        private static GameSession Game => GameUi.Game;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        /// <summary>Lower slopes asks only for a best day of 150 and reputation 40, so a test can meet it without building.</summary>
        private static void UseEasyOffer()
        {
            var d = AreaUnlockSettings.Default;
            var offers = d.Offers.Select(o => o.AreaId != "lower-slopes" ? o : new AreaOffer(o.AreaId, o.PriceTaler, new[]
            {
                new AreaRequirement(RequirementKind.DailySkiers, 150), new AreaRequirement(RequirementKind.Reputation, 40),
            }));
            Game.UnlockSettings = new AreaUnlockSettings(offers, d.LevelTitles);
            Game.Unlocks.Refresh();
        }

        private static void MeetEasyOffer()
        {
            Game.DailySkiers.RaiseBestTo(150);
            Game.ResortValue.Reputation.Restore(40, null);
            Game.Unlocks.Refresh();
        }

        private IEnumerator OpenFromMenu()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            yield return Frames(3);
            Click(Menu.Pill, touch: true);
            yield return Settle();
            Assert.IsTrue(Menu.IsOpen, "the menu opened");
            AssertHitTarget(Menu.EntryButton(ExpansionPanel.EntryId));
            Click(Menu.EntryButton(ExpansionPanel.EntryId), touch: true);
            yield return Settle();
        }

        private static void AssertHitTarget(VisualElement button)
        {
            Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(44f), button.name);
            Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(44f), button.name);
        }

        [UnityTest]
        public IEnumerator Land_SitsRightBelowSettings_ClosesTheMenu_AndOpensThePanel()
        {
            yield return OpenFromMenu();
            Assert.AreEqual(ResortMenuController.SettingsId, Menu.Entries[0].Id);
            Assert.AreEqual(ExpansionPanel.EntryId, Menu.Entries[1].Id);
            Assert.AreEqual("Land", Menu.Entries[1].Label);
            Assert.IsFalse(Menu.IsOpen, "choosing Land closes the menu");
            Assert.IsTrue(Panel.IsOpen, "and opens the Expansion panel");
        }

        [UnityTest]
        public IEnumerator NewGame_ShowsLowerSlopesAt750000_AndEveryButtonIsAHitTarget()
        {
            yield return OpenFromMenu();
            Assert.AreEqual("Lower slopes", Panel.AreaLabel.text);
            Assert.AreEqual("Tl 750,000", Panel.PriceLabel.text);
            StringAssert.Contains(" ha", Panel.FactsLabel.text);
            Assert.AreEqual(4, Panel.RowCount, "lifts, slopes, daily skiers, reputation");
            Assert.IsFalse(Panel.BuyButton.enabledSelf, "nothing is met in a new game");
            Assert.AreEqual("Build 2 lifts (tow, chair or detachable)", Panel.RowGoal(0).text, "goal sentence shown");
            Assert.AreEqual("Reach a reputation of 40 (out of 100)", Panel.RowGoal(3).text);
            foreach (var button in new[] { Panel.BuyButton, Panel.ShowButton, Panel.CloseButton })
            {
                AssertHitTarget(button);
            }

            for (var i = 0; i < Panel.RowCount; i++)
            {
                Assert.That(Panel.RowHeader(i).worldBound.height, Is.GreaterThanOrEqualTo(44f), "row header " + i);
                Assert.AreEqual(DisplayStyle.None, Panel.RowHintBlock(i).style.display.value, "rows start collapsed");
            }

            Panel.Close();
            Assert.IsFalse(Panel.IsOpen);
        }

        [UnityTest]
        public IEnumerator Level_IsShownOnThePillAndInTheMenu()
        {
            yield return NewGame();
            Assert.AreEqual("1", Menu.LevelBadge.text);
            Assert.AreEqual("Level 1 · Bunny hill", Menu.LevelLine.text);
            UseEasyOffer();
            MeetEasyOffer();
            Game.Ledger.Set(900_000);
            Assert.AreEqual(AreaPurchaseResult.Ok, Game.BuyNextArea("lower-slopes"));
            yield return null;
            Assert.AreEqual("2", Menu.LevelBadge.text);
            Assert.AreEqual("Level 2 · Lower mountain", Menu.LevelLine.text);
        }

        [UnityTest]
        public IEnumerator ARow_UpdatesWhileThePanelIsOpen_AndTheReadyMarkerAppears()
        {
            yield return NewGame();
            UseEasyOffer();
            Panel.Open();
            yield return null;
            Assert.AreEqual("0 / 150", Panel.RowValue(0).text);
            Assert.AreEqual(DisplayStyle.None, Menu.EntryButton(ExpansionPanel.EntryId).Q("resort-menu-ready").style.display.value);
            MeetEasyOffer();
            yield return null;
            Assert.AreEqual("150 / 150", Panel.RowValue(0).text);
            Assert.IsTrue(Panel.RowElement(0).ClassListContains(ExpansionPanel.MetClass));
            Assert.AreEqual(DisplayStyle.Flex, Menu.EntryButton(ExpansionPanel.EntryId).Q("resort-menu-ready").style.display.value);
        }

        [UnityTest]
        public IEnumerator TooLittleMoney_DisablesBuy_WithTheMissingAmount()
        {
            yield return NewGame();
            UseEasyOffer();
            MeetEasyOffer();
            Game.Ledger.Set(700_000);
            Panel.Open();
            yield return null;
            Assert.IsFalse(Panel.BuyButton.enabledSelf);
            Assert.AreEqual("Tl 50,000 missing", Panel.ReasonLabel.text);
        }

        [UnityTest]
        public IEnumerator UnmetRequirements_AreNamed_UnderBuyLand()
        {
            yield return NewGame();
            Game.DailySkiers.RaiseBestTo(40);
            Game.ResortValue.Reputation.Restore(31, null);
            Game.Unlocks.Refresh();
            Game.Ledger.Set(900_000);
            Panel.Open();
            yield return null;
            Assert.IsFalse(Panel.BuyButton.enabledSelf);
            Assert.AreEqual("Still needed: 2 more lifts, 3 more slopes, 110 more daily skiers, reputation +9", Panel.ReasonLabel.text);
            Assert.AreEqual(DisplayStyle.Flex, Panel.ReasonLabel.style.display.value);
        }

        [UnityTest]
        public IEnumerator CancelEscapeAndClose_ChargeNothing_ConfirmChargesOnce()
        {
            yield return NewGame();
            UseEasyOffer();
            MeetEasyOffer();
            Game.Ledger.Set(900_000);
            Panel.Open();
            yield return null;

            Panel.AskConfirm();
            Assert.IsTrue(Panel.IsConfirming);
            yield return Frames(3);
            Click(Panel.CancelButton, touch: true);
            yield return null;
            Assert.IsFalse(Panel.IsConfirming, "Cancel leaves the confirm step");

            Panel.AskConfirm();
            using (var e = NavigationCancelEvent.GetPooled())
            {
                e.target = Panel.Panel;
                Panel.Panel.SendEvent(e);
            }

            yield return null;
            Assert.IsFalse(Panel.IsConfirming, "Escape leaves the confirm step");
            Panel.AskConfirm();
            Panel.Close();
            Assert.AreEqual(900_000, Game.BalanceTaler, "nothing charged");
            Assert.IsFalse(Game.PlayArea.IsRevealed("lower-slopes"));

            Panel.Open();
            Panel.AskConfirm();
            Assert.AreEqual(AreaPurchaseResult.Ok, Panel.Confirm());
            Assert.AreEqual(150_000, Game.BalanceTaler);
            Assert.IsTrue(Game.PlayArea.IsRevealed("lower-slopes"));
            Assert.AreEqual(AreaPurchaseResult.NotOnOffer, Panel.Confirm(), "a second Confirm after the reveal");
            Assert.AreEqual(150_000, Game.BalanceTaler);
            Assert.AreEqual("West flank", Panel.AreaLabel.text);
        }

        [UnityTest]
        public IEnumerator Level6Badge_FitsTheHud_At1440x1080_AtTheLargestUiScale()
        {
            yield return NewGame();
            foreach (var id in Game.PlayArea.Definition.RevealOrder)
            {
                Game.PlayArea.Reveal(id);
            }

            var scales = Mogul.UI.Settings.GameSettings.AllowedUiScales;
            App.Settings.Set(App.Settings.Current.WithUiScale(scales[scales.Count - 1]));
            var texture = UseClearedScreenSize(1440, 1080);
            yield return Frames(4);
            Assert.AreEqual("6", Menu.LevelBadge.text);
            var pill = HudRoot.Q("resort-pill").worldBound;
            Assert.IsTrue(pill.Contains(Menu.LevelBadge.worldBound.center), "the badge sits inside the pill");
            foreach (var other in new[] { GameUi.Hud.MoneyPill, GameUi.Hud.TimePill, GameUi.Hud.WeatherPill, GameUi.Hud.VisitorsPill })
            {
                Assert.IsFalse(pill.Overlaps(other.worldBound), "the resort pill and " + other.name);
            }

            Object.Destroy(texture);
        }

        // ---- game-ui-expansion-requirement-help 2.2: expandable requirement help ----

        private const int SlopesRow = 1;
        private const int ReputationRow = 3;

        private IEnumerator OpenNewGamePanel()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            Panel.Open();
            yield return Frames(3);
        }

        private static bool IsExpanded(int i) => Panel.RowHintBlock(i).style.display.value == DisplayStyle.Flex;

        [UnityTest]
        public IEnumerator TappingARow_ExpandsIt_AndTappingAgain_CollapsesIt()
        {
            yield return OpenNewGamePanel();
            Click(Panel.RowHeader(ReputationRow), touch: true);
            yield return null;
            Assert.IsTrue(IsExpanded(ReputationRow), "the reputation row expands");
            Assert.AreEqual(new AreaRequirement(RequirementKind.Reputation, 40).Hint, Panel.RowHint(ReputationRow).text);
            StringAssert.Contains("overnight", Panel.RowHint(ReputationRow).text);

            Click(Panel.RowHeader(ReputationRow), touch: true);
            yield return null;
            Assert.IsFalse(IsExpanded(ReputationRow), "a second tap collapses it");
            Assert.AreEqual(-1, Panel.ExpandedRow);
        }

        [UnityTest]
        public IEnumerator OnlyOneRow_IsExpandedAtATime_AndRowsStartCollapsedOnOpen()
        {
            yield return OpenNewGamePanel();
            Click(Panel.RowHeader(ReputationRow));
            yield return null;
            Click(Panel.RowHeader(SlopesRow));
            yield return null;
            Assert.IsTrue(IsExpanded(SlopesRow), "the slopes row expands");
            Assert.IsFalse(IsExpanded(ReputationRow), "the reputation row collapses");

            Game.Unlocks.Refresh();
            Panel.Refresh();
            yield return null;
            Assert.AreEqual(SlopesRow, Panel.ExpandedRow, "a refresh keeps the expanded row");

            Panel.Close();
            Panel.Open();
            yield return null;
            for (var i = 0; i < Panel.RowCount; i++)
            {
                Assert.IsFalse(IsExpanded(i), "row " + i + " starts collapsed after reopening");
            }
        }

        [UnityTest]
        public IEnumerator RestingThePointerOnARow_ExpandsNothing()
        {
            yield return OpenNewGamePanel();
            var header = Panel.RowHeader(ReputationRow);
            var move = new Event { type = EventType.MouseMove, mousePosition = header.worldBound.center };
            using (var e = PointerMoveEvent.GetPooled(move))
            {
                header.SendEvent(e);
            }

            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(-1, Panel.ExpandedRow, "no hover expansion");
            for (var i = 0; i < Panel.RowCount; i++)
            {
                Assert.IsFalse(IsExpanded(i), "row " + i);
            }
        }

        [UnityTest]
        public IEnumerator ExpandedRows_ShowTheRightActionButton_AsAHitTarget()
        {
            yield return OpenNewGamePanel();
            var expected = new[] { ExpansionPanel.OpenBuildMenuText, ExpansionPanel.OpenBuildMenuText, ExpansionPanel.OpenStatisticsText, ExpansionPanel.OpenStatisticsText };
            for (var i = 0; i < Panel.RowCount; i++)
            {
                Panel.ToggleRow(i);
                yield return Frames(2);
                Assert.AreEqual(expected[i], Panel.RowAction(i).text, "row " + i);
                Assert.AreEqual(DisplayStyle.Flex, Panel.RowAction(i).style.display.value);
                AssertHitTarget(Panel.RowAction(i));
            }
        }

        [UnityTest]
        public IEnumerator SlopesRow_OpenBuildMenu_ClosesThePanel_AndOpensTheBuildMenu()
        {
            yield return OpenNewGamePanel();
            Click(Panel.RowHeader(SlopesRow), touch: true);
            yield return Frames(2);
            Click(Panel.RowAction(SlopesRow), touch: true);
            yield return Settle();
            Assert.IsFalse(Panel.IsOpen, "the Expansion panel closes");
            Assert.IsTrue(GameUi.BuildMenu.IsOpen, "the Build menu opens");
        }

        [UnityTest]
        public IEnumerator ReputationRow_OpenStatistics_ClosesThePanel_AndOpensStatisticsOnSatisfaction()
        {
            yield return OpenNewGamePanel();
            Click(Panel.RowHeader(ReputationRow), touch: true);
            yield return Frames(2);
            Click(Panel.RowAction(ReputationRow), touch: true);
            yield return Settle();
            Assert.IsFalse(Panel.IsOpen, "the Expansion panel closes");
            Assert.IsTrue(GameUi.Statistics.IsOpen, "the Statistics panel opens");
            Assert.AreEqual(StatisticsTab.Satisfaction, GameUi.Statistics.SelectedTab);
            GameUi.Statistics.Close();
        }

        // ---- game-ui-expansion-requirement-help 2.3: live context in rows ----

        private const int DailySkiersRow = 2;

        [UnityTest]
        public IEnumerator DailySkiersRow_ShowsTodaysCount_AndUpdatesWhileOpen()
        {
            yield return NewGame();
            Game.DailySkiers.RaiseBestTo(120);
            for (var id = 1; id <= 87; id++)
            {
                Game.DailySkiers.Record(id);
            }

            Game.Unlocks.Refresh();
            Panel.Open();
            yield return null;
            Assert.AreEqual("120 / 150", Panel.RowValue(DailySkiersRow).text);
            Assert.AreEqual("Today: 87", Panel.RowContext(DailySkiersRow).text);

            Game.DailySkiers.Record(88);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.AreEqual("Today: 88", Panel.RowContext(DailySkiersRow).text, "the today line follows without reopening");
            Assert.AreEqual(string.Empty, Panel.RowContext(SlopesRow).text, "other rows have no context line");
        }

        [UnityTest]
        public IEnumerator ReputationRow_ShowsTheTrend()
        {
            yield return NewGame();
            Game.ResortValue.Reputation.Restore(35, new[] { 30.0, 31, 32, 33, 34, 34, 35 });
            Game.Unlocks.Refresh();
            Panel.Open();
            yield return null;
            Assert.AreEqual("Trend: rising", Panel.RowContext(ReputationRow).text);
        }

        // ---- game-ui-expansion-requirement-help 4.1: panel fits with expanded rows ----

        [UnityTest]
        public IEnumerator At1280x720_LargestScale_ExpandedLastRow_StaysOnScreen_AndBuyLandScrollsIntoReach()
        {
            yield return NewGame();
            var scales = Mogul.UI.Settings.GameSettings.AllowedUiScales;
            App.Settings.Set(App.Settings.Current.WithUiScale(scales[scales.Count - 1]));
            var texture = UseClearedScreenSize(1280, 720);
            yield return Frames(3);
            Panel.Open();
            yield return Frames(3);
            var last = Panel.RowCount - 1;
            Click(Panel.RowHeader(last), touch: true);
            yield return Frames(4);
            Assert.AreEqual(last, Panel.ExpandedRow, "the last row expands");

            var screen = GameUi.Root.worldBound;
            AssertInside(screen, Panel.Frame.worldBound, "the Expansion panel");

            Panel.Body.ScrollTo(Panel.BuyButton);
            yield return Frames(3);
            var viewport = Panel.Body.contentViewport.worldBound;
            AssertInside(viewport, Panel.BuyButton.worldBound, "Buy land after scrolling", 1f);
            AssertInside(screen, Panel.BuyButton.worldBound, "Buy land on screen", 1f);

            // A touch drag on a row scrolls the body and does not toggle the row. At 1280×720 the expanded panel fits
            // without scrolling, so the body is capped at half its height to give the drag something to scroll.
            Panel.Body.scrollOffset = Vector2.zero;
            Panel.Body.style.maxHeight = viewport.height * 0.5f;
            yield return Frames(2);
            Assert.Greater(Panel.Body.verticalScroller.highValue, 0f, "the capped body overflows");
            var header = Panel.RowHeader(0);
            var start = header.worldBound.center;
            var t = new Touch { fingerId = 0, position = start, phase = TouchPhase.Began };
            using (var down = PointerDownEvent.GetPooled(t))
            {
                header.SendEvent(down);
            }

            for (var step = 1; step <= 6; step++)
            {
                yield return null;
                t.phase = TouchPhase.Moved;
                t.position = start + new Vector2(0f, -40f * step);
                using (var move = PointerMoveEvent.GetPooled(t))
                {
                    header.SendEvent(move);
                }
            }

            t.phase = TouchPhase.Ended;
            using (var up = PointerUpEvent.GetPooled(t))
            {
                header.SendEvent(up);
            }

            yield return Frames(3);
            Assert.AreEqual(last, Panel.ExpandedRow, "a drag over the first row does not toggle it");
            Assert.Greater(Panel.Body.scrollOffset.y, 0f, "the drag scrolls the body");
            Panel.Body.style.maxHeight = StyleKeyword.Null;
            App.Ui.Panel.targetTexture = null;
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator AfterEveryArea_ThereIsNoBuyButton()
        {
            yield return NewGame();
            foreach (var id in Game.PlayArea.Definition.RevealOrder)
            {
                Game.PlayArea.Reveal(id);
            }

            Panel.Open();
            yield return null;
            Assert.AreEqual(DisplayStyle.None, Panel.Actions.style.display.value, "no Buy land");
            Assert.AreEqual(DisplayStyle.Flex, Panel.AllOpenLabel.style.display.value);
            Assert.AreEqual(ExpansionPanel.AllOpenText, Panel.AllOpenLabel.text);
            Assert.AreEqual("6", Menu.LevelBadge.text);
        }
    }
}
