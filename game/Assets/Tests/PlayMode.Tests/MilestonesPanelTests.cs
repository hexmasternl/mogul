using System.Collections;
using System.Linq;
using Mogul.Simulation.Milestones;
using Mogul.UI.Details;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Milestones panel (game-play-milestones tasks 4.3–4.4).</summary>
    public sealed class MilestonesPanelTests : HudFixture
    {
        private static MilestonesPanel Panel => GameUi.Milestones;

        [UnityTest]
        public IEnumerator NewGame_ListsActiveAndUpcoming_AndCompletedIsEmpty()
        {
            yield return NewGame();
            Panel.Open();
            yield return Frames(2);
            Assert.IsTrue(Panel.IsOpen);
            Assert.IsTrue(IsShown(Panel.Frame));

            Assert.AreEqual("Active (2)", Panel.ActiveHeading.text);
            Assert.AreSame(Panel.ActiveGroup, Panel.GroupOf(MilestoneCatalogue.FirstLiftId));
            Assert.AreSame(Panel.ActiveGroup, Panel.GroupOf(MilestoneCatalogue.FirstSlopeId));
            var firstLift = Panel.RowOf(MilestoneCatalogue.FirstLiftId);
            Assert.AreEqual("Open your first lift", firstLift.Title.text);
            Assert.AreEqual("0 / 1 · Tl 25,000", firstLift.Detail.text);
            Assert.IsNotNull(firstLift.BarFill, "a progress bar");
            Assert.AreEqual(0f, firstLift.Progress);
            Assert.IsNull(firstLift.ClaimButton);

            Assert.AreEqual("Completed (0)", Panel.CompletedHeading.text);
            Assert.AreEqual(MilestonesPanel.CompletedEmptyText, MilestonesPanel.EmptyTextOf(Panel.CompletedGroup));

            Assert.AreEqual("Upcoming (6)", Panel.UpcomingHeading.text);
            var lifts3 = Panel.RowOf(MilestoneCatalogue.Lifts3Id);
            Assert.AreSame(Panel.UpcomingGroup, Panel.GroupOf(MilestoneCatalogue.Lifts3Id));
            Assert.AreEqual("After: Open your first lift · Tl 100,000", lifts3.Detail.text);
        }

        [UnityTest]
        public IEnumerator OneClaimed_OneUnclaimed_ShowClaimFirst_ThenClaimedWithTheDate()
        {
            yield return NewGame();
            var milestones = GameUi.Game.Milestones;
            milestones.DebugComplete(MilestoneCatalogue.FirstLiftId);
            milestones.DebugComplete(MilestoneCatalogue.FirstSlopeId);
            milestones.Claim(MilestoneCatalogue.FirstSlopeId);
            Panel.Open();
            yield return Frames(2);

            Assert.AreEqual("Completed (2)", Panel.CompletedHeading.text);
            var unclaimed = Panel.RowOf(MilestoneCatalogue.FirstLiftId);
            var claimed = Panel.RowOf(MilestoneCatalogue.FirstSlopeId);
            Assert.AreSame(Panel.CompletedGroup, unclaimed.Root.parent);
            Assert.AreSame(Panel.CompletedGroup, claimed.Root.parent);
            Assert.Less(Panel.CompletedGroup.IndexOf(unclaimed.Root), Panel.CompletedGroup.IndexOf(claimed.Root), "unclaimed first");
            Assert.IsNotNull(unclaimed.ClaimButton);
            Assert.AreEqual("Claim", unclaimed.ClaimButton.text);
            Assert.GreaterOrEqual(unclaimed.ClaimButton.worldBound.width, 44f);
            Assert.GreaterOrEqual(unclaimed.ClaimButton.worldBound.height, 44f);
            Assert.IsNull(claimed.ClaimButton);
            var date = MilestonesPanel.DateText(milestones.StateOf(MilestoneCatalogue.FirstSlopeId).ClaimedAt.Value);
            Assert.AreEqual("Claimed " + date, claimed.Claimed.text);
            Assert.AreEqual("Active (3)", Panel.ActiveHeading.text, "100 daily visitors, Build 3 lifts and Earn 3 stars are now active");
            Assert.IsTrue(unclaimed.TitleRow.ClassListContains(DetailsRows.ControlRowClass), "the row with Claim is a control row");
            Assert.IsFalse(claimed.TitleRow.ClassListContains(DetailsRows.ControlRowClass), "a claimed row holds no control");
        }

        // ---- game-ui-details-panel-design 4.2: compact rows, controls keep their hit target ----

        [UnityTest]
        public IEnumerator ClaimButton_KeepsItsHitTarget_AndTheProgressTextIsACompactRow_AtEveryScale()
        {
            yield return NewGame();
            GameUi.Game.Milestones.DebugComplete(MilestoneCatalogue.FirstLiftId);
            var texture = UseClearedScreenSize(1280, 720);
            Panel.Open();
            foreach (var scale in Mogul.UI.Settings.GameSettings.AllowedUiScales)
            {
                App.Settings.Set(App.Settings.Current.WithUiScale(scale));
                yield return Frames(3);
                var unclaimed = Panel.RowOf(MilestoneCatalogue.FirstLiftId);
                var active = Panel.RowOf(MilestoneCatalogue.FirstSlopeId);
                Assert.AreSame(Panel.CompletedGroup, unclaimed.Root.parent);
                Assert.AreSame(Panel.ActiveGroup, active.Root.parent);

                Assert.GreaterOrEqual(unclaimed.ClaimButton.layout.width + 0.5f, 44f, $"{scale}%: Claim width");
                Assert.GreaterOrEqual(unclaimed.ClaimButton.layout.height + 0.5f, 44f, $"{scale}%: Claim height");
                foreach (var button in Panel.Panel.Query<Button>().Where(IsShown).ToList())
                {
                    Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{scale}%: {button.name} '{button.text}' width");
                    Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{scale}%: {button.name} '{button.text}' height");
                }

                Assert.AreSame(active.DetailRow, active.Detail.parent);
                Assert.IsTrue(active.DetailRow.ClassListContains(DetailsRows.RowClass), "the progress text is a fact row");
                Assert.IsFalse(active.DetailRow.ClassListContains(DetailsRows.ControlRowClass), "read-only, not a control row");
                Assert.Less(active.DetailRow.layout.height, 44f, $"{scale}%: the progress text row is compact");
                Assert.Less(active.TitleRow.layout.height, 44f, $"{scale}%: the active title row is compact");
                Assert.AreEqual(14f, active.Detail.resolvedStyle.fontSize, 0.01f, "the detail uses the 14px label style");
                Assert.AreEqual(20f, Panel.ActiveHeading.resolvedStyle.fontSize, 0.01f, "section headers are h3");
            }

            App.Ui.Panel.targetTexture = null;
            UnityEngine.Object.Destroy(texture);
        }

        // ---- 4.4 live updates, Claim, closing and the shared left slot ----

        [UnityTest]
        public IEnumerator BuildingAThirdLift_WithThePanelOpen_MovesBuild3LiftsToCompleted()
        {
            yield return NewGame();
            Assert.AreEqual(2, SaveFixture.BuildTowLifts(2), "two lifts built");
            Click(Hud.GoalsPill);
            yield return Frames(2);
            Assert.IsTrue(Panel.IsOpen, "the Goals pill opens the panel");
            Assert.AreSame(Panel.ActiveGroup, Panel.GroupOf(MilestoneCatalogue.Lifts3Id));
            StringAssert.StartsWith("2 / 3", Panel.RowOf(MilestoneCatalogue.Lifts3Id).Detail.text);

            Assert.AreEqual(1, SaveFixture.BuildTowLifts(1), "a third lift built");
            yield return Frames(2);
            Assert.AreSame(Panel.CompletedGroup, Panel.GroupOf(MilestoneCatalogue.Lifts3Id), "moved without reopening");
            Assert.IsNotNull(Panel.RowOf(MilestoneCatalogue.Lifts3Id).ClaimButton);
        }

        [UnityTest]
        public IEnumerator Claim_UpdatesTheRow_TheBadge_AndTheMoneyPill([Values(false, true)] bool touch)
        {
            yield return NewGame();
            var game = GameUi.Game;
            game.Milestones.DebugComplete(MilestoneCatalogue.FirstLiftId);
            game.Milestones.DebugComplete(MilestoneCatalogue.FirstSlopeId);
            var balance = game.Ledger.BalanceTaler;
            Panel.Open();
            yield return Frames(2);
            Assert.AreEqual("2", Hud.Goals.Badge.text);

            Click(Panel.RowOf(MilestoneCatalogue.FirstLiftId).ClaimButton, touch);
            yield return new UnityEngine.WaitForSecondsRealtime(0.4f);
            var row = Panel.RowOf(MilestoneCatalogue.FirstLiftId);
            Assert.IsNull(row.ClaimButton);
            StringAssert.StartsWith("Claimed ", row.Claimed.text);
            Assert.AreEqual("1", Hud.Goals.Badge.text, "the badge drops by one");
            Assert.AreEqual(balance + 25_000, game.Ledger.BalanceTaler);
            Assert.AreEqual(HudFormat.Taler(game.Ledger.BalanceTaler), Hud.Money.Value.Label.text, "the money pill shows the new balance");
        }

        [UnityTest]
        public IEnumerator Close_TapOutside_Escape_AndThePill_CloseThePanel()
        {
            yield return NewGame();
            Panel.Open();
            yield return Frames(2);
            Click(Panel.CloseButton);
            yield return Frames(1);
            Assert.IsFalse(Panel.IsOpen, "Close");

            Panel.Open();
            yield return Frames(2);
            var outside = new UnityEngine.Event { type = UnityEngine.EventType.MouseDown, mousePosition = new UnityEngine.Vector2(Panel.Container.worldBound.xMax - 40f, Panel.Container.worldBound.center.y), button = 0, clickCount = 1 };
            using (var down = PointerDownEvent.GetPooled(outside))
            {
                down.target = Panel.Container;
                Panel.Container.SendEvent(down);
            }

            yield return Frames(1);
            Assert.IsFalse(Panel.IsOpen, "a tap outside");

            Panel.Open();
            yield return Frames(2);
            using (var key = KeyDownEvent.GetPooled('\0', UnityEngine.KeyCode.Escape, UnityEngine.EventModifiers.None))
            {
                Panel.Panel.SendEvent(key);
            }

            yield return Frames(1);
            Assert.IsFalse(Panel.IsOpen, "Escape");

            Click(Hud.GoalsPill, true);
            yield return Frames(1);
            Assert.IsTrue(Panel.IsOpen);
            Assert.IsTrue(Hud.Goals.Pill.ClassListContains(GoalsPillController.OpenClass));
            Panel.Toggle(); // what the pill does while the panel is open
            yield return Frames(1);
            Assert.IsFalse(Panel.IsOpen, "the pill toggles");
            Assert.IsFalse(Hud.Goals.Pill.ClassListContains(GoalsPillController.OpenClass));
        }

        [UnityTest]
        public IEnumerator OpeningTheGoalsPanel_ClosesTheResortValuePanel_AndBack()
        {
            yield return NewGame();
            GameUi.ResortValue.Open();
            yield return Frames(2);
            // The Resort value panel's tap-outside layer lies over the Goals pill: the tap lands on it.
            var at = Hud.GoalsPill.worldBound.center;
            var tap = new UnityEngine.Event { type = UnityEngine.EventType.MouseDown, mousePosition = at, button = 0, clickCount = 1 };
            using (var down = PointerDownEvent.GetPooled(tap))
            {
                down.target = GameUi.ResortValue.Container;
                GameUi.ResortValue.Container.SendEvent(down);
            }

            yield return Frames(2);
            Assert.IsFalse(GameUi.ResortValue.IsOpen, "the Resort value panel closed");
            Assert.IsTrue(Panel.IsOpen, "the Milestones panel opened");

            GameUi.ResortValue.Open();
            yield return Frames(1);
            Assert.IsFalse(Panel.IsOpen, "never both open");
        }

        [UnityTest]
        public IEnumerator At1280x720_LargestScale_EverythingScrollsIntoReach_ClearOfTheHud()
        {
            yield return NewGame();
            var scales = Mogul.UI.Settings.GameSettings.AllowedUiScales;
            App.Settings.Set(App.Settings.Current.WithUiScale(scales[scales.Count - 1]));
            var texture = UseClearedScreenSize(1280, 720);
            yield return Frames(3);
            Panel.Open();
            yield return Frames(4);
            var frame = Panel.Frame.worldBound;
            AssertNoOverlap(frame, Hud.MoneyPill.worldBound, "money pill");
            AssertNoOverlap(frame, Hud.GoalsPill.worldBound, "Goals pill");
            AssertNoOverlap(frame, GameUi.SpeedControls.Root.worldBound, "speed controls");
            AssertNoOverlap(frame, GameUi.BuildMenu.BuildButton.worldBound, "Build button");
            AssertNoOverlap(frame, Hud.HomeButton.worldBound, "Home button");

            var last = Panel.UpcomingGroup[Panel.UpcomingGroup.childCount - 1];
            Panel.Body.ScrollTo(last);
            yield return Frames(3);
            var viewport = Panel.Body.contentViewport.worldBound;
            Assert.LessOrEqual(last.worldBound.yMax, viewport.yMax + 1f, "the last row scrolls into view");
            Assert.GreaterOrEqual(last.worldBound.yMin, viewport.yMin - 1f);
            App.Ui.Panel.targetTexture = null;
            UnityEngine.Object.Destroy(texture);
        }
    }
}
