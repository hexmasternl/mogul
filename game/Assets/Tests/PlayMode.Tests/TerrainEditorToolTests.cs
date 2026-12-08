using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Editing;
using Mogul.Tools;
using Mogul.Tools.Terrain;
using Mogul.UI.Build;
using Mogul.UI.Build.Terrain;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The terrain editor in the Game scene (game-play-terrain-editor task 4.3): the spec scenarios, through the build
    /// menu, the tool's buttons and the Input System test devices.
    /// </summary>
    public sealed class TerrainEditorToolTests : MogulUiFixture
    {
        private InputTestFixture _input;
        private Mouse _mouse;
        private Touchscreen _touch;
        private Keyboard _keyboard;

        [TearDown]
        public void ResetInput()
        {
            _input?.TearDown();
            _input = null;
        }

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static TerrainEditorTool Tool => Object.FindAnyObjectByType<TerrainEditorTool>();

        private static GameSession Session => SimulationRunner.Current.Session;

        private static CameraRig Rig => Object.FindAnyObjectByType<CameraRig>();

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private IEnumerator NewGame()
        {
            _input = new InputTestFixture();
            _input.Setup();
            _touch = InputSystem.AddDevice<Touchscreen>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader is { IsLoaded: true }
                                       && Hud != null && Hud.BuildMenu != null && SimulationRunner.Current?.Session != null, "Game scene with the HUD");
            yield return null;
            yield return null;
            Session.InPlayArea = _ => true;
        }

        /// <summary>Opens the editor and, unless <paramref name="flatten"/> is false, picks Flatten surface (Draw slope opens first).</summary>
        private static IEnumerator OpenTerrain(bool flatten = true)
        {
            var menu = Hud.BuildMenu;
            if (!menu.IsOpen)
            {
                Click(menu.BuildButton);
            }

            yield return null;
            Click(menu.TileOf(BuildCategory.Slopes));
            yield return null;
            yield return null;
            if (flatten && Tool.IsActive)
            {
                Click(Tool.Panel.FlattenOption);
                yield return null;
                yield return null;
            }
        }

        private IEnumerator MouseTo(Vector2 screen)
        {
            _input.Move(_mouse.position, screen, queueEventOnly: true);
            yield return null;
            yield return null;
        }

        private IEnumerator MouseClick(Vector2 screen)
        {
            yield return MouseTo(screen);
            _input.Press(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            _input.Release(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            yield return null;
        }

        private IEnumerator Tap(Vector2 screen)
        {
            _input.BeginTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
            _input.EndTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
            yield return null; // the step bar lays out before a test clicks it
        }

        private IEnumerator TouchDrag(Vector2 from, Vector2 to)
        {
            _input.BeginTouch(1, from, queueEventOnly: true, screen: _touch);
            yield return null;
            for (var i = 1; i <= 12; i++)
            {
                _input.MoveTouch(1, Vector2.Lerp(from, to, i / 12f), queueEventOnly: true, screen: _touch);
                yield return null;
            }

            _input.EndTouch(1, to, queueEventOnly: true, screen: _touch);
            yield return null;
            yield return null;
        }

        private IEnumerator Escape()
        {
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            yield return null; // the UI sees the same Escape as a navigation cancel; let it pass
        }

        private static float2 MapAt(Vector2 screen)
        {
            Assert.IsTrue(Tool.ScreenToMap(screen, out var map), $"terrain under {screen}");
            return map;
        }

        /// <summary>A screen point away from the HUD where a flatten of the current size is valid.</summary>
        private static Vector2 ValidScreenSpot(Vector2? awayFrom = null)
        {
            for (var y = 0.4f; y <= 0.65f; y += 0.025f)
            {
                for (var x = 0.3f; x <= 0.7f; x += 0.025f)
                {
                    var screen = new Vector2(Screen.width * x, Screen.height * y);
                    if (awayFrom.HasValue && Vector2.Distance(screen, awayFrom.Value) < Screen.height * 0.15f)
                    {
                        continue;
                    }

                    if (Tool.ScreenToMap(screen, out var map) && Session.CheckFlatten(Session.PlanFlatten(map, Tool.Option.Side)).Count == 0)
                    {
                        return screen;
                    }
                }
            }

            Assert.Inconclusive("no valid flatten spot in view");
            return default;
        }

        [UnityTest]
        public IEnumerator Open_ShowsFlattenSurfaceSelected_WithTheMask_AndTheGameSceneIsWired()
        {
            yield return NewGame();
            var tool = Tool;
            Assert.IsNotNull(tool, "the Game scene has the terrain editor");
            Assert.IsNotNull(tool.PanelAsset);
            Assert.IsNotNull(tool.StepBarAsset);
            Assert.IsNotNull(tool.Marker);
            Assert.IsNotNull(tool.Graded);
            Assert.AreSame(SimulationRunner.Current, tool.Runner);
            Assert.AreSame(tool, Hud.BuildMenu.Registry.ToolFor(BuildCategory.Slopes), "Terrain is the Slopes tool");

            yield return OpenTerrain(flatten: false);
            Assert.IsTrue(tool.IsActive);
            Assert.IsFalse(Hud.BuildMenu.BuildButtonVisible, "the Build button hides while the editor runs");
            Assert.AreEqual(DrawSlopeOption.OptionId, tool.Options[0].Id, "Draw slope is the first option");
            Assert.AreEqual(FlattenSurfaceOption.OptionId, tool.Options[1].Id, "Flatten surface is the second");
            Assert.AreEqual(DrawSlopeOption.OptionId, tool.Panel.SelectedOption, "Draw slope is selected on open");
            Click(tool.Panel.FlattenOption);
            yield return null;
            yield return null;
            Assert.AreEqual(TerrainEditorState.Following, tool.State);
            Assert.AreEqual(FlattenSurfaceOption.OptionId, tool.Panel.SelectedOption);
            Assert.IsTrue(tool.Panel.IsSelected(FlattenSurfaceOption.OptionId), "Flatten surface is marked selected");
            Assert.AreEqual(Visibility.Visible, tool.Panel.FlattenCheck.resolvedStyle.visibility, "with a check mark");
            Assert.AreEqual("16 × 16 m", tool.Panel.SizeText);
            Assert.IsTrue(tool.Flatten.Mask.IsShowing, "the mask shows");
            Assert.AreEqual(16f, tool.Flatten.Mask.Side);
            Assert.AreEqual(DisplayStyle.None, tool.StepBar.Root.resolvedStyle.display, "no step bar until the mask is pinned");
            Assert.IsTrue(BuildPointer.ScrollClaimed, "the editor owns the wheel");
            foreach (var button in new[] { tool.Panel.FlattenOption, tool.Panel.SlopeOption, tool.Panel.SmallerButton, tool.Panel.LargerButton, tool.Panel.CloseButton })
            {
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} height {button.layout}");
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} width {button.layout}");
            }
        }

        [UnityTest]
        public IEnumerator OneWheelNotch_Takes16To18_WithoutZoomingTheCamera()
        {
            yield return NewGame();
            yield return OpenTerrain();
            var centre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            yield return MouseTo(centre);
            var distance = Rig.TargetView.Distance;
            _input.Set(_mouse.scroll, new Vector2(0f, 1f), queueEventOnly: true);
            yield return null;
            yield return null;
            Assert.AreEqual(18f, Tool.Option.Side, "one notch up, one step larger");
            Assert.AreEqual("18 × 18 m", Tool.Panel.SizeText);
            Assert.AreEqual(18f, Tool.Flatten.Mask.Side);
            Assert.AreEqual(distance, Rig.TargetView.Distance, 0.001f, "the camera does not zoom");

            Tool.Scroll(0.4f);
            Assert.AreEqual(18f, Tool.Option.Side, "a partial notch waits");
            Tool.Scroll(0.6f);
            Assert.AreEqual(20f, Tool.Option.Side, "a full notch steps");
            Tool.Scroll(-1f);
            Assert.AreEqual(18f, Tool.Option.Side);

            _input.PressAndRelease(_keyboard.rightBracketKey);
            yield return null;
            Assert.AreEqual(20f, Tool.Option.Side, "] is one step larger");
            _input.PressAndRelease(_keyboard.leftBracketKey);
            yield return null;
            Assert.AreEqual(18f, Tool.Option.Side, "[ is one step smaller");
        }

        [UnityTest]
        public IEnumerator Smaller_At24Gives20_AndTheSizeClampsAt80()
        {
            yield return NewGame();
            yield return OpenTerrain();
            Tool.Resize(4); // 16 → 18 → 20 → 24 → 28
            Tool.Resize(-1);
            Assert.AreEqual(24f, Tool.Option.Side);
            Click(Tool.Panel.SmallerButton);
            yield return null;
            Assert.AreEqual(20f, Tool.Option.Side, "Smaller at 24 m gives 20 m");
            Assert.AreEqual("20 × 20 m", Tool.Panel.SizeText);

            Tool.Resize(100);
            Assert.AreEqual(80f, Tool.Option.Side);
            Click(Tool.Panel.LargerButton);
            yield return null;
            Assert.AreEqual(80f, Tool.Option.Side, "Larger at 80 m stays 80 m");
            Tool.Scroll(1f);
            Assert.AreEqual(80f, Tool.Option.Side, "so does a notch up");
            Tool.Resize(-100);
            Assert.AreEqual(4f, Tool.Option.Side, "and the smallest is 4 m");
        }

        [UnityTest]
        public IEnumerator AClick_PinsTheMask_AndShowsConfirmAndCancelWithTheFigures()
        {
            yield return NewGame();
            yield return OpenTerrain();
            var spot = ValidScreenSpot();
            yield return MouseTo(spot);
            Assert.Less(math.distance(MapAt(spot), Tool.Flatten.Centre), 0.5f, "the unpinned mask follows the cursor");
            yield return MouseClick(spot);
            Assert.AreEqual(TerrainEditorState.Pinned, Tool.State, "a click pins");
            var plan = Tool.Flatten.Plan;
            Assert.IsNotNull(plan);
            Assert.Less(math.distance(MapAt(spot), plan.Centre), 1.5f, $"the plan sits on the 2 m sample grid: pinned at {plan.Centre}, clicked {MapAt(spot)} (screen {spot}), state {Tool.State}");
            Assert.AreEqual(DisplayStyle.Flex, Tool.StepBar.Root.resolvedStyle.display, "the step bar shows");
            StringAssert.StartsWith("16 × 16 m · " + TerrainEditText.FlatHeightText(plan.FlatHeight) + " · Earth moved: ", Tool.StepBar.Figures);
            Assert.IsTrue(Tool.StepBar.ConfirmButton.enabledSelf, "Confirm is enabled");
            Assert.AreEqual(DisplayStyle.Flex, Tool.StepBar.CancelButton.resolvedStyle.display);
            Assert.AreEqual(DisplayStyle.None, Tool.StepBar.BackButton.resolvedStyle.display, "no Back in the editor");
            Assert.IsTrue(Tool.Flatten.Preview.IsShowing, "the flattened ground is previewed");

            var other = ValidScreenSpot(spot);
            yield return MouseTo(other);
            Assert.Less(math.distance(MapAt(spot), Tool.Flatten.Centre), 0.5f, "a pinned mask no longer follows the cursor");
        }

        [UnityTest]
        public IEnumerator ATap_MovesThePin_AndADragElsewhereMovesTheCamera()
        {
            yield return NewGame();
            yield return OpenTerrain();
            var first = ValidScreenSpot();
            yield return Tap(first);
            Assert.AreEqual(TerrainEditorState.Pinned, Tool.State, "a tap pins");
            var second = ValidScreenSpot(first);
            yield return Tap(second);
            Assert.AreEqual(TerrainEditorState.Pinned, Tool.State);
            var pinned = Tool.Flatten.Centre;
            Assert.Less(math.distance(MapAt(second), pinned), 0.5f, "a tap elsewhere moves the pin");

            // A drag away from the square moves the camera; the mask stays.
            var focus = Rig.TargetView.Focus;
            var away = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (Vector2.Distance(away, second) < Screen.height * 0.2f)
            {
                away = new Vector2(Screen.width * 0.25f, Screen.height * 0.5f);
            }

            yield return TouchDrag(away, away + new Vector2(Screen.height * 0.15f, 0f));
            Assert.Greater(math.distance(focus, Rig.TargetView.Focus), 1f, "the camera moved");
            Assert.AreEqual(pinned, Tool.Flatten.Centre, "the mask stayed pinned where it was");
            Assert.AreEqual(TerrainEditorState.Pinned, Tool.State);
        }

        [UnityTest]
        public IEnumerator ADragOnTheSquare_MovesIt_AndNotTheCamera()
        {
            yield return NewGame();
            yield return OpenTerrain();
            Tool.Resize(5); // a bigger square is easier to grab
            var spot = ValidScreenSpot();
            yield return Tap(spot);
            var start = Tool.Flatten.Centre;
            var focus = Rig.TargetView.Focus;
            yield return TouchDrag(spot, spot + new Vector2(Screen.height * 0.05f, 0f));
            Assert.Greater(math.distance(start, Tool.Flatten.Centre), 1f, "the square moved");
            Assert.Less(math.distance(focus, Rig.TargetView.Focus), 0.01f, "the camera did not");
            Assert.AreEqual(TerrainEditorState.Pinned, Tool.State);
            Assert.IsFalse(BuildPointer.Claimed, "the claim ends with the drag");
        }

        [UnityTest]
        public IEnumerator Cancel_LeavesNoTrace()
        {
            yield return NewGame();
            yield return OpenTerrain();
            Tool.Resize(3);
            var heights = (float[])Session.Field.Heights.Clone();
            var instances = Loader.Terrains.Sum(t => t.terrainData.treeInstanceCount);
            var spot = ValidScreenSpot();
            yield return Tap(spot);
            Assert.AreEqual(TerrainEditorState.Pinned, Tool.State);
            Click(Tool.StepBar.CancelButton);
            yield return null;
            Assert.AreEqual(TerrainEditorState.Following, Tool.State, $"Cancel unpins (cancel at {Tool.StepBar.CancelButton.worldBound})");
            Assert.IsTrue(Tool.IsActive);
            CollectionAssert.AreEqual(heights, Session.Field.Heights, "the ground is as before");
            Assert.AreEqual(instances, Loader.Terrains.Sum(t => t.terrainData.treeInstanceCount), "the trees and rocks are as before");
            Assert.AreEqual(0, Session.Flattens.Count);
            Assert.IsFalse(Tool.Flatten.Preview.IsShowing, "no preview");
            Assert.AreEqual(0, Loader.Trees.HighlightedCount, "no highlight");
            Assert.IsTrue(Tool.Flatten.Mask.IsShowing, "the mask follows the pointer again");
        }

        [UnityTest]
        public IEnumerator Confirm_Flattens_Unpins_AndKeepsTheEditorOpen()
        {
            yield return NewGame();
            yield return OpenTerrain();
            var spot = ValidScreenSpot();
            yield return Tap(spot);
            var plan = Tool.Flatten.Plan;
            Click(Tool.StepBar.ConfirmButton);
            yield return null;
            Assert.AreEqual(1, Session.Flattens.Count, "the flatten was applied");
            Assert.AreEqual(plan.FlatHeight, Session.Field.AltitudeAt(plan.Centre.x, plan.Centre.y), 0.05f, "the ground is flat there");
            Assert.AreEqual(TerrainEditorState.Following, Tool.State, "unpinned");
            Assert.IsTrue(Tool.IsActive, "the editor stays open");
            Assert.IsFalse(Hud.BuildMenu.BuildButtonVisible);
            Assert.IsTrue(Tool.Flatten.Mask.IsShowing);

            // Enter confirms too.
            var next = ValidScreenSpot(spot);
            yield return Tap(next);
            Assert.AreEqual(TerrainEditorState.Pinned, Tool.State);
            _input.PressAndRelease(_keyboard.enterKey);
            yield return null;
            yield return null;
            Assert.AreEqual(2, Session.Flattens.Count, "Enter confirms");
        }

        [UnityTest]
        public IEnumerator AMaskOverALift_SaysALiftIsInTheWay_AndConfirmIsDisabled()
        {
            yield return NewGame();
            var session = Session;
            var field = session.Field;
            TowLinePlan line = null;
            for (var z = 400f; z < field.DepthMetres - 400f && line == null; z += 150f)
            {
                for (var x = 400f; x < field.WidthMetres - 400f && line == null; x += 150f)
                {
                    var candidate = session.PlanTowLine(TowLiftCatalogue.TBar, new float2(x, z), new float2(x, z + 300f));
                    if (candidate.IsValid)
                    {
                        line = candidate;
                    }
                }
            }

            Assert.IsNotNull(line, "a valid T-bar line on the base map");
            session.DebugInvent(Mogul.Simulation.Research.ResearchCatalogue.TBarLiftId); // the T-bar needs research (game-play-research-panel)
            Assert.IsTrue(new BuildTowLiftCommand(TowLiftCatalogue.TBarId, line.Request.Base, line.Request.Top).Execute(session).Built);
            yield return OpenTerrain();
            Tool.Pin(line.Request.Base);
            Assert.AreEqual(TerrainEditorState.Pinned, Tool.State);
            CollectionAssert.Contains(Tool.Flatten.Issues, FlattenIssue.LiftInTheWay);
            Assert.AreEqual("A lift is in the way.", Tool.StepBar.Reason);
            Assert.IsFalse(Tool.StepBar.ConfirmButton.enabledSelf, "Confirm is disabled");
            Assert.IsFalse(Tool.Flatten.Mask.IsValidStyle);
            Assert.IsTrue(Tool.Flatten.Mask.Dashed && Tool.Flatten.Mask.Hatched, "invalid by its outline, not only colour");
            Tool.Confirm();
            Assert.AreEqual(0, session.Flattens.Count, "nothing is applied");
        }

        [UnityTest]
        public IEnumerator EscapeTwice_UnpinsAndThenCloses_AndTheWheelZoomsAgain()
        {
            yield return NewGame();
            yield return OpenTerrain();
            var spot = ValidScreenSpot();
            yield return Tap(spot);
            Assert.AreEqual(TerrainEditorState.Pinned, Tool.State);
            yield return Escape();
            Assert.AreEqual(TerrainEditorState.Following, Tool.State, "the first Escape unpins");
            Assert.IsTrue(Tool.IsActive);
            yield return Escape();
            Assert.IsFalse(Tool.IsActive, "the second Escape closes the editor");
            Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible, "the Build button is back");
            Assert.IsFalse(BuildPointer.ScrollClaimed, "the wheel is released");

            var centre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            yield return MouseTo(centre);
            var distance = Rig.TargetView.Distance;
            _input.Set(_mouse.scroll, new Vector2(0f, 1f), queueEventOnly: true);
            yield return null;
            yield return null;
            Assert.Less(Rig.TargetView.Distance, distance - 1f, "the wheel zooms the camera again");
        }

        [UnityTest]
        public IEnumerator Close_EndsTheEditor_AndBringsBackTheBuildButton()
        {
            yield return NewGame();
            yield return OpenTerrain();
            Click(Tool.Panel.CloseButton);
            yield return null;
            Assert.IsFalse(Tool.IsActive);
            Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible);
            Assert.IsFalse(BuildPointer.ScrollClaimed);
            Assert.IsNull(Object.FindAnyObjectByType<FlattenMaskView>(), "the mask is gone");
            Assert.IsNull(Object.FindAnyObjectByType<FlattenPreview>(), "and so is the preview");
        }
    }
}
