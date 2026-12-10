using System.Collections;
using Mogul.Simulation.Milestones;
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
            Assert.GreaterOrEqual(unclaimed.Root.worldBound.height, 44f);
        }
    }
}
