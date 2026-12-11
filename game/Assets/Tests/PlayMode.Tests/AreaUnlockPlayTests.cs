using System.Collections;
using System.Linq;
using Mogul.Presentation.Progression;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Progression;
using Mogul.Simulation.Session;
using Mogul.UI.Saving;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The lock marker, the dashed outline, Show on map, the reveal fly-over (game-play-area-unlocks tasks 6.4, 6.5) and the
    /// integration scenario (task 8.1) in the Game scene.
    /// </summary>
    public sealed class AreaUnlockPlayTests : SaveFixture
    {
        private static Mogul.UI.Hud.ExpansionPanel Panel => GameUi.Expansion;

        private static AreaUnlockPresenter Presenter => Object.FindAnyObjectByType<AreaUnlockPresenter>();

        /// <summary>Lower slopes asks for 2 lifts, a best day of 150 and reputation 40 (the slopes requirement left out: see task 8.1).</summary>
        private static void UseScenarioOffer()
        {
            var d = AreaUnlockSettings.Default;
            var offers = d.Offers.Select(o => o.AreaId != "lower-slopes" ? o : new AreaOffer(o.AreaId, o.PriceTaler, new[]
            {
                new AreaRequirement(RequirementKind.Lifts, 2), new AreaRequirement(RequirementKind.DailySkiers, 150),
                new AreaRequirement(RequirementKind.Reputation, 40),
            }));
            Game.UnlockSettings = new AreaUnlockSettings(offers, d.LevelTitles);
        }

        private static void MeetByHooks()
        {
            Game.DailySkiers.RaiseBestTo(150);
            Game.ResortValue.Reputation.Restore(40, null);
            Game.Unlocks.Refresh();
        }

        private static bool InArea(string id, float2 p) => Game.PlayArea.Definition.Get(id).Contains(p);

        [UnityTest]
        public IEnumerator LockMarker_OpensThePanel_TheOutlineFollowsThePanel_AndNoOfferHidesTheMarker()
        {
            yield return NewGame();
            var anchor = Mogul.UI.Hud.LandLockMarker.AnchorOf(Game).Value;
            CameraRig.Current.FocusOn(anchor);
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsTrue(GameUi.LockMarker.IsShown, "the marker stands at the edge nearest Lower slopes: " + GameUi.LockMarker.State);
            Assert.That(GameUi.LockMarker.Button.resolvedStyle.width, Is.GreaterThanOrEqualTo(44f));
            Assert.IsTrue(Presenter.Outline == null || !Presenter.Outline.gameObject.activeSelf, "no outline while the panel is closed");

            Click(GameUi.LockMarker.Button, touch: true);
            yield return null;
            Assert.IsTrue(Panel.IsOpen, "tapping the marker opens the panel");
            Assert.IsTrue(Presenter.Outline.gameObject.activeSelf, "the offered area's outline is drawn");
            Assert.Greater(Presenter.Outline.positionCount, 100, "sampled every 8 m");
            Panel.Close();
            Assert.IsFalse(Presenter.Outline.gameObject.activeSelf, "and hidden again when it closes");

            foreach (var id in Game.PlayArea.Definition.RevealOrder)
            {
                Game.PlayArea.Reveal(id);
            }

            yield return null;
            yield return null;
            Assert.IsFalse(GameUi.LockMarker.IsShown, "nothing on offer, no marker");
        }

        [UnityTest]
        public IEnumerator ShowOnMap_MovesIntoLowerSlopes_AndTheCameraStaysOnClose()
        {
            yield return NewGame();
            Panel.Open();
            yield return Frames(3);
            Click(Panel.ShowButton, touch: true);
            yield return null;
            Assert.IsTrue(InArea("lower-slopes", CameraRig.Current.TargetView.Focus), "the view moves to Lower slopes");
            Assert.IsFalse(CameraRig.Current.IgnoreLimits, "Show on map needs no Ignore limits");
            Assert.IsTrue(Presenter.Outline.gameObject.activeSelf, "the dashed outline is drawn");
            var shown = CameraRig.Current.TargetView.Focus;
            Panel.Close();
            yield return Frames(3);
            Assert.That(math.distance(CameraRig.Current.TargetView.Focus, shown), Is.LessThan(0.01f), "closing leaves the camera at the offered area");
            Assert.IsFalse(Presenter.Outline.gameObject.activeSelf, "the outline is no longer drawn");
        }

        [UnityTest]
        public IEnumerator Purchase_FliesOverToTheNewArea_AndATapEndsIt()
        {
            yield return NewGame();
            UseScenarioOffer();
            Game.InPlayArea = _ => true;
            Assert.AreEqual(2, BuildTowLifts(2), "two tow lifts");
            Game.InPlayArea = null;
            MeetByHooks();
            Game.Ledger.Set(2_000_000);
            Panel.Open();
            Panel.AskConfirm();
            Assert.AreEqual(AreaPurchaseResult.Ok, Panel.Confirm());
            Assert.IsTrue(Presenter.IsFlyingOver);
            yield return new WaitForSecondsRealtime(AreaUnlockPresenter.FlyOverSeconds + 0.5f);
            Assert.IsFalse(Presenter.IsFlyingOver, "it ends by itself within 4 s");
            Assert.IsTrue(InArea("lower-slopes", CameraRig.Current.TargetView.Focus), "with the focus inside the new area");

            Game.ResortValue.Reputation.Restore(70, null); // a second fly-over, skipped
            Presenter.FlyOver("lower-slopes");
            Assert.IsTrue(Presenter.IsFlyingOver);
            Assert.IsFalse(CameraRig.Current.IgnoreLimits, "the fly-over needs no Ignore limits");
            Presenter.SkipFlyOver();
            Assert.IsFalse(Presenter.IsFlyingOver, "a tap ends it");
            yield return Frames(2);
            Assert.IsTrue(InArea("lower-slopes", CameraRig.Current.TargetView.Focus), "the skipped fly-over ends inside the new area");
            Assert.IsFalse(CameraRig.Current.IgnoreLimits);
        }

        [UnityTest]
        public IEnumerator Scenario_MeetBuyBuildSaveContinue()
        {
            Boot(catalog: new FileSaveCatalog());
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitForGameScene();
            UseScenarioOffer();
            var raised = 0;
            string title = null;
            Game.Unlocks.Raised += n =>
            {
                raised++;
                title = n.Title;
            };
            Game.InPlayArea = _ => true;
            Assert.AreEqual(2, BuildTowLifts(2), "two tow lifts");
            Game.InPlayArea = null;
            MeetByHooks();
            Assert.AreEqual(1, raised, "the ready notification");
            Assert.AreEqual("Lower slopes is ready to buy", title);

            var anchor = Mogul.UI.Hud.LandLockMarker.AnchorOf(Game).Value;
            CameraRig.Current.FocusOn(anchor);
            yield return new WaitForSecondsRealtime(1.5f);
            Click(GameUi.LockMarker.Button, touch: true);
            yield return null;
            Assert.IsTrue(Panel.IsOpen);
            yield return Frames(3);
            var balance = Game.BalanceTaler;
            Click(Panel.BuyButton, touch: true);
            yield return Frames(3);
            Click(Panel.ConfirmButton, touch: true);
            yield return null;
            Assert.IsTrue(Game.PlayArea.IsRevealed("lower-slopes"));
            Assert.AreEqual(balance - 750_000, Game.BalanceTaler);
            Panel.Close();

            // a tow lift into Lower slopes: its top station is now on our land
            var built = false;
            var builtBase = float2.zero;
            var builtTop = float2.zero;
            var field = Game.Field;
            var lower = Game.PlayArea.Definition.Get("lower-slopes");
            for (var z = 1340f; z > 1100f && !built; z -= 30f)
            {
                for (var x = 1460f; x < 2640f && !built; x += 40f)
                {
                    var p = new float2(x, z);
                    var uphill = new float2(field.AltitudeAt(x + 4f, z) - field.AltitudeAt(x - 4f, z), field.AltitudeAt(x, z + 4f) - field.AltitudeAt(x, z - 4f));
                    if (math.lengthsq(uphill) < 1e-4f)
                    {
                        continue;
                    }

                    var top = p + math.normalize(uphill) * 250f;
                    if (lower.Contains(top))
                    {
                        built = new Mogul.Simulation.Lifts.Tow.BuildTowLiftCommand(Mogul.Simulation.Lifts.Tow.TowLiftCatalogue.ButtonId, p, top).Execute(Game).Built;
                        builtBase = p;
                        builtTop = top;
                    }
                }
            }

            Assert.IsTrue(built, "a tow lift reaching into Lower slopes");
            yield return SaveAndWait();
            Click(GameUi.MainMenuButton);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null && Menu.Message != null, "the main menu", 1200);
            yield return null;
            Click(Q("continue"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();

            UseScenarioOffer();
            var again = 0;
            Game.Unlocks.Raised += _ => again++;
            Game.Unlocks.Refresh();
            Assert.AreEqual(2, Game.Level.Value);
            Assert.AreEqual("2", GameUi.ResortMenu.LevelBadge.text);
            Assert.IsTrue(Game.PlayArea.IsRevealed("lower-slopes"));
            Assert.AreEqual(3, Game.Lifts.TowLifts.Count);
            Assert.AreEqual(0, again, "no second notification");
            Assert.AreEqual("west-flank", Game.Unlocks.OfferedAreaId);

            // play-area-bounds "Round trip": the same end station in Lower slopes is not refused for leaving the play area.
            var replan = Game.PlanTowLine(Mogul.Simulation.Lifts.Tow.TowLiftCatalogue.Button, builtBase, builtTop);
            Assert.IsFalse(replan.Issues.Any(i => i.Kind == Mogul.Simulation.Lifts.Tow.TowLineIssueKind.OutsidePlayArea),
                "the end station in Lower slopes is on our land after continuing");
        }
    }
}
