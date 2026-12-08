using System.Collections;
using System.Linq;
using Mogul.Simulation.Services;
using Mogul.Simulation.Terrain;
using Mogul.Tools;
using Mogul.Tools.Services;
using Mogul.UI.Build;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// Mouse, touch and keyboard input of the Services build tool with simulated devices
    /// (game-play-build-service-buildings task 5.4).
    /// </summary>
    public sealed partial class ServiceBuildToolTests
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

        private void AddDevices()
        {
            _input = new InputTestFixture();
            _input.Setup();
            _touch = InputSystem.AddDevice<Touchscreen>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        /// <summary>A screen point away from the HUD whose terrain spot gives what <paramref name="wanted"/> asks for.</summary>
        private static Vector2 ScreenSpot(System.Func<ServiceBuildingPlacementResult, bool> wanted, Vector2? awayFrom = null)
        {
            for (var y = 0.35f; y <= 0.65f; y += 0.025f)
            {
                for (var x = 0.25f; x <= 0.75f; x += 0.025f)
                {
                    var screen = new Vector2(Screen.width * x, Screen.height * y);
                    if (awayFrom.HasValue && Vector2.Distance(screen, awayFrom.Value) < Screen.height * 0.2f)
                    {
                        continue;
                    }

                    if (Tool.ScreenToMap(screen, out var map) && wanted(Session.CheckServiceBuilding(Tool.Design, map, Tool.YawDegrees)))
                    {
                        return screen;
                    }
                }
            }

            Assert.Inconclusive("no such spot in view");
            return default;
        }

        private static float2 MapAt(Vector2 screen)
        {
            Assert.IsTrue(Tool.ScreenToMap(screen, out var map));
            return map;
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
        }

        private IEnumerator Tap(Vector2 screen)
        {
            _input.BeginTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
            _input.EndTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
        }

        private IEnumerator PlaceRescueWithDevices()
        {
            AddDevices();
            yield return NewGame();
            yield return StartPlacing(Rescue);
        }

        [UnityTest]
        public IEnumerator Mouse_PreviewFollowsTheCursor()
        {
            yield return PlaceRescueWithDevices();
            var first = ScreenSpot(r => r.Issue != ServicePlacementIssue.OutsideMap);
            var second = ScreenSpot(r => r.Issue != ServicePlacementIssue.OutsideMap, first);
            yield return MouseTo(first);
            Assert.Less(math.distance(MapAt(first), Tool.Centre), 0.5f, "the preview is under the cursor");
            yield return MouseTo(second);
            Assert.Less(math.distance(MapAt(second), Tool.Centre), 0.5f, "and follows it");
            Assert.AreEqual(Session.CheckServiceBuilding(Rescue, Tool.Centre, Tool.YawDegrees).Issue == ServicePlacementIssue.None, Tool.Check.IsValid,
                "validity updates as it moves");
        }

        [UnityTest]
        public IEnumerator Mouse_ClickOnAValidSpot_Places()
        {
            yield return PlaceRescueWithDevices();
            var valid = ScreenSpot(r => r.IsValid);
            var map = MapAt(valid);
            yield return MouseClick(valid);
            Assert.IsFalse(Tool.IsActive, "the tool ends");
            Assert.AreEqual(1, Session.ServiceBuildings.Count);
            Assert.Less(math.distance(map, Session.ServiceBuildings.All[0].Centre), 0.5f);
        }

        [UnityTest]
        public IEnumerator Mouse_ClickOnAnInvalidSpot_OnlyMovesThePreview()
        {
            yield return PlaceRescueWithDevices();
            var taken = ScreenSpot(r => r.IsValid);
            Assert.IsTrue(new BuildServiceBuildingCommand(Rescue.Id, MapAt(taken), Tool.YawDegrees).Execute(Session).Built);
            yield return MouseTo(ScreenSpot(r => r.Issue != ServicePlacementIssue.OutsideMap, taken));
            yield return MouseClick(taken);
            Assert.AreEqual(ServiceToolState.PlaceBuilding, Tool.State, "the tool stays in placement");
            Assert.AreEqual(ServicePlacementIssue.SpaceTaken, Tool.Check.Issue);
            Assert.Less(math.distance(MapAt(taken), Tool.Centre), 0.5f, "the preview moved there");
            Assert.AreEqual(1, Session.ServiceBuildings.Count, "nothing more was built");
        }

        [UnityTest]
        public IEnumerator Mouse_Drag_MovesTheCamera_AndBuildsNothing()
        {
            yield return PlaceRescueWithDevices();
            var from = ScreenSpot(r => r.IsValid);
            yield return MouseTo(from);
            var centre = Tool.Centre;
            var camera = Tool.Camera.transform.position;
            _input.Press(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            for (var i = 1; i <= 20; i++)
            {
                _input.Move(_mouse.position, from + new Vector2(Screen.width * 0.2f * i / 20f, 0f), queueEventOnly: true);
                yield return null;
            }

            _input.Release(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            Assert.AreEqual(ServiceToolState.PlaceBuilding, Tool.State);
            Assert.AreEqual(0, Session.ServiceBuildings.Count, "a drag never builds");
            Assert.AreEqual(centre, Tool.Centre, "the preview stays while the mouse drags");
            Assert.Greater(Vector3.Distance(camera, Tool.Camera.transform.position), 1f, "the camera moved");
        }

        [UnityTest]
        public IEnumerator Touch_TapMovesThePreview_AndNeverPlaces()
        {
            yield return PlaceRescueWithDevices();
            var valid = ScreenSpot(r => r.IsValid, Tool.Camera.WorldToScreenPoint(Tool.Preview.View.transform.position));
            yield return Tap(valid);
            Assert.AreEqual(ServiceToolState.PlaceBuilding, Tool.State);
            Assert.Less(math.distance(MapAt(valid), Tool.Centre), 0.5f, "the preview moved to the tap");
            Assert.IsTrue(Tool.Check.IsValid);
            Assert.AreEqual(0, Session.ServiceBuildings.Count, "a tap never builds");

            Click(Tool.StepBar.ConfirmButton, touch: true);
            yield return null;
            Assert.AreEqual(1, Session.ServiceBuildings.Count, "Place builds");
            Assert.IsFalse(Tool.IsActive);
        }

        [UnityTest]
        public IEnumerator Touch_DragFromThePreview_MovesIt_AndNotTheCamera()
        {
            yield return PlaceRescueWithDevices();
            var start = ScreenSpot(r => r.Issue != ServicePlacementIssue.OutsideMap);
            yield return Tap(start);
            var from = (Vector2)Tool.Camera.WorldToScreenPoint(Tool.Preview.View.transform.position);
            Assert.IsTrue(Tool.IsOnPreview(from));
            var to = from + new Vector2(Screen.width * 0.1f, Screen.height * 0.05f);
            var camera = Tool.Camera.transform.position;

            _input.BeginTouch(1, from, queueEventOnly: true, screen: _touch);
            yield return null;
            var claimed = false;
            for (var i = 1; i <= 15; i++)
            {
                _input.MoveTouch(1, Vector2.Lerp(from, to, i / 15f), queueEventOnly: true, screen: _touch);
                yield return null;
                claimed |= BuildPointer.Claimed;
            }

            _input.EndTouch(1, to, queueEventOnly: true, screen: _touch);
            yield return null;
            Assert.IsTrue(claimed, "the drag is the tool's");
            Assert.IsFalse(BuildPointer.Claimed, "and released at the end");
            Assert.Less(Vector3.Distance(camera, Tool.Camera.transform.position), 0.01f, "the camera did not move");
            Assert.Less(math.distance(MapAt(to), Tool.Centre), 1f, "the preview followed the finger");
            Assert.AreEqual(0, Session.ServiceBuildings.Count);
        }

        [UnityTest]
        public IEnumerator Touch_DragElsewhere_LeavesThePreview()
        {
            yield return PlaceRescueWithDevices();
            var start = ScreenSpot(r => r.Issue != ServicePlacementIssue.OutsideMap);
            yield return Tap(start);
            var centre = Tool.Centre;
            var preview = (Vector2)Tool.Camera.WorldToScreenPoint(Tool.Preview.View.transform.position);
            var from = ScreenSpot(r => true, preview);
            Assert.IsFalse(Tool.IsOnPreview(from));
            _input.BeginTouch(1, from, queueEventOnly: true, screen: _touch);
            yield return null;
            for (var i = 1; i <= 15; i++)
            {
                _input.MoveTouch(1, from + new Vector2(0f, Screen.height * 0.15f * i / 15f), queueEventOnly: true, screen: _touch);
                yield return null;
            }

            _input.EndTouch(1, from + new Vector2(0f, Screen.height * 0.15f), queueEventOnly: true, screen: _touch);
            yield return null;
            Assert.AreEqual(centre, Tool.Centre, "the preview stays");
            Assert.AreEqual(ServiceToolState.PlaceBuilding, Tool.State);
        }

        [UnityTest]
        public IEnumerator Keyboard_SubmitPlaces_QAndERotate_EscapeGoesBackThenEnds()
        {
            yield return PlaceRescueWithDevices();
            var yaw = Tool.YawDegrees;
            _input.PressAndRelease(_keyboard.eKey);
            yield return null;
            Assert.AreEqual((yaw + 15f) % 360f, Tool.YawDegrees, 1e-3f, "E rotates right");
            Assert.IsTrue(BuildPointer.RotateKeysClaimed, "the camera leaves Q / E to the tool while placing");
            _input.PressAndRelease(_keyboard.qKey);
            yield return null;
            _input.PressAndRelease(_keyboard.qKey);
            yield return null;
            Assert.AreEqual((yaw + 345f) % 360f, Tool.YawDegrees, 1e-3f, "Q rotates left");

            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            Assert.AreEqual(ServiceToolState.ChooseService, Tool.State, "Escape goes back to the picker");
            Assert.IsFalse(BuildPointer.RotateKeysClaimed);
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(Tool.IsActive, "Escape in the picker ends the tool");
            yield return null; // the UI sees the same Escape as a navigation cancel; let it pass
            yield return null;

            yield return StartPlacing(Rescue);
            Tool.MoveTo(MapAt(ScreenSpot(r => r.IsValid)));
            Tool.StepBar.Root.panel.focusController.focusedElement?.Blur();
            _input.PressAndRelease(_keyboard.enterKey);
            yield return null;
            Assert.AreEqual(1, Session.ServiceBuildings.Count, "Enter places on a valid spot");
            Assert.IsFalse(Tool.IsActive);
        }

        [UnityTest]
        public IEnumerator EveryToolButton_IsAtLeast44ReferencePixels()
        {
            yield return PlaceRescueWithDevices();
            Click(Tool.StepBar.BackButton);
            yield return null;
            yield return null;
            foreach (var button in Tool.Picker.Root.Query<Button>().ToList())
            {
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} width {button.layout}");
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} height {button.layout}");
            }

            Click(Tool.Picker.CardOf(Rescue));
            yield return null;
            yield return null;
            var buttons = Tool.StepBar.Root.Query<Button>().ToList();
            CollectionAssert.IsSupersetOf(buttons, new[] { Tool.RotateLeftButton, Tool.RotateRightButton, Tool.StepBar.BackButton,
                Tool.StepBar.ConfirmButton, Tool.StepBar.CancelButton });
            foreach (var button in buttons.Where(b => b.resolvedStyle.display != DisplayStyle.None))
            {
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} width {button.layout}");
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} height {button.layout}");
            }
        }

        [UnityTest]
        public IEnumerator TouchOnly_ChoosesMovesRotatesPlacesAndCancels_WithTapsAlone()
        {
            AddDevices();
            yield return NewGame();
            var menu = Hud.BuildMenu;
            Click(menu.BuildButton, touch: true);
            yield return null;
            Click(menu.TileOf(BuildCategory.Services), touch: true);
            yield return null;
            Assert.AreEqual(ServiceToolState.ChooseService, Tool.State, "a tap on Services starts the tool");
            Click(Tool.Picker.CardOf(Rescue), touch: true);
            yield return null;
            Assert.AreEqual(ServiceToolState.PlaceBuilding, Tool.State, "a tap on the card starts placement");
            Assert.AreEqual(Rescue.Id, Tool.Design.Id);

            var yaw = Tool.YawDegrees;
            Click(Tool.RotateRightButton, touch: true);
            yield return null;
            Assert.AreEqual((yaw + 15f) % 360f, Tool.YawDegrees, 1e-3f, "a tap on Rotate right turns it");
            var valid = ScreenSpot(r => r.IsValid, Tool.Camera.WorldToScreenPoint(Tool.Preview.View.transform.position));
            yield return Tap(valid);
            Assert.IsTrue(Tool.Check.IsValid);
            Assert.AreEqual(0, Session.ServiceBuildings.Count, "a tap never builds");
            Click(Tool.StepBar.ConfirmButton, touch: true);
            yield return null;
            Assert.AreEqual(1, Session.ServiceBuildings.Count, "a tap on Place builds the Rescue station");
            CollectionAssert.AreEqual(new[] { ServiceVehicleKind.Snowmobile, ServiceVehicleKind.SnowmobileWithRescueSled },
                Session.ServiceBuildings.All[0].Vehicles.Select(v => v.Kind).ToArray());
            Assert.IsTrue(menu.BuildButtonVisible);

            Click(menu.BuildButton, touch: true);
            yield return null;
            Click(menu.TileOf(BuildCategory.Services), touch: true);
            yield return null;
            Click(Tool.Picker.CardOf(Rescue), touch: true);
            yield return null;
            Click(Tool.StepBar.CancelButton, touch: true);
            yield return null;
            Assert.IsFalse(Tool.IsActive, "a tap on Cancel ends the tool");
            Assert.AreEqual(1, Session.ServiceBuildings.Count);
            Assert.IsTrue(menu.BuildButtonVisible);
        }

        /// <summary>Each building can be built with the mouse in the Game scene (task 5.5): choose, hover, click.</summary>
        [UnityTest]
        public IEnumerator Mouse_BuildsEachBuilding_WithItsVehicles(
            [Values(ServiceBuildingKind.MaintenanceGarage, ServiceBuildingKind.RescueStation, ServiceBuildingKind.MedicalCentre)] ServiceBuildingKind kind)
        {
            AddDevices();
            yield return NewGame();
            var design = ServiceBuildingCatalogue.Get(kind);
            yield return StartPlacing(design);

            // Look at a spot where this building fits (the opening view need not show one for every building).
            var yaw = Tool.YawDegrees;
            bool Roomy(float2 p) =>
                new[] { float2.zero, new float2(1f, 0f), new float2(-1f, 0f), new float2(0f, 1f), new float2(0f, -1f) }
                    .All(d => Session.CheckServiceBuilding(design, p + d, yaw).IsValid);
            // The nearest roomy spot to the opening view, so the camera may look at it within its bounds.
            var rig = Mogul.Presentation.Viewing.CameraRig.Current;
            rig.Bounds = Mogul.Simulation.Viewing.CameraBounds.Unbounded; // the valley spots lie south of the start bounds (game-camera-start-bounds)
            var focus = rig.View.Focus;
            var candidates = new System.Collections.Generic.List<float2>();
            for (var dz = -900f; dz <= 900f; dz += 15f)
            {
                for (var dx = -900f; dx <= 900f; dx += 15f)
                {
                    candidates.Add(focus + new float2(dx, dz));
                }
            }

            var target = candidates.OrderBy(p => math.distancesq(p, focus)).FirstOrDefault(Roomy);
            Assert.IsTrue(Roomy(target), "a roomy valid spot exists near the opening view");
            var view = rig.View;
            rig.SetView(new Mogul.Simulation.Viewing.CameraView(target, view.Heading, view.Pitch, view.Distance));
            yield return null;
            yield return null;
            var ground = new Vector3(target.x, MapAltitude.ToWorldY(Session.Field.AltitudeAt(target.x, target.y)), target.y);
            var valid = (Vector2)Tool.Camera.WorldToScreenPoint(ground);
            Assert.IsTrue(Tool.ScreenToMap(valid, out var seen),
                $"terrain under {valid} (screen {Screen.width}x{Screen.height}); camera {Tool.Camera.transform.position}, rig focus {rig.View.Focus}, target {target}");
            Assert.Less(math.distance(seen, target), 1f, "the camera looks at the spot");
            yield return MouseTo(valid);
            Assert.IsTrue(Tool.Check.IsValid, "the hovered spot is valid");
            yield return MouseClick(valid);
            Assert.IsFalse(Tool.IsActive, "the click placed it and the tool ended");
            Assert.AreEqual(1, Session.ServiceBuildings.Count);
            var building = Session.ServiceBuildings.All[0];
            Assert.AreEqual(design.Id, building.DesignId);
            Assert.AreEqual(design.Vehicles.Count, building.Vehicles.Count);
            Assert.AreEqual(design.Vehicles.Count, Presenter.ViewOf(building.Id).Vehicles.Count, "its vehicles stand in the world");
            Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible);
        }
    }
}
