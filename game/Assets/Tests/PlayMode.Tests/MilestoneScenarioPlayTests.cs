using System.Collections;
using System.Linq;
using Mogul.Simulation.Milestones;
using Mogul.Simulation.Session;
using Mogul.UI.Hud;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The milestone play check (game-play-milestones task 6.2): in the Game scene, build a tow lift and a slope while
    /// paused, claim one reward from the notification and one from the Goals panel, run a few days, then save, go to the
    /// main menu and continue; states, badge and balance come back. Touch and mouse input alternate.
    /// </summary>
    public sealed class MilestoneScenarioPlayTests : SaveFixture
    {
        [UnityTest]
        public IEnumerator BuildWhilePaused_ClaimBoth_RunDays_SaveAndContinue([Values(false, true)] bool touch)
        {
            Boot(catalog: new FileSaveCatalog());
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitForGameScene();
            Game.Speed.Select(GameSpeed.Paused);
            yield return null;
            var hud = GameUi.Hud;

            Assert.AreEqual(1, BuildTowLifts(1), "a tow lift");
            Assert.IsNotNull(BuildSlopeBesideALift(), "a slope");
            yield return Frames(2);
            Assert.AreEqual(MilestoneStatus.Completed, Game.Milestones.StatusOf(MilestoneCatalogue.FirstLiftId), "completed while paused");
            Assert.AreEqual(MilestoneStatus.Completed, Game.Milestones.StatusOf(MilestoneCatalogue.FirstSlopeId));
            Assert.AreEqual("2", hud.Goals.Badge.text);

            // Claim "Open your first lift" from its notification.
            var balance = Game.BalanceTaler;
            var drawer = hud.Drawer;
            yield return WaitFor(() => hud.Notifications.Latest != null, "a notification");
            yield return new UnityEngine.WaitForSecondsRealtime(0.5f); // the pill's entry animation
            Click(drawer.Pill.Handle, touch);
            yield return Frames(2);
            var row = drawer.List.Query(className: NotificationDrawerController.RowClass).ToList()
                .Find(r => r.Q<Label>(className: "notification-row__title").text == "Milestone reached: Open your first lift");
            Assert.IsNotNull(row, "its row in the drawer");
            Click(row, touch);
            yield return Frames(2);

            Assert.AreEqual("Milestone reached: Open your first lift", drawer.Shown?.Title);
            Assert.IsTrue(IsShown(drawer.ActionButton));
            Click(drawer.ActionButton, touch);
            yield return Frames(2);
            Assert.AreEqual(MilestoneStatus.Claimed, Game.Milestones.StatusOf(MilestoneCatalogue.FirstLiftId));
            Assert.AreEqual(balance + 25_000, Game.BalanceTaler);

            // Claim "Build your first slope" from the Goals panel.
            Click(hud.GoalsPill, touch);
            yield return Frames(2);
            Assert.IsTrue(GameUi.Milestones.IsOpen);
            Click(GameUi.Milestones.RowOf(MilestoneCatalogue.FirstSlopeId).ClaimButton, touch);
            yield return Frames(2);
            Assert.AreEqual(MilestoneStatus.Claimed, Game.Milestones.StatusOf(MilestoneCatalogue.FirstSlopeId));
            Assert.AreEqual(balance + 50_000, Game.BalanceTaler);
            Assert.IsFalse(IsShown(hud.Goals.Badge), "nothing left to claim");
            Click(GameUi.Milestones.CloseButton, touch);

            // A few days.
            PlayOn(3 * 86_400.0);
            yield return null;
            var states = Game.Milestones.CaptureStates().ToList();
            var unclaimed = Game.Milestones.UnclaimedCount;
            var money = Game.BalanceTaler;

            // Save via the Main menu and continue.
            Click(GameUi.MainMenuButton, touch);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null, "the main menu", 1200);
            yield return null;
            Click(Q("continue"), touch);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();
            Game.Speed.Select(GameSpeed.Paused);
            yield return Frames(2);

            CollectionAssert.AreEqual(states, Game.Milestones.CaptureStates().ToList(), "the same states and dates");
            Assert.AreEqual(unclaimed, Game.Milestones.UnclaimedCount);
            Assert.AreEqual(unclaimed > 0, IsShown(GameUi.Hud.Goals.Badge), "the badge");
            Assert.AreEqual(money, Game.BalanceTaler, 1_000, "the balance (a step may pass while saving)");
        }
    }
}
