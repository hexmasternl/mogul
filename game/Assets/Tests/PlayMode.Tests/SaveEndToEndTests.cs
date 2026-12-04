using System;
using System.Collections;
using System.Linq;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Presentation.Session;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// Save and continue end to end (game-save-game task 5.1): a new game is renamed, gets two tow lifts and a
    /// flatten, the camera moves; Main menu saves it; Continue brings back lifts, ground, trees, balance, clock,
    /// camera and name.
    /// </summary>
    public sealed class SaveEndToEndTests : SaveFixture
    {
        private static void HoldTheClock(GameSession session)
        {
            if (SimulationRunner.Current != null)
            {
                SimulationRunner.Current.GameSpeed = 0f;
            }
        }

        [TearDown]
        public void ReleaseTheClock() => CurrentGame.Changed -= HoldTheClock;

        [UnityTest]
        public IEnumerator NewGame_Build_MainMenu_Continue_RestoresEverything()
        {
            // 1. A new game, renamed.
            Boot(catalog: new FileSaveCatalog());
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitForGameScene();
            Assert.AreEqual(ResortRenameResult.Renamed, Game.Rename("Alpenrose", App.SaveCatalog.Slugs));
            yield return WaitForSaves();

            // 2. Two tow lifts, a flatten, some play, a balance and a camera move. The runner advances the game in real
            //    time, so from here its clock is held (in this game and the continued one) and only PlayOn moves it:
            //    otherwise a slow frame between the capture below and the save, or after Continue, adds a step.
            HoldTheClock(Game);
            CurrentGame.Changed += HoldTheClock;
            Assert.AreEqual(2, BuildTowLifts(2), "two tow lifts on the base map");
            var spot = FindFlattenSpot(24f);
            Assert.IsTrue(Game.Flatten(Game.PlanFlatten(spot, 24f)).Applied, "a flatten");
            Game.Lifts.TowLifts[0].SetTargetSpeed(2.2f);
            Game.BalanceTaler = 876_543;
            PlayOn(45.0);
            CameraRig.Current.SetView(new CameraView(spot + new float2(30f, 20f), 120f, 35f, 380f));
            yield return null;

            var lifts = Game.Lifts.TowLifts.Select(l => (l.Id, l.Type.Id, l.Plan.Request.Base, l.Plan.Request.Top, l.State.CableOffset)).ToArray();
            var heights = (float[])Game.Field.Heights.Clone();
            var trees = Game.RemovedTrees.OrderBy(t => t).ToArray();
            var rocks = Game.RemovedRocks.OrderBy(r => r).ToArray();
            var steps = Game.Clock.Steps;
            var view = CameraRig.Current.TargetView;
            Assert.Greater(trees.Length + rocks.Length, 0, "the builds cleared some cover");

            // 3. Main menu (saves first).
            Click(GameUi.MainMenuButton);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null, "the main menu", 1200);
            yield return null;

            // 4. Continue.
            Assert.IsTrue(Q("continue").enabledSelf);
            Click(Q("continue"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();

            // 5. Everything matches.
            Assert.AreEqual("Alpenrose", Game.Resort.Name, "name");
            Assert.AreEqual(steps, Game.Clock.Steps, "clock");
            Assert.AreEqual(876_543, Game.BalanceTaler, "balance");
            CollectionAssert.AreEqual(heights, Game.Field.Heights, "ground");
            CollectionAssert.AreEqual(trees, Game.RemovedTrees.OrderBy(t => t).ToArray(), "cleared trees");
            CollectionAssert.AreEqual(rocks, Game.RemovedRocks.OrderBy(r => r).ToArray(), "cleared rocks");
            var restored = Game.Lifts.TowLifts.Select(l => (l.Id, l.Type.Id, l.Plan.Request.Base, l.Plan.Request.Top, l.State.CableOffset)).ToArray();
            CollectionAssert.AreEqual(lifts, restored, "lifts, with their cable position");
            Assert.AreEqual(2.2f, Game.Lifts.TowLifts[0].State.TargetSpeed, 1e-6f);
            Assert.AreEqual(2, Object.FindAnyObjectByType<TowLiftPresenter>().Views.Count, "both lifts are drawn");

            var now = CameraRig.Current.TargetView;
            Assert.AreEqual(view.Focus.x, now.Focus.x, 0.5f, "camera");
            Assert.AreEqual(view.Focus.y, now.Focus.y, 0.5f);
            Assert.AreEqual(view.Heading, now.Heading, 0.5f);
            Assert.AreEqual(view.Pitch, now.Pitch, 0.5f);
            Assert.AreEqual(view.Distance, now.Distance, 1f);
        }
    }
}
