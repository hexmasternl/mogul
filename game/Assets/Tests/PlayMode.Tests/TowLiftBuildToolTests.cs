using System.Collections;
using System.Linq;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Tools;
using Mogul.Tools.Lifts;
using Mogul.UI.Build;
using Mogul.UI.Build.TowLift;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The Lifts build tool in the Game scene (tow lifts tasks 6.1–6.4): build menu, type picker, step bar, and
    /// both steps driven through the tool's input entry points (tap, drag test, Submit / Cancel) on the base map.
    /// </summary>
    public sealed class TowLiftBuildToolTests : MogulUiFixture
    {
        /// <summary>A valid 420 m T-bar line up the map (+Z) through forest inside the new game's land (see TowLiftTreeClearingTests).</summary>
        private static float2 ForestBase => ForestLine().Base;

        private static float2 ForestTop => ForestLine().Top;

        private static (float2 Base, float2 Top)? _forestLine;

        /// <summary>The first such line on the base map; found once (the map is fixed); the old fixed line at (300, 300) lies outside the start area.</summary>
        private static (float2 Base, float2 Top) ForestLine()
        {
            if (_forestLine.HasValue)
            {
                return _forestLine.Value;
            }

            var area = Session.PlayArea;
            for (var z = 200f; z < MapAltitude.MapSize - 600f; z += 40f)
            {
                for (var x = 200f; x < MapAltitude.MapSize - 200f; x += 40f)
                {
                    var b = new float2(x, z);
                    var t = b + new float2(0f, 420f);
                    if (!area.Contains(b) || !area.Contains(t))
                    {
                        continue;
                    }

                    var plan = Session.PlanTowLine(TowLiftCatalogue.TBar, b, t);
                    if (plan.IsValid && plan.ClearedTrees.Length >= 3)
                    {
                        _forestLine = (b, t);
                        return _forestLine.Value;
                    }
                }
            }

            Assert.Fail("no valid T-bar line through forest in the start area");
            return default;
        }

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static TowLiftBuildTool Tool => Object.FindAnyObjectByType<TowLiftBuildTool>();

        private static GameSession Session => SimulationRunner.Current.Session;

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && Hud != null && Hud.BuildMenu != null && SimulationRunner.Current != null, "Game scene with the HUD");
            yield return null;
            yield return null; // first layout pass
        }

        private static IEnumerator StartTool(TowLiftType type)
        {
            var menu = Hud.BuildMenu;
            Click(menu.BuildButton);
            yield return null; // the menu lays out before its entries can be clicked
            Click(menu.TileOf(BuildCategory.Lifts));
            yield return null;
            Click(Tool.Picker.CardOf(type));
            yield return null;
        }

        /// <summary>Points the camera at a map position from above and up the slope, and returns its screen point.</summary>
        private static Vector2 Look(float2 at)
        {
            var camera = Tool.Camera;
            var ground = new Vector3(at.x, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(Session.TowTerrain.AltitudeAt(at.x, at.y)), at.y);
            camera.transform.position = ground + new Vector3(0f, 250f, -180f);
            camera.transform.LookAt(ground);
            return camera.WorldToScreenPoint(ground);
        }

        private static float2 FindSpot(System.Func<float2, bool> wanted)
        {
            var terrain = Session.TowTerrain;
            for (var z = 200f; z < MapAltitude.MapSize - 200f; z += 37f)
            {
                for (var x = 200f; x < MapAltitude.MapSize - 200f; x += 37f)
                {
                    var p = new float2(x, z);
                    if (wanted(p))
                    {
                        return p;
                    }
                }
            }

            Assert.Fail("no such spot on the base map");
            return default;
        }

        /// <summary>
        /// camera-navigation "Looking does not allow building" (game-camera-free-movement 4.1): with the camera looking at
        /// Lower slopes in a new game, a tow lift's end station there is refused with "Outside your land", whether the
        /// tool is driven by mouse clicks or by touch alone (map taps go through <see cref="TowLiftBuildTool.TapScreen"/>
        /// for both).
        /// </summary>
        [UnityTest]
        public IEnumerator LookingDoesNotAllowBuilding([Values(false, true)] bool touch)
        {
            yield return NewGame();
            var area = Session.PlayArea;
            Assert.IsFalse(area.IsRevealed("lower-slopes"), "a new game owns only the start area");
            var lower = area.Definition.Get("lower-slopes");

            // A Button lift from the start area into Lower slopes whose only problem is leaving the play area.
            var basePosition = float2.zero;
            var top = float2.zero;
            var found = false;
            for (var z = 1340f; z > 1000f && !found; z -= 20f)
            {
                for (var x = 1460f; x < 2640f && !found; x += 30f)
                {
                    var p = new float2(x, z);
                    if (!area.Contains(p))
                    {
                        continue;
                    }

                    var yaw = math.radians(Tool.UphillYaw(p));
                    var t = p + new float2(math.sin(yaw), math.cos(yaw)) * 250f;
                    if (!lower.Contains(t))
                    {
                        continue;
                    }

                    var plan = Session.PlanTowLine(TowLiftCatalogue.Button, p, t);
                    if (plan.Issues.Count == 1 && plan.Issues[0].Kind == TowLineIssueKind.OutsidePlayArea)
                    {
                        basePosition = p;
                        top = t;
                        found = true;
                    }
                }
            }

            Assert.IsTrue(found, "a line from the start area into Lower slopes");

            // The camera looks at the land that is not yet bought: it may.
            var rig = Mogul.Presentation.Viewing.CameraRig.Current;
            rig.FocusOn(top);
            var until = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            Assert.Less(math.distance(rig.View.Focus, top), 1f, "the camera's focus is in Lower slopes");

            var menu = Hud.BuildMenu;
            Click(menu.BuildButton, touch: touch);
            yield return null;
            Click(menu.TileOf(BuildCategory.Lifts), touch: touch);
            yield return null;
            Click(Tool.Picker.CardOf(TowLiftCatalogue.Button), touch: touch);
            yield return null;

            Tool.TapScreen(Look(basePosition));
            Assert.IsTrue(Tool.StepBar.IsValid, Tool.StepBar.Reason);
            Click(Tool.StepBar.ConfirmButton, touch: touch);
            yield return null;
            Assert.AreEqual(TowLiftToolState.PlaceTop, Tool.State);

            Tool.TapScreen(Look(top));
            Tool.PlaceTop(top, force: true);
            Assert.IsFalse(Tool.Plan.IsValid, "the end station in Lower slopes is invalid");
            Assert.AreEqual(TowLineIssueText.OutsidePlayArea, Tool.StepBar.Reason);
            Assert.IsFalse(Tool.StepBar.ConfirmButton.enabledSelf);
            Tool.End();
        }

        [UnityTest]
        public IEnumerator ChoosingLifts_StartsTheTool_AndHidesTheBuildButton_UntilItEnds()
        {
            yield return NewGame();
            var menu = Hud.BuildMenu;
            Assert.IsTrue(menu.BuildButtonVisible);
            Assert.IsFalse(menu.IsOpen);

            Click(menu.BuildButton, touch: true);
            Assert.IsTrue(menu.IsOpen, "the build menu opens");
            yield return null;
            Assert.IsNotNull(menu.TileOf(BuildCategory.Lifts), "Lifts is in the menu");
            Click(menu.TileOf(BuildCategory.Lifts), touch: true);
            yield return null;

            Assert.IsTrue(Tool.IsActive);
            Assert.AreEqual(TowLiftToolState.ChooseType, Tool.State);
            Assert.AreSame(Tool, menu.Active);
            Assert.IsFalse(menu.BuildButtonVisible, "the Build button hides while the tool runs");
            Assert.IsFalse(menu.IsOpen);

            Click(Tool.Picker.CancelButton, touch: true);
            Assert.IsFalse(Tool.IsActive);
            Assert.IsTrue(menu.BuildButtonVisible, "the Build button is back");
            Assert.IsNull(menu.Active);
            Assert.AreEqual(0, menu.Layer.childCount, "the tool's UI is gone");
        }

        [UnityTest]
        public IEnumerator Picker_And_StepBar_AreTappable_Focusable_AndAtLeast44Px()
        {
            yield return NewGame();
            var menu = Hud.BuildMenu;
            Click(menu.BuildButton);
            yield return null;
            Click(menu.TileOf(BuildCategory.Lifts));
            yield return null;

            var picker = Tool.Picker;
            foreach (var type in TowLiftCatalogue.All)
            {
                var card = picker.CardOf(type);
                Assert.IsNotNull(card, type.Id);
                var texts = card.Query<Label>().ToList().Select(l => l.text).ToList();
                CollectionAssert.Contains(texts, type.DisplayName);
                CollectionAssert.Contains(texts, TowLiftTypePicker.RidersText(type));
                CollectionAssert.Contains(texts, TowLiftTypePicker.CapacityText(type));
                CollectionAssert.Contains(texts, TowLiftTypePicker.LengthText(type));
                Assert.IsNotNull(card.Q("tow-card-picture"), "a picture, not a text icon");
                StringAssert.StartsWith("from Tl ", card.Q<Label>("tow-card-price").text, "the minimum price");
            }

            AssertControls(picker.Root);
            Click(picker.CardOf(TowLiftCatalogue.Button), touch: true);
            Assert.AreEqual(TowLiftToolState.PlaceBase, Tool.State);
            yield return null;

            var bar = Tool.StepBar;
            AssertControls(bar.Root);
            Assert.AreEqual(TowLiftBuildTool.StepBaseTitle, bar.Title);
            Assert.AreEqual(DisplayStyle.None, bar.BackButton.resolvedStyle.display, "no Back in step 1");

            // An invalid spot: Confirm disabled, the warning icon and the reason shown next to it.
            Tool.PlaceBase(new float2(2f, 2f));
            Assert.IsFalse(bar.ConfirmButton.enabledSelf);
            Assert.AreEqual(BuildStepBar.InvalidIcon, bar.Icon);
            Assert.AreEqual(TowLineIssueText.OutsideMap, bar.Reason);
            Click(bar.ConfirmButton, touch: true);
            Assert.AreEqual(TowLiftToolState.PlaceBase, Tool.State, "a disabled Confirm does nothing");

            Click(bar.CancelButton, touch: true);
            Assert.IsFalse(Tool.IsActive);
        }

        private static void AssertControls(VisualElement root)
        {
            var buttons = root.Query<Button>().ToList().Where(b => b.resolvedStyle.display != DisplayStyle.None).ToList();
            Assert.IsNotEmpty(buttons);
            var scale = root.panel.visualTree.layout.height / 1080f;
            foreach (var button in buttons)
            {
                Assert.IsTrue(button.focusable, $"{button.name} focusable");
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} height (reference px)");
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} width (reference px)");
            }
        }

        [UnityTest]
        public IEnumerator Step1_TapOnAGentleSlope_IsValidAndFacesUphill_ATapOnA20DegreeBankIsNot()
        {
            yield return NewGame();
            yield return StartTool(TowLiftCatalogue.Button);
            var terrain = Session.TowTerrain;

            var gentle = FindSpot(p => terrain.SteepnessAt(p.x, p.y, 12f) is > 6f and < 10f && TowLineSolver.CheckBase(p, terrain).Count == 0);
            Tool.TapScreen(Look(gentle));
            Assert.Less(math.distance(Tool.BasePosition, gentle), 1f, "the preview moved to the tap");
            Assert.IsTrue(Tool.BasePreview.IsValid);
            Assert.AreEqual(0f, Mathf.DeltaAngle(Tool.UphillYaw(Tool.BasePosition), Tool.BasePreview.YawDegrees), 0.01f, "faces uphill");
            var uphill = math.radians(Tool.BasePreview.YawDegrees);
            var ahead = Tool.BasePosition + new float2(math.sin(uphill), math.cos(uphill)) * 10f;
            Assert.Greater(terrain.AltitudeAt(ahead.x, ahead.y), terrain.AltitudeAt(Tool.BasePosition.x, Tool.BasePosition.y), "uphill is up");
            Assert.IsTrue(Tool.StepBar.ConfirmButton.enabledSelf);
            Assert.AreEqual(BuildStepBar.ValidIcon, Tool.StepBar.Icon);

            var bank = FindSpot(p => terrain.SteepnessAt(p.x, p.y, 12f) > 40f
                                     && TowLineSolver.CheckBase(p, terrain).Select(i => i.Kind).FirstOrDefault() == TowLineIssueKind.BaseTooSteepToLevel);
            Tool.TapScreen(Look(bank));
            Assert.Less(math.distance(Tool.BasePosition, bank), 1f);
            Assert.IsFalse(Tool.BasePreview.IsValid);
            Assert.IsTrue(Tool.BasePreview.Warning.activeSelf, "warning sign");
            Assert.AreEqual("Ground too steep to level for the base station.", Tool.StepBar.Reason);
            Assert.IsFalse(Tool.StepBar.ConfirmButton.enabledSelf);

            // A press on the preview drags it; a press elsewhere is left to the camera.
            var on = Look(bank);
            Assert.IsTrue(Tool.IsOnActiveStation(on));
            Assert.IsFalse(Tool.IsOnActiveStation(on + new Vector2(300f, 0f)));
            Assert.IsFalse(BuildPointer.Claimed);
            Tool.End();
        }

        [UnityTest]
        public IEnumerator Step2_LiveLine_Back_Escape_AndConfirmBuildsARunningLiftWithTreesRemoved()
        {
            yield return NewGame();
            // Inside the lift opening hours (game-play-lift-opening-hours): a new game starts at 08:00, before 08:30.
            Session.Calendar.Set(Mogul.Simulation.Visitors.VisitorSystem.At(
                Mogul.Simulation.Visitors.VisitorSystem.DayOf(Session.Calendar.GameSeconds), 10.0));
            yield return StartTool(TowLiftCatalogue.TBar);
            Tool.PlaceBase(ForestBase);
            Assert.IsTrue(Tool.StepBar.IsValid, Tool.StepBar.Reason);
            Tool.Submit(); // keyboard Submit confirms step 1
            Assert.AreEqual(TowLiftToolState.PlaceTop, Tool.State);
            Assert.AreEqual(TowLiftBuildTool.StepTopTitle, Tool.StepBar.Title);
            Assert.AreEqual(DisplayStyle.Flex, Tool.StepBar.BackButton.style.display.value);

            Tool.TapScreen(Look(ForestTop));
            Tool.PlaceTop(ForestTop, force: true);
            Assert.IsTrue(Tool.Plan.IsValid, string.Join(", ", Tool.Plan.Issues));
            var figures = Tool.StepBar.Figures;
            StringAssert.Contains($"{Tool.Plan.Poles.Length} poles", figures);
            Assert.AreEqual(Tool.Plan.Poles.Length, Tool.LinePreview.Plan.Poles.Length, "the preview shows the solved poles");
            Assert.Greater(Tool.LinePreview.ClearedTreeRings, 0, "trees to be cleared are marked");

            // Debounce: 0.3 m does not solve again, 6 m does, and the figures follow.
            var solves = Tool.Solves;
            Tool.PlaceTop(ForestTop + new float2(0f, 0.3f));
            Assert.AreEqual(solves, Tool.Solves);
            Tool.PlaceTop(ForestTop + new float2(0f, -40f));
            Assert.AreEqual(solves + 1, Tool.Solves);
            Assert.AreNotEqual(figures, Tool.StepBar.Figures, "figures update");

            // Back keeps the base; Escape (Cancel) in step 2 goes back too.
            yield return null; // Back appears in step 2; lay it out before tapping it
            Click(Tool.StepBar.BackButton, touch: true);
            Assert.AreEqual(TowLiftToolState.PlaceBase, Tool.State);
            Assert.AreEqual(ForestBase, Tool.BasePosition);
            Assert.IsNull(Tool.LinePreview, "the line preview is removed");
            Assert.IsTrue(Tool.BasePreview.gameObject.activeSelf);
            Tool.Confirm();
            Tool.PlaceTop(ForestTop);
            Tool.CancelAction();
            Assert.AreEqual(TowLiftToolState.PlaceBase, Tool.State, "Escape in step 2 goes back");

            // Build.
            Session.BalanceTaler = 50_000_000; // the forest line found in the start area may cost more than a new game holds
            Tool.Confirm();
            Tool.PlaceTop(ForestTop, force: true);
            var cleared = Tool.Plan.ClearedTrees.Length;
            var treesBefore = Loader.Trees.InstanceCount;
            yield return null; // lay out the enabled Confirm before tapping it
            Click(Tool.StepBar.ConfirmButton, touch: true);
            Assert.IsFalse(Tool.IsActive, "the tool ends: " + (Tool.IsActive ? Tool.StepBar?.Reason : string.Empty));
            Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible);
            Assert.AreEqual(1, Session.Lifts.TowLifts.Count);
            var lift = Session.Lifts.TowLifts[0];
            Assert.AreEqual(TowLiftCatalogue.TBarId, lift.Type.Id);
            Assert.IsTrue(lift.State.Running);
            Assert.AreEqual(treesBefore - cleared, Loader.Trees.InstanceCount, "the marked trees are gone");
            Session.Speed.Select(Mogul.Simulation.Session.GameSpeed.Play); // games start paused (game-hud-time-controls)
            var offset = lift.State.CableOffset;
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(lift.State.CableOffset, offset, "the cable moves");
            Assert.IsTrue(Object.FindObjectsByType<TowLiftView>(FindObjectsSortMode.None).Any(v => v.Lift == lift && v.Carriers != null), "the lift is shown with carriers");
            Assert.IsFalse(Object.FindObjectsByType<TowLiftView>(FindObjectsSortMode.None).Any(v => v.IsPreview), "no previews left");
        }

        [UnityTest]
        public IEnumerator Step2_A34DegreeStep_ShowsTheReason_AndDisablesConfirm()
        {
            yield return NewGame();
            var terrain = Session.TowTerrain;

            // A line on the base map whose first problem is a step steeper than 30°.
            TowLinePlan steep = null;
            var at = FindSpot(p =>
            {
                if (TowLineSolver.CheckBase(p, terrain).Count > 0)
                {
                    return false;
                }

                var uphill = Tool.UphillYaw(p);
                foreach (var turn in new[] { 0f, -20f, 20f })
                {
                    var a = math.radians(uphill + turn);
                    var plan = Session.PlanTowLine(TowLiftCatalogue.Button, p, p + new float2(math.sin(a), math.cos(a)) * 300f);
                    if (plan.Issues.Count > 0 && plan.Issues[0].Kind == TowLineIssueKind.TooSteep)
                    {
                        steep = plan;
                        return true;
                    }
                }

                return false;
            });

            yield return StartTool(TowLiftCatalogue.Button);
            Tool.PlaceBase(at);
            Tool.Confirm();
            Tool.PlaceTop(steep.Request.Top, force: true);
            Assert.IsFalse(Tool.Plan.IsValid);
            var expected = TowLineIssueText.Format(Tool.Plan.Issues[0], TowLiftCatalogue.Button);
            StringAssert.StartsWith("Too steep: ", expected);
            StringAssert.EndsWith(", max 30° for a tow lift.", expected);
            Assert.AreEqual(expected, Tool.StepBar.Reason);
            Assert.AreEqual(BuildStepBar.InvalidIcon, Tool.StepBar.Icon);
            Assert.IsFalse(Tool.StepBar.ConfirmButton.enabledSelf);
            Assert.IsTrue(Tool.LinePreview.LineInvalid, "the line is tinted invalid");
            Assert.IsTrue(Tool.LinePreview.Warnings.Count > 0, "the step is marked on the line");
            Tool.Submit();
            Assert.AreEqual(TowLiftToolState.PlaceTop, Tool.State, "Submit does nothing while Confirm is disabled");
            Tool.End();
        }

        [UnityTest]
        public IEnumerator CancelAfterPlacingBothStationsThroughForest_LeavesEveryTreeAndNoLift()
        {
            yield return NewGame();
            var trees = Loader.Trees.InstanceCount;
            yield return StartTool(TowLiftCatalogue.TBar);
            Tool.PlaceBase(ForestBase);
            Tool.Confirm();
            Tool.PlaceTop(ForestTop, force: true);
            Assert.Greater(Tool.Plan.ClearedTrees.Length, 0);
            Assert.IsEmpty(Session.Lifts.Occupied, "other lifts' checks do not see the preview");
            yield return null; // the step bar grew (price line): lay it out before tapping Cancel

            Click(Tool.StepBar.CancelButton, touch: true);
            yield return null;
            Assert.IsFalse(Tool.IsActive);
            Assert.AreEqual(trees, Loader.Trees.InstanceCount, "every tree is still there");
            Assert.IsEmpty(Session.Lifts.TowLifts, "no lift exists");
            Assert.IsEmpty(Session.RemovedTrees);
            Assert.IsFalse(Object.FindObjectsByType<TowLiftView>(FindObjectsSortMode.None).Any(), "no previews left");
            Assert.IsFalse(Object.FindObjectsByType<TowStationPreview>(FindObjectsSortMode.None).Any());
            Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible);
        }
    }
}
