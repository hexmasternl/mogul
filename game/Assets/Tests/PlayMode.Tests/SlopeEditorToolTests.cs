using System.Collections;
using System.Diagnostics;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Slopes;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Viewing;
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
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// Draw slope in the Game scene (game-play-slope-creator tasks 5.1–7.1): the option registration, the zone and
    /// shape steps by mouse, touch and keyboard, the step bar, the preview, the built strip, the floating spent amount
    /// and an end-to-end build from a T-bar's top to its base with save and continue.
    /// </summary>
    public sealed class SlopeEditorToolTests : SaveFixture
    {
        /// <summary>The frame budget for a drag replan, the same as the flatten tool's (TerrainEditProfilingTests).</summary>
        public const double DragBudgetMs = 8.0;

        private InputTestFixture _input;
        private Mouse _mouse;
        private Touchscreen _touch;
        private Keyboard _keyboard;

        [TearDown]
        public void ResetInput()
        {
            _input?.TearDown();
            _input = null;
            CurrentGame.Changed -= HoldTheClock;
        }

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static TerrainEditorTool Tool => Object.FindAnyObjectByType<TerrainEditorTool>();

        private static DrawSlopeOption Slope => Tool.Slope;

        private static CameraRig Rig => Object.FindAnyObjectByType<CameraRig>();

        private static void HoldTheClock(GameSession session)
        {
            if (SimulationRunner.Current != null)
            {
                SimulationRunner.Current.GameSpeed = 0f;
            }
        }

        private IEnumerator StartGame(bool fileSaves = false)
        {
            _input = new InputTestFixture();
            _input.Setup();
            _touch = InputSystem.AddDevice<Touchscreen>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            if (fileSaves)
            {
                Boot(catalog: new FileSaveCatalog());
            }
            else
            {
                Boot();
            }

            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitForGameScene();
            yield return WaitFor(() => Hud != null && Hud.BuildMenu != null && Tool != null, "the HUD and the terrain editor");
            HoldTheClock(Game);
            CurrentGame.Changed += HoldTheClock;
            Game.InPlayArea = _ => true;
            Game.BalanceTaler = 5_000_000;
        }

        private static IEnumerator OpenTerrain()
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
        }

        private IEnumerator MouseTo(Vector2 screen)
        {
            _input.Move(_mouse.position, screen, queueEventOnly: true);
            yield return null;
            yield return null;
        }

        private IEnumerator Tap(Vector2 screen)
        {
            _input.BeginTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
            _input.EndTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
            yield return null;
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

        private IEnumerator Key(KeyControl key)
        {
            _input.PressAndRelease(key);
            yield return null;
            yield return null;
        }

        /// <summary>The screen point of the terrain at <paramref name="map"/> (the terrain collider's height, as the tool's rays see it).</summary>
        private static Vector2 ScreenOf(float2 map)
        {
            var world = new Vector3(map.x, Game.Field.AltitudeAt(map.x, map.y), map.y);
            foreach (var hit in Physics.RaycastAll(new Ray(new Vector3(map.x, 20000f, map.y), Vector3.down), 40000f))
            {
                if (hit.collider is TerrainCollider)
                {
                    world = hit.point;
                    break;
                }
            }

            var s = Tool.Camera.WorldToScreenPoint(world);
            return new Vector2(s.x, s.y);
        }

        private static bool SafeOnScreen(Vector2 s) =>
            s.x > Screen.width * 0.2f && s.x < Screen.width * 0.8f && s.y > Screen.height * 0.3f && s.y < Screen.height * 0.75f;

        /// <summary>
        /// A start and an end in view (away from the HUD), 120–350 m apart and downhill, where a straight slope of the
        /// default size is valid. The test camera stays where the Game scene puts it.
        /// </summary>
        private static (float2 Start, float2 End) FindSlopeSpot()
        {
            var session = Game;
            var field = session.Field;
            var points = new System.Collections.Generic.List<float2>();
            for (var y = 0.35f; y <= 0.72f; y += 0.0465f)
            {
                for (var x = 0.25f; x <= 0.75f; x += 0.05f)
                {
                    if (Tool.ScreenToMap(new Vector2(Screen.width * x, Screen.height * y), out var map))
                    {
                        points.Add(map);
                    }
                }
            }

            var tries = 0;
            foreach (var start in points.OrderByDescending(p => field.AltitudeAt(p.x, p.y)))
            {
                foreach (var end in points)
                {
                    var d = math.distance(start, end);
                    if (d < 120f || d > 350f || field.AltitudeAt(end.x, end.y) > field.AltitudeAt(start.x, start.y) - 12f)
                    {
                        continue;
                    }

                    if (session.SlopeNetwork.ZoneAt(start) != null || session.SlopeNetwork.ZoneAt(end) != null || ++tries > 400)
                    {
                        continue;
                    }

                    if (session.PlanSlope(new SlopeRequest(start, SlopeLimits.ZoneDefault, end, SlopeLimits.ZoneDefault)).IsValid)
                    {
                        return (start, end);
                    }
                }
            }

            Assert.Inconclusive($"no valid straight slope in view ({points.Count} ground points, {tries} plans)");
            return default;
        }

        /// <summary>The spot is found in the current view, so there is nothing to move (kept for readability).</summary>
        private static IEnumerator Frame(float2 start, float2 end)
        {
            yield return null;
        }
        /// <summary>Opens Draw slope over a valid spot and places both zones through the tool.</summary>
        private IEnumerator ToShapeStep()
        {
            var (start, end) = FindSlopeSpot();
            yield return Frame(start, end);
            yield return OpenTerrain();
            Tool.Pin(start);
            Tool.Pin(end);
            yield return null;
            Assert.AreEqual(3, Slope.Step, "both zones placed");
            Assert.IsTrue(Slope.Plan.IsValid, Slope.Reason);
        }

        // --- 5.1 ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator OpeningSlopes_SelectsDrawSlope_AndFlattenDiscardsTheSlopePreview()
        {
            yield return StartGame();
            yield return OpenTerrain();
            var tool = Tool;
            Assert.IsTrue(tool.IsActive);
            Assert.AreEqual(DrawSlopeOption.OptionId, tool.Options[0].Id, "Draw slope is first");
            Assert.AreEqual(FlattenSurfaceOption.OptionId, tool.Options[1].Id, "Flatten surface is second");
            Assert.IsNotNull(tool.Slope, "Draw slope is selected on open");
            Assert.IsTrue(tool.Panel.IsSelected(DrawSlopeOption.OptionId));
            Assert.AreEqual(Visibility.Visible, tool.Panel.SlopeCheck.resolvedStyle.visibility, "with a check mark");
            Assert.AreEqual(SlopeEditText.StartZoneTitle, tool.StepBar.Title);
            Assert.AreEqual("Zone 60 m", tool.Panel.SizeText);

            var (start, end) = FindSlopeSpot();
            tool.Pin(start);
            tool.Pin(end);
            yield return null;
            var view = tool.Slope.View;
            Assert.IsTrue(tool.Slope.ShowsSteepness, "the steepness overlay shows while drawing");
            Assert.IsTrue(view.StripShown, "a slope preview shows");

            Click(tool.Panel.FlattenOption);
            yield return null;
            yield return null;
            Assert.IsNotNull(tool.Flatten, "Flatten surface is selected");
            Assert.IsTrue(view == null, "the slope preview is gone");
            Assert.IsFalse(Mogul.Simulation.Viewing.MapOverlayService.Current.IsActive(Mogul.Simulation.Viewing.MapOverlayIds.Steepness),
                "the steepness overlay is gone");
            Assert.AreEqual(0, Game.SlopeNetwork.Slopes.Count, "nothing was built");

            Click(tool.Panel.SlopeOption);
            yield return null;
            Assert.AreEqual(1, tool.Slope.Step, "Draw slope starts again at step 1");
        }

        // --- 5.2 ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Zones_FollowTheMouse_ResizeByWheel_PlaceByTap_CheckEndBelowStart_AndGoBack()
        {
            yield return StartGame();
            var (start, end) = FindSlopeSpot();
            yield return Frame(start, end);
            yield return OpenTerrain();
            var startScreen = ScreenOf(start);
            var endScreen = ScreenOf(end);

            yield return MouseTo(startScreen);
            Assert.Less(math.distance(Slope.Preview.Centre, start), 3f, "the zone follows the cursor");
            Assert.IsTrue(BuildPointer.ScrollClaimed, "steps 1–2 own the wheel");
            var distance = Rig.TargetView.Distance;
            _input.Set(_mouse.scroll, new Vector2(0f, 1f), queueEventOnly: true);
            yield return null;
            yield return null;
            Assert.AreEqual(70f, Slope.ZoneDiameter, "one notch, one 10 m step");
            Assert.AreEqual("Zone 70 m", Tool.Panel.SizeText);
            Assert.AreEqual(distance, Rig.TargetView.Distance, 0.001f, "the camera does not zoom");
            Click(Tool.Panel.SmallerButton);
            yield return null;
            Assert.AreEqual(60f, Slope.ZoneDiameter, "Smaller");

            yield return Tap(startScreen);
            Assert.AreEqual(2, Slope.Step, "a tap places the start zone");
            Assert.AreEqual(SlopeEditText.EndZoneTitle, Tool.StepBar.Title);
            Assert.AreEqual(DisplayStyle.Flex, Tool.StepBar.BackButton.resolvedStyle.display, "Back shows from step 2");

            yield return Tap(startScreen);
            Assert.AreEqual(2, Slope.Step, "an end no lower than the start is refused");
            Assert.AreEqual(SlopeTexts.Issue(SlopeIssueKind.EndNotLower), Tool.StepBar.Reason);

            yield return Tap(endScreen);
            Assert.AreEqual(3, Slope.Step, "a tap places the end zone");
            Assert.IsFalse(BuildPointer.ScrollClaimed, "step 3 leaves the wheel to the camera");
            Assert.AreEqual("Width 30 m", Tool.Panel.SizeText);
            Assert.AreEqual(SlopeEditText.Narrower, Tool.Panel.SmallerButton.text);

            Click(Tool.StepBar.BackButton);
            yield return null;
            Assert.AreEqual(2, Slope.Step, "Back to the end zone");
            Click(Tool.StepBar.BackButton);
            yield return null;
            Assert.AreEqual(1, Slope.Step, "Back to the start zone");
        }

        [UnityTest]
        public IEnumerator Zones_ShowTheLiftTheyConnectTo_AndSnapToExistingZones()
        {
            yield return StartGame();
            var (top, bottom, liftId) = BuildTBar();
            yield return OpenTerrain();
            Tool.Follow(top);
            Assert.AreEqual(1, Slope.PreviewConnections.Count, "a start zone over the top exit connects");
            StringAssert.Contains("T-bar", Tool.StepBar.Figures);

            var request = SlopeBesideTBar(top, bottom);
            Game.BuildSlope(request);
            Assert.AreEqual(1, Game.SlopeNetwork.Slopes.Count, "a slope to snap to");
            Tool.Follow(request.StartCentre + new float2(5f, 5f));
            Assert.IsTrue(Slope.Preview.Joins, "the preview snaps to the existing zone");
            Assert.AreEqual(request.StartCentre, Slope.Preview.Centre);
            StringAssert.Contains(SlopeEditText.JoinedZone, Tool.StepBar.Figures);
            Assert.IsTrue(Game.SlopeNetwork.Zones.Any(z => z.ExitLifts.Contains(liftId)), "the network links the lift");
        }

        // --- 5.3 ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Shape_DragBends_SelectAndRemove_Width_Undo_AndPanAwayFromTheLine()
        {
            yield return StartGame();
            yield return ToShapeStep();
            var plan = Slope.Plan;
            var middle = plan.Profile.PointAt(plan.Length * 0.5f);
            var along = math.normalize(plan.Profile.PointAt(plan.Length * 0.5f + 5f) - middle);
            var side = new float2(-along.y, along.x);

            // Drag the line: a bend point.
            var target = middle + side * 35f;
            yield return TouchDrag(ScreenOf(middle), ScreenOf(target));
            Assert.AreEqual(1, Slope.Bends.Count, "a drag on the line adds a bend point");
            Assert.Less(math.distance(Slope.Bends[0], target), 6f, "where the drag ended");
            Assert.IsNotNull(Slope.Estimate, "replanned in full on release");

            // Drag the bend point: it moves.
            var moved = middle + side * 20f;
            yield return TouchDrag(ScreenOf(Slope.Bends[0]), ScreenOf(moved));
            Assert.AreEqual(1, Slope.Bends.Count, "still one bend point");
            Assert.Less(math.distance(Slope.Bends[0], moved), 6f, "the bend point moved");

            // Tap it, then Remove point.
            yield return Tap(ScreenOf(Slope.Bends[0]));
            Assert.AreEqual(0, Slope.Selected, "a tap selects the bend point");
            Assert.IsTrue(Tool.ActionButtons["slope-remove-point"].enabledSelf, "Remove point is enabled");
            Click(Tool.ActionButtons["slope-remove-point"]);
            yield return null;
            Assert.AreEqual(0, Slope.Bends.Count, "Remove point");

            // Wider, then Undo.
            Click(Tool.Panel.LargerButton);
            yield return null;
            Assert.AreEqual(35f, Slope.Width, "Wider: 5 m");
            Assert.AreEqual("Width 35 m", Tool.Panel.SizeText);
            Click(Tool.ActionButtons["slope-undo"]);
            yield return null;
            Assert.AreEqual(30f, Slope.Width, "Undo the width");
            Click(Tool.ActionButtons["slope-undo"]);
            yield return null;
            Assert.AreEqual(1, Slope.Bends.Count, "Undo the removal");

            // A drag away from the line pans the camera.
            var focus = Rig.TargetView.Focus;
            // Off the line and in the middle of the screen, clear of the side panels (the free camera starts on another view).
            var away = middle + side * 160f;
            foreach (var metres in new[] { 160f, -160f, 100f, -100f, 70f, -70f })
            {
                var s = ScreenOf(middle + side * metres);
                if (s.x > Screen.width * 0.2f && s.x < Screen.width * 0.7f && s.y > Screen.height * 0.25f && s.y < Screen.height * 0.75f)
                {
                    away = middle + side * metres;
                    break;
                }
            }

            yield return TouchDrag(ScreenOf(away), ScreenOf(away) + new Vector2(Screen.width * 0.1f, 0f));
            Assert.AreEqual(1, Slope.Bends.Count, "no bend point from a pan");
            Assert.Greater(math.distance(focus, Rig.TargetView.Focus), 1f, "the camera panned");
        }

        // --- 5.4 ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator StepBar_ShowsEverythingWithoutHover_AndEveryControlIs44Px_At720p()
        {
            yield return StartGame();
            var texture = UseScreenSize(1280, 720);
            yield return null;
            yield return ToShapeStep();
            yield return null;
            yield return null;
            var bar = Tool.StepBar;
            Assert.AreEqual(SlopeEditText.ShapeTitle, bar.Title);
            StringAssert.Contains("Length", bar.Figures);
            StringAssert.Contains("Steepest", bar.Figures);
            Assert.AreEqual(DisplayStyle.Flex, Tool.DifficultyLabel.resolvedStyle.display, "the difficulty shows");
            var colour = Slope.Plan.Profile.Colour;
            Assert.AreEqual(SlopeEditText.DifficultyText(colour), Tool.DifficultyLabel.text, "swatch icon and name");
            Assert.IsTrue(Tool.DifficultyLabel.ClassListContains("slope-difficulty--" + colour.ToString().ToLowerInvariant()));
            StringAssert.Contains("slope", bar.PriceText, "the cost parts");
            Assert.IsTrue(bar.IsValid, "Confirm is enabled");

            var controls = new[]
            {
                bar.BackButton, bar.ConfirmButton, bar.CancelButton, Tool.ActionButtons["slope-undo"], Tool.ActionButtons["slope-remove-point"],
                Tool.Panel.SlopeOption, Tool.Panel.FlattenOption, Tool.Panel.SmallerButton, Tool.Panel.LargerButton, Tool.Panel.CloseButton,
            };
            foreach (var button in controls)
            {
                Assert.AreEqual(DisplayStyle.Flex, button.resolvedStyle.display, $"{button.name} shows");
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} width {button.layout}");
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} height {button.layout}");
                Assert.IsFalse(string.IsNullOrEmpty(button.text) && button.childCount == 0, $"{button.name} has a visible label");
            }

            texture.Release();
        }

        // --- 5.5 ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Keyboard_Brackets_MinusEquals_CtrlZ_Enter_AndEscape()
        {
            yield return StartGame();
            var (start, end) = FindSlopeSpot();
            yield return Frame(start, end);
            yield return OpenTerrain();

            yield return Key(_keyboard.leftBracketKey);
            Assert.AreEqual(50f, Slope.ZoneDiameter, "[ smaller zone");
            yield return Key(_keyboard.rightBracketKey);
            Assert.AreEqual(60f, Slope.ZoneDiameter, "] larger zone");

            Tool.Pin(start);
            Tool.Pin(end);
            yield return null;
            yield return Key(_keyboard.equalsKey);
            Assert.AreEqual(35f, Slope.Width, "= wider");
            yield return Key(_keyboard.minusKey);
            Assert.AreEqual(30f, Slope.Width, "- narrower");

            _input.Press(_keyboard.leftCtrlKey);
            yield return null;
            _input.PressAndRelease(_keyboard.zKey);
            yield return null;
            _input.Release(_keyboard.leftCtrlKey);
            yield return null;
            Assert.AreEqual(35f, Slope.Width, "Ctrl+Z undoes the last change");

            yield return Key(_keyboard.escapeKey);
            Assert.AreEqual(2, Slope.Step, "Escape goes back a step");
            Tool.Pin(end);
            Assert.AreEqual(3, Slope.Step);
            Assert.IsTrue(Slope.CanConfirm, Slope.Reason);
            yield return Key(_keyboard.enterKey);
            Assert.AreEqual(1, Game.SlopeNetwork.Slopes.Count, "Enter builds the slope");
            Assert.AreEqual(1, Slope.Step, "drawing starts again");

            yield return Key(_keyboard.escapeKey);
            Assert.IsFalse(Tool.IsActive, "Escape at step 1 closes the editor");
        }

        // --- 6.1–6.3 -----------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Preview_IsDrawnWithoutColliders_BuiltStripFollowsTheGround_AndTheSpentAmountFloatsAway()
        {
            yield return StartGame();
            yield return ToShapeStep();
            var view = Slope.View;
            Assert.IsTrue(view.StripShown, "the white strip with its mask shows");
            Assert.IsTrue(Slope.ShowsSteepness, "the steepness overlay shows while drawing");
            Assert.AreEqual(0, view.GetComponentsInChildren<Collider>(true).Length, "the preview has no colliders");
            Assert.IsTrue(view.GetComponentsInChildren<Transform>(true).All(t => t.gameObject.layer == 2), "Ignore Raycast layer");
            var middle = Slope.Plan.Profile.PointAt(Slope.Plan.Length * 0.5f);
            Assert.IsTrue(Tool.ScreenToMap(ScreenOf(middle), out var hit), "camera rays reach the ground through the preview");
            Assert.Less(math.distance(hit, middle), 3f);

            var before = Game.BalanceTaler;
            var quote = Slope.Quote;
            Click(Tool.StepBar.ConfirmButton);
            yield return null;
            Assert.AreEqual(1, Game.SlopeNetwork.Slopes.Count, "Confirm builds");
            Assert.AreEqual(before - quote.TotalTaler, Game.BalanceTaler, "the quote is charged");
            Assert.IsFalse(view.StripShown, "the preview is cleared");
            var slope = Game.SlopeNetwork.Slopes[0];

            var network = Object.FindAnyObjectByType<SlopeNetworkView>();
            Assert.IsNotNull(network, "built slopes have a renderer");
            Assert.IsTrue(network.Strips.ContainsKey(slope.Id), "the slope is drawn");
            var mesh = network.Strips[slope.Id].sharedMesh;
            var field = Game.Field;
            foreach (var v in mesh.vertices.Where((_, i) => i % 7 == 0))
            {
                var ground = Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(field.AltitudeAt(v.x, v.z));
                Assert.AreEqual(ground + SlopeNetworkView.Raise, v.y, 0.6f, "the strip lies on the smoothed ground");
                Assert.Greater(v.y, ground, "above it, no z-fighting");
            }

            Assert.AreEqual(1, Slope.Floating.Count, "the spent amount floats");
            var label = Slope.Floating[0].Label;
            Assert.AreEqual(FloatingSpentAmount.Text(quote.TotalTaler), label.text);
            Assert.AreEqual(PickingMode.Ignore, label.pickingMode, "it takes no input");
            Assert.IsNotNull(label.panel, "on screen");
            var until = Time.realtimeSinceStartup + FloatingSpentAmount.Duration + 0.5f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            Assert.AreEqual(0, Slope.Floating.Count, "gone after 2 s");
            Assert.IsNull(label.panel, "removed from the UI");
        }

        // --- game-play-piste-lift-connections 4.1 ------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Preview_MarksOfficialPointsAndEndSections_AndTheyMoveWhenTheEndZoneIsResized()
        {
            yield return StartGame();
            yield return ToShapeStep();
            var view = Slope.View;
            Assert.IsTrue(view.SectionsShown, "official points and end sections are marked from step 3 on");
            StringAssert.Contains(SlopeEditText.LiftCrossingAllowed, Slope.Figures, "the legend names the end sections");
            StringAssert.Contains(SlopeEditText.KeepClearOfLifts, Slope.Figures, "and the middle section");
            var sections = Slope.Plan.Sections;
            Assert.AreEqual(SlopeLimits.ZoneDefault * 0.5f, sections.OfficialStart, 0.6f, "the official start lies on the start zone's edge");
            var endBefore = view.OfficialEndShown;
            var end = Slope.EndZone.Centre;

            Slope.Back();
            Slope.Resize(2);
            Tool.Pin(end);
            yield return null;
            Assert.AreEqual(3, Slope.Step);
            Assert.AreEqual(SlopeLimits.ZoneDefault + 2f * SlopeLimits.ZoneStep, Slope.EndZone.Diameter, 0.01f);
            Assert.Greater(math.distance(view.OfficialEndShown, endBefore), 5f, "the official end mark moved up the line");
            Assert.Greater(math.distance(view.OfficialEndShown, end), math.distance(endBefore, end), "further from the end zone's centre");
        }

        // --- game-play-piste-lift-connections 4.2 ------------------------------------------------------------------
        // Driven only by what touch offers: taps, press-and-drag, and the on-screen Smaller/Larger and Undo buttons.

        /// <summary>A map point inside a placed zone but off the centre line (sideways from the line's direction).</summary>
        private static float2 InsideZoneOffTheLine(float2 centre, float2 other, float diameter)
        {
            var along = math.normalize(other - centre);
            return centre + new float2(along.y, -along.x) * (diameter * 0.35f);
        }

        private void DragZoneHandle(float2 from, float2 to, int steps = 8)
        {
            Assert.IsTrue(Slope.TryGrab(from, 4f), "the press lands on the zone handle");
            for (var i = 1; i <= steps; i++)
            {
                Slope.Drag(math.lerp(from, to, i / (float)steps));
            }

            Slope.Release(to);
        }

        [UnityTest]
        public IEnumerator ZoneEdit_MoveStartOntoATBar_ConnectsAndUndoPutsItBack()
        {
            yield return StartGame();
            var (top, bottom, liftId) = BuildTBar();
            var along = math.normalize(top - bottom);
            var right = new float2(along.y, -along.x);
            yield return OpenTerrain();
            var start = top + right * 110f;
            var end = bottom + right * 110f;
            Tool.Pin(start);
            Tool.Pin(end);
            yield return null;
            if (Slope.Step != 3)
            {
                Assert.Inconclusive("no room beside the T-bar for the test slope");
            }

            Slope.Tap(InsideZoneOffTheLine(start, end, Slope.StartZone.Diameter), 4f);
            Assert.AreEqual(1, Slope.SelectedZone, "a tap inside the start zone, off the line, selects it");
            Assert.IsTrue(Slope.View.ZoneHandleShown.HasValue, "with a centre handle");
            Assert.AreEqual(SlopeEditText.Smaller, Slope.SmallerLabel, "the size buttons now work on the zone");

            var exit = Game.LiftEnds().First(e => e.LiftId == liftId);
            DragZoneHandle(start, exit.Exit);
            yield return null;
            Assert.Less(math.distance(Slope.StartZone.Centre, exit.Exit), 1f, "the zone followed the drag");
            Assert.AreEqual(Slope.StartZone.Centre, Slope.Plan.ControlPoints[0], "the line's top end follows the zone");
            StringAssert.Contains(SlopeEditText.ConnectedText(exit.Name), Slope.Figures);

            Assert.IsTrue(Slope.CanUndo);
            Slope.Undo();
            yield return null;
            Assert.Less(math.distance(Slope.StartZone.Centre, start), 0.01f, "Undo puts the zone back");
            Assert.AreEqual(start, Slope.Plan.ControlPoints[0], "and the top of the line");
        }

        [UnityTest]
        public IEnumerator ZoneEdit_JoinedZone_HasNoHandleAndSaysShared()
        {
            yield return StartGame();
            var (start, end) = FindSlopeSpot();
            Assert.IsTrue(Game.BuildSlope(new SlopeRequest(start, SlopeLimits.ZoneDefault, end, SlopeLimits.ZoneDefault)).Built);
            var along = math.normalize(end - start);
            var right = new float2(along.y, -along.x);
            yield return OpenTerrain();
            Tool.Pin(start); // snaps to the built zone
            var placed = false;
            foreach (var side in new[] { 90f, -90f, 130f, -130f })
            {
                Tool.Pin(end + right * side);
                yield return null;
                if (Slope.Step == 3)
                {
                    placed = true;
                    break;
                }
            }

            if (!placed)
            {
                Assert.Inconclusive("no second end for a slope from the built zone");
            }

            Assert.IsTrue(Slope.StartZone.Joins);
            Slope.Tap(InsideZoneOffTheLine(Slope.StartZone.Centre, Slope.EndZone.Centre, Slope.StartZone.Diameter), 4f);
            Assert.AreEqual(1, Slope.SelectedZone);
            Assert.IsFalse(Slope.View.ZoneHandleShown.HasValue, "a joined zone shows no move handle");
            StringAssert.Contains(SlopeEditText.SharedZone, Slope.Figures, "the step bar says the zone is shared");
            var diameter = Slope.StartZone.Diameter;
            Tool.Larger();
            Assert.AreEqual(diameter, Slope.StartZone.Diameter, "and it cannot be resized");
        }

        [UnityTest]
        public IEnumerator ZoneEdit_EndDraggedAboveTheStart_StopsAtItsLastValidPlace()
        {
            yield return StartGame();
            yield return ToShapeStep();
            var start = Slope.StartZone.Centre;
            var end = Slope.EndZone.Centre;
            Slope.Tap(InsideZoneOffTheLine(end, start, Slope.EndZone.Diameter), 4f);
            Assert.AreEqual(2, Slope.SelectedZone);

            var mid = math.lerp(end, start, 0.2f);
            Assert.IsTrue(Slope.TryGrab(end, 4f));
            Slope.Drag(mid);
            Slope.Drag(start + (start - end) * 0.1f);
            Slope.Release(start);
            yield return null;
            Assert.Less(math.distance(Slope.EndZone.Centre, mid), 0.01f, "the zone stopped at its last place below the start");
            Assert.AreEqual(SlopeTexts.Issue(SlopeIssueKind.EndNotLower), Slope.Reason);
        }

        [UnityTest]
        public IEnumerator ZoneEdit_LargerTwiceOnThePlacedEndZone_MovesTheOfficialEndAndThePrice()
        {
            yield return StartGame();
            yield return ToShapeStep();
            var before = Slope.Plan.Sections.OfficialEnd;
            Slope.Tap(InsideZoneOffTheLine(Slope.EndZone.Centre, Slope.StartZone.Centre, Slope.EndZone.Diameter), 4f);
            Assert.AreEqual(2, Slope.SelectedZone);
            Tool.Larger();
            Tool.Larger();
            yield return null;
            Assert.AreEqual(SlopeLimits.ZoneDefault + 2f * SlopeLimits.ZoneStep, Slope.EndZone.Diameter, 0.01f);
            Assert.AreEqual(before - 2f * SlopeLimits.ZoneStep * 0.5f, Slope.Plan.Sections.OfficialEnd, 1f, "the official end moves up the line");
            Assert.IsNotNull(Slope.Estimate, "the price is worked out again");
            Slope.Undo();
            Assert.AreEqual(SlopeLimits.ZoneDefault + SlopeLimits.ZoneStep, Slope.EndZone.Diameter, 0.01f, "Undo takes back one resize");
        }

        // --- game-play-piste-lift-connections 3.3 ------------------------------------------------------------------

        [UnityTest]
        public IEnumerator SharedZone_IsDrawnOnceAsSlopeSnow()
        {
            yield return StartGame();
            var (start, end) = FindSlopeSpot();
            var first = Game.BuildSlope(new SlopeRequest(start, SlopeLimits.ZoneDefault, end, SlopeLimits.ZoneDefault));
            Assert.IsTrue(first.Built, string.Join(", ", first.Estimate.Plan.Issues.Select(i => i.Text)));
            var shared = Game.SlopeNetwork.FindZone(first.Slope.StartZoneId);

            var along = math.normalize(end - start);
            var right = new float2(along.y, -along.x);
            SlopeBuildResult second = null;
            foreach (var side in new[] { 90f, -90f, 130f, -130f, 60f, -60f })
            {
                var other = end + right * side;
                var result = Game.BuildSlope(new SlopeRequest(shared.Centre, shared.Diameter, other, SlopeLimits.ZoneDefault, null, SlopeLimits.WidthDefault, shared.Id));
                if (result.Built)
                {
                    second = result;
                    break;
                }
            }

            if (second == null)
            {
                Assert.Inconclusive("no second slope from the shared zone fits on the base map");
            }

            yield return null;
            var view = Object.FindAnyObjectByType<SlopeNetworkView>();
            Assert.IsNotNull(view, "built slopes have a renderer");
            Assert.AreEqual(3, view.Zones.Count, "three zones: one shared start and two ends");
            Assert.IsTrue(view.Zones.ContainsKey(shared.Id), "the shared zone is drawn");
            Assert.AreEqual(1, view.GetComponentsInChildren<MeshFilter>().Count(f => f.name == "Zone " + shared.Id), "drawn once");
            var material = view.Zones[shared.Id].GetComponent<MeshRenderer>().sharedMaterial;
            Assert.IsNotNull(material, "the zone has a material");
            Assert.AreEqual("Mogul/SlopeSnow", material.shader.name, "slope snow: the terrain's snow colour and lighting (game-play-slope-snow-markers 1.1)");
            Assert.AreEqual("Opaque", material.GetTag("RenderType", false), "opaque, so overlaps show no doubled brightness");
            Assert.AreSame(material, view.Strips[first.Slope.Id].GetComponent<MeshRenderer>().sharedMaterial, "strips and zones share the material");
            var mesh = view.Zones[shared.Id].sharedMesh;
            Assert.Greater(mesh.vertexCount, 48, "the disc has inner rings that follow the ground");
            var field = Game.Field;
            foreach (var v in mesh.vertices.Where((_, i) => i % 11 == 0))
            {
                var ground = Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(field.AltitudeAt(v.x, v.z));
                Assert.AreEqual(ground + SlopeNetworkView.Raise, v.y, 0.6f, "the zone lies on the ground");
            }
        }

        // --- 7.1 ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator EndToEnd_TBarTopToBase_Confirm_Balance_Trees_Network_SaveAndContinue_AndDragWithinBudget()
        {
            yield return StartGame(fileSaves: true);
            var (top, bottom, liftId) = BuildTBar();
            var request = SlopeBesideTBar(top, bottom);
            yield return OpenTerrain();

            for (var d = SlopeLimits.ZoneDefault; d < request.StartDiameter; d += SlopeLimits.ZoneStep)
            {
                Click(Tool.Panel.LargerButton);
                yield return null;
            }

            Tool.Pin(request.StartCentre);
            Tool.Pin(request.EndCentre);
            yield return null;
            Assert.AreEqual(3, Slope.Step);
            Assert.AreEqual(request.StartDiameter, Slope.StartZone.Diameter);

            // Profile the drag preview: a coarse replan per drag step.
            var plan = Slope.Plan;
            var middle = plan.Profile.PointAt(plan.Length * 0.5f);
            Assert.IsTrue(Slope.TryGrab(middle, 6f), "the line can be grabbed");
            var bend = request.BendPoints.Count > 0 ? request.BendPoints[0] : middle;
            var worst = 0.0;
            const int drags = 20;
            for (var i = 0; i < drags; i++)
            {
                var at = math.lerp(middle, bend, (i + 1) / (float)drags);
                var one = Stopwatch.StartNew();
                Slope.Drag(at);
                one.Stop();
                worst = math.max(worst, one.Elapsed.TotalMilliseconds);
            }

            Slope.Release(bend);
            UnityEngine.Debug.Log($"[slope profiling] drag replan worst {worst:0.00} ms over {drags} drags (budget {DragBudgetMs} ms)");
            Assert.Less(worst, DragBudgetMs * 2, "the worst drag step stays near the frame budget");
            yield return null;

            Assert.IsTrue(Slope.CanConfirm, Slope.Reason);
            var estimate = Slope.Estimate;
            var balance = Game.BalanceTaler;
            var treesBefore = Game.RemovedTrees.Count();
            Tool.Confirm(); // the drags above went straight to the option, so the step bar was not refreshed
            yield return null;

            Assert.AreEqual(1, Game.SlopeNetwork.Slopes.Count, "the slope is built");
            Assert.AreEqual(balance - estimate.Quote.TotalTaler, Game.BalanceTaler, "balance");
            Assert.AreEqual(treesBefore + estimate.Trees.Count(), Game.RemovedTrees.Count(), "the trees in the way are cleared");
            var slope = Game.SlopeNetwork.Slopes[0];
            var startZone = Game.SlopeNetwork.FindZone(slope.StartZoneId);
            var endZone = Game.SlopeNetwork.FindZone(slope.EndZoneId);
            CollectionAssert.Contains(startZone.ExitLifts, liftId, "the start zone takes skiers off the T-bar");
            CollectionAssert.Contains(endZone.EntranceLifts, liftId, "the end zone feeds the T-bar");
            var length = slope.Length;
            var colour = slope.Colour;
            var heights = (float[])Game.Field.Heights.Clone();

            // Main menu (saves first), then Continue.
            Tool.End();
            yield return ClickMainMenu();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene, "the main menu", 1200);
            yield return null;
            Click(Q("continue"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();
            yield return null;

            Assert.AreEqual(1, Game.SlopeNetwork.Slopes.Count, "the slope is saved");
            var loaded = Game.SlopeNetwork.Slopes[0];
            Assert.AreEqual(length, loaded.Length, 0.5f);
            Assert.AreEqual(colour, loaded.Colour);
            CollectionAssert.Contains(Game.SlopeNetwork.FindZone(loaded.StartZoneId).ExitLifts, liftId, "connections are rebuilt");
            CollectionAssert.AreEqual(heights, Game.Field.Heights, "the smoothed ground");
            yield return null;
            var network = Object.FindAnyObjectByType<SlopeNetworkView>();
            Assert.IsNotNull(network);
            Assert.IsTrue(network.Strips.ContainsKey(loaded.Id), "the loaded slope is drawn");
        }

        // --- game-play-piste-lift-connections 7.1 ------------------------------------------------------------------

        /// <summary>
        /// game-play-piste-lift-connections 7.1: a T-bar with a slope whose start zone covers the top station and whose
        /// end zone covers the base station; expert guests from a hotel by the base ski the loop for 30 game minutes and
        /// nobody gets stuck. The visitors glide through both zones on their way between the lift and the run.
        /// </summary>
        [UnityTest]
        public IEnumerator Connections_TBarLoopWithZonesOverBothStations_ThirtyMinutesWithVisitors_NobodyStuck()
        {
            yield return StartGame();
            var session = Game;
            session.Ledger.Set(500_000_000);
            session.Maintenance.BreakdownScale = 0;
            var (top, bottom, liftId) = BuildTBar();
            var request = SlopeBesideTBar(top, bottom);
            var built = session.BuildSlope(request);
            Assert.IsTrue(built.Built, "the slope is built");
            var slope = built.Slope;
            var startZone = session.SlopeNetwork.FindZone(slope.StartZoneId);
            var endZone = session.SlopeNetwork.FindZone(slope.EndZoneId);
            Assert.IsTrue(startZone.Contains(top), "the start zone covers the top station");
            Assert.IsTrue(endZone.Contains(bottom), "the end zone covers the base station");

            var net = session.VisitorWorld.Network;
            Assert.IsTrue(net.HasSkiLoop, "the T-bar and the slope make a loop");
            var exit = net.LiftExit(liftId);
            Assert.GreaterOrEqual(exit, 0);
            var sections = session.SlopeNetwork.SectionsOf(slope);
            var glide = net.Edges[net.Nodes[exit].Out[0]];
            Assert.AreEqual(math.distance(net.Lifts[liftId].Exit, slope.Profile.PointAt(sections.OfficialStart)), glide.Length, 1f,
                "the exit's connection ends at the official start point");

            // A hotel 60 m behind the base station; expert guests arrive the evening before Tuesday 12 January 2027.
            var along = math.normalize(top - bottom);
            session.AddHotel(Mogul.Simulation.Accommodation.Hotels.HotelCatalogue.IdOf(
                Mogul.Simulation.Accommodation.Hotels.HotelSize.Small, Mogul.Simulation.Accommodation.Hotels.HotelVariant.Regular), 40, bottom - along * 60f);
            session.SetOpenToPublic(true);
            var day = DayIndexOf(2027, 1, 12);
            session.Calendar.Set(Mogul.Simulation.Visitors.VisitorSystem.At(day - 1, 19.0));
            var world = session.VisitorWorld;
            var home = world.Accommodations.First(h => h.Kind == Mogul.Simulation.Visitors.VisitorHomeKind.Hotel);
            for (var i = 0; i < 6; i++)
            {
                var group = session.Visitors.Spawn(world, Mogul.Simulation.Visitors.VisitorKind.StayGuest, home, 2, 7, session.Calendar.GameSeconds);
                foreach (var id in group.Members)
                {
                    session.Visitors.Registry.Find(id).Skill = Mogul.Simulation.Visitors.VisitorSkill.Expert;
                }
            }

            yield return StepUntil(session, Mogul.Simulation.Visitors.VisitorSystem.At(day, 10.0), null);

            var rode = false;
            var skied = false;
            var glided = false;
            var stuck = 0;
            yield return StepUntil(session, Mogul.Simulation.Visitors.VisitorSystem.At(day, 10.5), () =>
            {
                foreach (var v in session.Visitors.Registry.All)
                {
                    rode |= v.State == Mogul.Simulation.Visitors.VisitorState.Riding;
                    skied |= v.State == Mogul.Simulation.Visitors.VisitorState.Skiing;
                    glided |= Mogul.Simulation.Visitors.VisitorSystem.IsGliding(v);
                    stuck += v.State == Mogul.Simulation.Visitors.VisitorState.Stuck ? 1 : 0;
                }
            });

            Assert.AreEqual(0, stuck, "no visitor gets stuck");
            Assert.IsTrue(rode, "visitors ride the T-bar");
            Assert.IsTrue(skied, "visitors ski the slope");
            Assert.IsTrue(glided, "visitors glide through the zones");
        }

        /// <summary>
        /// game-play-piste-lift-connections 7.1: a saved resort with a T-bar and a slope whose zones cover both stations
        /// loads with every zone drawn and the same trees removed. The save format did not change (29), so a save made in
        /// the Game scene stands for an older one; the format-29 fixture in Simulation.Tests is for the test map and
        /// cannot be continued on the shipped map ("made for a different map").
        /// </summary>
        [UnityTest]
        public IEnumerator Connections_AnOlderSave_LoadsWithZonesDrawnAndTheSameTrees()
        {
            yield return StartGame(fileSaves: true);
            var session = Game;
            session.Ledger.Set(500_000_000);
            var (top, bottom, _) = BuildTBar();
            var built = session.BuildSlope(SlopeBesideTBar(top, bottom));
            Assert.IsTrue(built.Built, "the slope is built");
            var trees = session.RemovedTrees.ToArray();
            var zoneIds = session.SlopeNetwork.Zones.Select(z => z.Id).ToArray();
            Assert.Greater(zoneIds.Length, 0, "the slope has zones");

            // Main menu (saves first), then Continue.
            Tool.End();
            yield return ClickMainMenu();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene, "the main menu", 1200);
            yield return null;
            Click(Q("continue"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();
            yield return null;

            CollectionAssert.AreEquivalent(trees, Game.RemovedTrees.ToArray(), "the same trees are removed");
            CollectionAssert.AreEquivalent(zoneIds, Game.SlopeNetwork.Zones.Select(z => z.Id).ToArray(), "the same zones");
            var view = Object.FindAnyObjectByType<SlopeNetworkView>();
            Assert.IsNotNull(view);
            foreach (var zone in Game.SlopeNetwork.Zones)
            {
                Assert.IsTrue(view.Zones.ContainsKey(zone.Id), "zone " + zone.Id + " is drawn");
            }
        }

        /// <summary>Steps the session to <paramref name="until"/>, calling <paramref name="each"/> every 10 steps.</summary>
        private static IEnumerator StepUntil(GameSession session, long until, System.Action each)
        {
            var steps = 0;
            while (session.Calendar.GameSeconds < until)
            {
                session.Step();
                steps++;
                if (steps % 10 == 0)
                {
                    each?.Invoke();
                }

                if (steps % 2000 == 0)
                {
                    yield return null;
                }
            }

            each?.Invoke();
        }

        /// <summary>The local day index of a calendar date (as VisitorSystem.DayOf counts days).</summary>
        private static long DayIndexOf(int year, int month, int dayOfMonth)
        {
            var target = new System.DateTime(year, month, dayOfMonth);
            for (long d = 0; d < 4000; d++)
            {
                if (Mogul.Simulation.Time.GameCalendar.LocalDateTimeAt(Mogul.Simulation.Visitors.VisitorSystem.At(d, 12.0)).Date == target)
                {
                    return d;
                }
            }

            Assert.Fail("no such date");
            return 0;
        }

        // --- helpers -----------------------------------------------------------------------------------------------

        /// <summary>A T-bar on the base map: its top exit, base entrance and id.</summary>
        private static (float2 Top, float2 Bottom, int LiftId) BuildTBar()
        {
            var session = Game;
            var field = session.Field;
            for (var z = 300f; z < field.DepthMetres - 400f; z += 150f)
            {
                for (var x = 300f; x < field.WidthMetres - 300f; x += 150f)
                {
                    var p = new float2(x, z);
                    var uphill = new float2(field.AltitudeAt(x + 4f, z) - field.AltitudeAt(x - 4f, z), field.AltitudeAt(x, z + 4f) - field.AltitudeAt(x, z - 4f));
                    if (math.lengthsq(uphill) < 1e-4f)
                    {
                        continue;
                    }

                    var top = p + math.normalize(uphill) * 400f;
                    var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, p, top).Execute(session);
                    if (!result.Built)
                    {
                        _lastIssues = "tow: " + string.Join(",", result.Plan?.Issues.Select(i => i.ToString()) ?? new string[0]);
                        continue;
                    }

                    var ends = session.LiftEnds().Last();
                    if (TrySlopeBeside(ends.Exit, ends.Entrance, out _))
                    {
                        return (ends.Exit, ends.Entrance, ends.LiftId);
                    }
                }
            }

            Assert.Inconclusive("no T-bar with room for a slope beside it on the base map: " + _lastIssues);
            return default;
        }

        private static SlopeRequest SlopeBesideTBar(float2 top, float2 bottom)
        {
            Assert.IsTrue(TrySlopeBeside(top, bottom, out var request), "a slope fits beside the T-bar");
            return request;
        }

        /// <summary>A slope from a zone over the T-bar's top exit to one over its base entrance, bending away from the track.</summary>
        private static string _lastIssues = string.Empty;

        private static bool TrySlopeBeside(float2 top, float2 bottom, out SlopeRequest request)
        {
            var along = math.normalize(top - bottom);
            var right = new float2(along.y, -along.x);
            const float diameter = 100f;
            foreach (var sign in new[] { 1f, -1f })
            {
                foreach (var offset in new[] { 40f, 45f })
                {
                    foreach (var bulge in new[] { 60f, 80f, 100f })
                    {
                        var start = top + right * sign * offset;
                        var end = bottom + right * sign * offset;
                        var bend = (start + end) * 0.5f + right * sign * bulge;
                        request = new SlopeRequest(start, diameter, end, diameter, new[] { bend });
                        var plan = Game.PlanSlope(request);
                        var afford = plan.IsValid ? Game.CanAfford(Game.EstimateSlope(request).Quote) : default;
                        if (plan.IsValid && afford.IsOk)
                        {
                            return true;
                        }

                        if (plan.IsValid)
                        {
                            _lastIssues = afford.ToString();
                            continue;
                        }

                        _lastIssues = string.Join(", ", plan.Issues.Select(i => i.Kind + "@" + i.Along.ToString("0")));
                    }
                }
            }

            request = null;
            return false;
        }

        // --- game-ui-map-overlays 3.2: the map's steepness overlay while drawing ---------------------------------------

        private static MapOverlayService Overlays => MapOverlayService.Current;

        /// <summary>Ends Draw slope by stepping back and closing the editor, as Escape does.</summary>
        private static IEnumerator CloseTheEditor()
        {
            for (var i = 0; i < 5 && Tool.IsActive; i++)
            {
                Tool.CancelAction();
                yield return null;
            }

            Assert.IsFalse(Tool.IsActive, "the editor is closed");
        }

        [UnityTest]
        public IEnumerator OverlayOnOpen_DrawSlopeShowsTheMapSteepnessOverlay()
        {
            yield return StartGame();
            Assert.IsNull(Overlays.Active);
            yield return OpenTerrain();
            Assert.IsTrue(Slope.ShowsSteepness, "the steepness overlay is shown on the terrain");
            Assert.AreEqual(MapOverlayIds.Steepness, Overlays.ActiveId);
            Assert.IsTrue(Mogul.Presentation.Overlays.MapOverlayPresenter.Current.Renderer.IsOn, "the terrain tint is on");
            yield return CloseTheEditor();
        }

        [UnityTest]
        public IEnumerator PreviousOverlayRestored_GuestDensityComesBackAfterCancel()
        {
            yield return StartGame();
            Assert.IsTrue(Overlays.SetActive(MapOverlayIds.GuestDensity));
            yield return ToShapeStep();
            Assert.IsTrue(Slope.ShowsSteepness, "steepness while drawing");
            yield return CloseTheEditor();
            Assert.AreEqual(MapOverlayIds.GuestDensity, Overlays.ActiveId, "guest density is on again");
        }

        [UnityTest]
        public IEnumerator NothingOnBefore_NoOverlayAfterConfirmingASlope()
        {
            yield return StartGame();
            yield return ToShapeStep();
            Assert.IsTrue(Slope.CanConfirm, Slope.Reason);
            Tool.Confirm();
            yield return null;
            Assert.AreEqual(1, Game.SlopeNetwork.Slopes.Count, "the slope is built");
            yield return CloseTheEditor();
            Assert.IsNull(Overlays.Active, "no overlay is shown");
        }

        [UnityTest]
        public IEnumerator PlayerPicksAnotherOverlayWhileDrawing_ItStaysOn()
        {
            yield return StartGame();
            yield return OpenTerrain();
            Assert.IsTrue(Slope.ShowsSteepness);
            Click(GameUi.OverlayControl.Button);
            yield return null;
            Click(GameUi.OverlayControl.ButtonOf(MapOverlayIds.SnowDepth));
            yield return null;
            Assert.AreEqual(MapOverlayIds.SnowDepth, Overlays.ActiveId);
            yield return CloseTheEditor();
            Assert.AreEqual(MapOverlayIds.SnowDepth, Overlays.ActiveId, "the snow depth overlay stays on");
        }
    }
}
