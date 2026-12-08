using System.Collections;
using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Tools;
using Mogul.Tools.Buildings;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// Mouse, touch and keyboard input of the apartment build tool with simulated devices
    /// (game-play-build-appartments task 5.2).
    /// </summary>
    public sealed partial class ApartmentBuildToolTests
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
        private static Vector2 ScreenSpot(System.Func<ApartmentPlacementResult, bool> wanted, Vector2? awayFrom = null)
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

                    if (Tool.ScreenToMap(screen, out var map) && wanted(Session.CheckAccommodation(Tool.Design, map, Tool.YawDegrees)))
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

        private IEnumerator PlaceMediumWithDevices()
        {
            AddDevices();
            yield return NewGame();
            yield return StartPlacing(Medium);
        }

        [UnityTest]
        public IEnumerator Mouse_PreviewFollowsTheCursor()
        {
            yield return PlaceMediumWithDevices();
            var first = ScreenSpot(r => r.Issue != PlacementIssue.OutsideMap);
            var second = ScreenSpot(r => r.Issue != PlacementIssue.OutsideMap, first);
            yield return MouseTo(first);
            Assert.Less(math.distance(MapAt(first), Tool.Centre), 0.5f, "the preview is under the cursor");
            yield return MouseTo(second);
            Assert.Less(math.distance(MapAt(second), Tool.Centre), 0.5f, "and follows it");
            Assert.AreEqual(Session.CheckApartment(Medium, Tool.Centre, Tool.YawDegrees).Issue == PlacementIssue.None, Tool.Check.IsValid,
                "validity updates as it moves");
        }

        [UnityTest]
        public IEnumerator Mouse_ClickOnAValidSpot_Places()
        {
            yield return PlaceMediumWithDevices();
            var valid = ScreenSpot(r => r.IsValid);
            var map = MapAt(valid);
            yield return MouseClick(valid);
            Assert.IsFalse(Tool.IsActive, "the tool ends");
            Assert.AreEqual(1, Session.Apartments.Count);
            Assert.Less(math.distance(map, Session.Apartments.All[0].Centre), 0.5f);
        }

        [UnityTest]
        public IEnumerator Mouse_ClickOnAnInvalidSpot_OnlyMovesThePreview()
        {
            yield return PlaceMediumWithDevices();
            var taken = ScreenSpot(r => r.IsValid);
            Assert.IsTrue(new BuildApartmentCommand(Medium.Id, MapAt(taken), Tool.YawDegrees).Execute(Session).Built);
            yield return MouseTo(ScreenSpot(r => r.Issue != PlacementIssue.OutsideMap, taken));
            yield return MouseClick(taken);
            Assert.AreEqual(ApartmentToolState.Place, Tool.State, "the tool stays in placement");
            Assert.AreEqual(PlacementIssue.SpaceTaken, Tool.Check.Issue);
            Assert.Less(math.distance(MapAt(taken), Tool.Centre), 0.5f, "the preview moved there");
            Assert.AreEqual(1, Session.Apartments.Count, "nothing more was built");
        }

        [UnityTest]
        public IEnumerator Mouse_Drag_MovesTheCamera_AndBuildsNothing()
        {
            yield return PlaceMediumWithDevices();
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
            Assert.AreEqual(ApartmentToolState.Place, Tool.State);
            Assert.AreEqual(0, Session.Apartments.Count, "a drag never builds");
            Assert.AreEqual(centre, Tool.Centre, "the preview stays while the mouse drags");
            Assert.Greater(Vector3.Distance(camera, Tool.Camera.transform.position), 1f, "the camera moved");
        }

        [UnityTest]
        public IEnumerator Touch_TapMovesThePreview_AndNeverPlaces()
        {
            yield return PlaceMediumWithDevices();
            var valid = ScreenSpot(r => r.IsValid, Tool.Camera.WorldToScreenPoint(Tool.Preview.View.transform.position));
            yield return Tap(valid);
            Assert.AreEqual(ApartmentToolState.Place, Tool.State);
            Assert.Less(math.distance(MapAt(valid), Tool.Centre), 0.5f, "the preview moved to the tap");
            Assert.IsTrue(Tool.Check.IsValid);
            Assert.AreEqual(0, Session.Apartments.Count, "a tap never builds");

            Click(Tool.StepBar.ConfirmButton, touch: true);
            yield return null;
            Assert.AreEqual(1, Session.Apartments.Count, "Place builds");
            Assert.IsFalse(Tool.IsActive);
        }

        [UnityTest]
        public IEnumerator Touch_DragFromThePreview_MovesIt_AndNotTheCamera()
        {
            yield return PlaceMediumWithDevices();
            var start = ScreenSpot(r => r.Issue != PlacementIssue.OutsideMap);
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
            Assert.AreEqual(0, Session.Apartments.Count);
        }

        [UnityTest]
        public IEnumerator Touch_DragElsewhere_LeavesThePreview()
        {
            yield return PlaceMediumWithDevices();
            var start = ScreenSpot(r => r.Issue != PlacementIssue.OutsideMap);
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
            Assert.AreEqual(ApartmentToolState.Place, Tool.State);
        }

        [UnityTest]
        public IEnumerator Keyboard_SubmitPlaces_QAndERotate_EscapeGoesBackThenEnds()
        {
            yield return PlaceMediumWithDevices();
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
            Assert.AreEqual(ApartmentToolState.ChooseDesign, Tool.State, "Escape goes back to the design choice");
            Assert.IsFalse(BuildPointer.RotateKeysClaimed);
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(Tool.IsActive, "Escape in the design choice ends the tool");
            yield return null; // the UI sees the same Escape as a navigation cancel; let it pass
            yield return null;

            yield return StartPlacing(Medium);
            Tool.MoveTo(MapAt(ScreenSpot(r => r.IsValid)));
            Tool.StepBar.Root.panel.focusController.focusedElement?.Blur();
            _input.PressAndRelease(_keyboard.enterKey);
            yield return null;
            Assert.AreEqual(1, Session.Apartments.Count, "Enter places on a valid spot");
            Assert.IsFalse(Tool.IsActive);
        }

        [UnityTest]
        public IEnumerator EveryToolButton_IsAtLeast44ReferencePixels()
        {
            yield return PlaceMediumWithDevices();
            Click(Tool.StepBar.BackButton);
            yield return null;
            yield return null;
            foreach (var button in Tool.Picker.Root.Query<Button>().ToList())
            {
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} width {button.layout}");
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} height {button.layout}");
            }

            Click(Tool.Picker.CardOf(Medium));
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
    }
}
