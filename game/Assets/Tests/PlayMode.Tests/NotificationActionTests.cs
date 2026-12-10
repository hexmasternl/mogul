using System.Collections;
using Mogul.Simulation.Milestones;
using Mogul.Simulation.Research;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The notification action button (game-play-research-panel task 3.1, player-notifications "Notification action button").</summary>
    public sealed class NotificationActionTests : HudFixture
    {
        private static NotificationDrawerController Drawer => Hud.Drawer;

        private static IEnumerator OpenDrawer(bool touch)
        {
            yield return Frames(2);
            Click(Drawer.Pill.TitleButton, touch);
            yield return Frames(3);
            Assert.IsTrue(Drawer.Queue.IsOpen, "the drawer opened");
        }

        [UnityTest]
        public IEnumerator Invention_ShowInBuildMenu_ClosesTheDrawer_MarksRead_AndOpensTheBuildRow([Values(false, true)] bool touch)
        {
            yield return NewGame();
            GameUi.Game.DebugInvent(ResearchCatalogue.TripleChairLiftId); // raises "Triple chairlift invented" with Show in build menu
            yield return OpenDrawer(touch);
            var shown = Drawer.Shown;
            Assert.AreEqual("Triple chairlift invented", shown.Title);
            Assert.AreEqual(NotificationSeverity.Info, shown.Severity);
            Assert.IsTrue(IsShown(Drawer.ActionButton));
            Assert.AreEqual("Show in build menu", Drawer.ActionButton.text);
            Assert.GreaterOrEqual(Drawer.ActionButton.worldBound.width, 44f);
            Assert.GreaterOrEqual(Drawer.ActionButton.worldBound.height, 44f);
            var unread = Drawer.Queue.UnreadCount;

            Click(Drawer.ActionButton, touch);
            yield return Frames(3);
            Assert.IsFalse(Drawer.Queue.IsOpen, "the drawer closed");
            Assert.AreEqual(unread - 1, Drawer.Queue.UnreadCount, "the notification is read");
            Assert.IsTrue(GameUi.BuildMenu.IsOpen, "the build row opened");
        }

        [UnityTest]
        public IEnumerator Claim_RunsTheAction_AndMarksTheNotificationRead([Values(false, true)] bool touch)
        {
            yield return NewGame();
            var game = GameUi.Game;
            game.Milestones.DebugComplete(MilestoneCatalogue.FirstLiftId);
            var balance = game.Ledger.BalanceTaler;
            Hud.Notifications.Add(new Notification(9_000_001, NotificationSeverity.Info, "Milestone reached: Open your first lift", "Reward: Tl 25,000.", 0,
                null, "Claim", NotificationActions.ClaimMilestone(MilestoneCatalogue.FirstLiftId)));
            yield return OpenDrawer(touch);
            Assert.IsTrue(IsShown(Drawer.ActionButton));
            Assert.AreEqual("Claim", Drawer.ActionButton.text);
            var unread = Drawer.Queue.UnreadCount;

            Click(Drawer.ActionButton, touch);
            yield return Frames(3);
            Assert.AreEqual(MilestoneStatus.Claimed, game.Milestones.StatusOf(MilestoneCatalogue.FirstLiftId));
            Assert.AreEqual(balance + 25_000, game.Ledger.BalanceTaler, "the reward is applied");
            Assert.AreEqual(unread - 1, Drawer.Queue.UnreadCount, "the notification is read");
        }

        [UnityTest]
        public IEnumerator UnavailableAction_ShowsNoButton()
        {
            yield return NewGame();
            // "Build your first slope" is not completed, so its Claim is not available.
            Hud.Notifications.Add(new Notification(9_000_002, NotificationSeverity.Info, "Milestone reached: Build your first slope", "…", 0,
                null, "Claim", NotificationActions.ClaimMilestone(MilestoneCatalogue.FirstSlopeId)));
            yield return OpenDrawer(false);
            Assert.IsFalse(IsShown(Drawer.ActionButton));
        }

        [UnityTest]
        public IEnumerator NoAction_NoButton()
        {
            yield return NewGame();
            Hud.Notifications.Add(new Notification(1, NotificationSeverity.Warning, "Plain", "No action here.", 0));
            yield return OpenDrawer(false);
            Assert.IsFalse(IsShown(Drawer.ActionButton));
        }

        [UnityTest]
        public IEnumerator Keyboard_SubmitRunsTheAction()
        {
            yield return NewGame();
            var ran = 0;
            Drawer.ActionFor = id => id == NotificationActions.OpenResearch ? () => ran++ : null;
            try
            {
                Hud.Notifications.Add(new Notification(2, NotificationSeverity.Warning, ResearchSystem.ShortOfMoneyTitle, "…", 0, null,
                    ResearchSystem.OpenResearchLabel, NotificationActions.OpenResearch));
                yield return OpenDrawer(false);
                Assert.AreEqual("Open Research", Drawer.ActionButton.text);
                Drawer.ActionButton.Focus();
                yield return null;
                using (var submit = NavigationSubmitEvent.GetPooled())
                {
                    Drawer.ActionButton.SendEvent(submit);
                }

                yield return Frames(2);
                Assert.AreEqual(1, ran, "Submit runs the action as a tap does");
                Assert.IsFalse(Drawer.Queue.IsOpen);
            }
            finally
            {
                Drawer.ActionFor = NotificationDrawerController.DefaultAction;
            }
        }
    }
}
