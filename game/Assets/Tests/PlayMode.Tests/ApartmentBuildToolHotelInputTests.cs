using System.Collections;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Viewing;
using Mogul.Tools;
using Mogul.Tools.Buildings;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// Touch and keyboard for hotels in the accommodation tool (game-play-hotel-build-tool task 4.5): with touch alone the
    /// player chooses, moves (tap and drag on the preview), rotates, reshapes, widens and places a hotel, and a tap never
    /// places; on the keyboard Q / E rotate, Enter places and Escape goes back, then ends.
    /// </summary>
    public sealed partial class ApartmentBuildToolTests
    {
        private static AccommodationDesign SmallRegularHotel => HotelCatalogue.Get(HotelSize.Small, HotelVariant.Regular);

        /// <summary>A new game with Hotels invented, money to spare and the camera over a valley spot that takes a wide hotel.</summary>
        private IEnumerator NewGameOverTheValley()
        {
            AddDevices();
            yield return NewGame();
            Session.Research.Invent(HotelPresenterTests.HotelsResearch);
            Session.BalanceTaler = 1_000_000_000L;
            var spot = FindValleySpot(new HotelLayout(SmallRegularHotel.Hotel, HotelShape.Straight, 3, 3), 0f);
            var view = CameraRig.Current.View;
            CameraRig.Current.SetView(new CameraView(spot, view.Heading, view.Pitch, view.Distance));
            yield return null;
            yield return null;
        }

        private static float2 FindValleySpot(in HotelLayout layout, float yaw)
        {
            var focus = CameraRig.Current.View.Focus;
            for (var ring = 0; ring < 60; ring++)
            {
                var steps = ring == 0 ? 1 : 6 * ring;
                for (var i = 0; i < steps; i++)
                {
                    var a = 2f * math.PI * i / steps;
                    var p = focus + ring * 20f * new float2(math.cos(a), math.sin(a));
                    if (Session.CheckHotel(layout, p, yaw).IsValid)
                    {
                        return p;
                    }
                }
            }

            Assert.Inconclusive("no valley spot for a wide hotel");
            return default;
        }

        /// <summary>A screen point (away from <paramref name="awayFrom"/>) where the tool's current hotel layout and yaw check as wanted.</summary>
        private static Vector2 HotelScreenSpot(System.Func<HotelPlacementResult, bool> wanted, Vector2? awayFrom = null)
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

                    if (Tool.ScreenToMap(screen, out var map) && wanted(Session.CheckHotel(Tool.Layout, map, Tool.YawDegrees)))
                    {
                        return screen;
                    }
                }
            }

            Assert.Inconclusive("no such hotel spot in view");
            return default;
        }

        /// <summary>The hotel cards sit at the end of the scrolling choice: scroll the card into view, as a swipe would.</summary>
        private static IEnumerator ScrollToHotelCard()
        {
            var card = Tool.Picker.CardOf(SmallRegularHotel);
            Tool.Picker.Root.Q<ScrollView>("apartment-picker-scroll").ScrollTo(card);
            yield return null;
            yield return null;
        }

        private static Vector2 PreviewOnScreen() => Tool.Camera.WorldToScreenPoint(Tool.Preview.HotelView.transform.position);

        [UnityTest]
        public IEnumerator Touch_ChooseMoveRotateReshapeWidenAndPlaceAHotel()
        {
            yield return NewGameOverTheValley();
            yield return StartTool();
            Assert.IsFalse(Tool.Picker.IsLocked(SmallRegularHotel), "Hotels are invented");
            yield return ScrollToHotelCard();
            Click(Tool.Picker.CardOf(SmallRegularHotel), touch: true);
            yield return null;
            Assert.AreEqual(ApartmentToolState.Place, Tool.State, "a tap on the card starts placement");
            Assert.AreEqual(SmallRegularHotel.SmallestHotelLayout, Tool.Layout);

            // A tap moves the preview and never places.
            var tapped = HotelScreenSpot(r => r.Issue != HotelPlacementIssue.OutsideMap, PreviewOnScreen());
            yield return Tap(tapped);
            Assert.Less(math.distance(MapAt(tapped), Tool.Centre), 0.5f, "the preview moved to the tap");
            Assert.AreEqual(0, Session.Hotels.Count, "a tap never builds");

            // A drag that starts on the preview moves it, not the camera.
            var from = PreviewOnScreen();
            Assert.IsTrue(Tool.IsOnPreview(from));
            var to = from + new Vector2(Screen.width * 0.05f, Screen.height * 0.03f);
            var camera = Tool.Camera.transform.position;
            _input.BeginTouch(1, from, queueEventOnly: true, screen: _touch);
            yield return null;
            for (var i = 1; i <= 15; i++)
            {
                _input.MoveTouch(1, Vector2.Lerp(from, to, i / 15f), queueEventOnly: true, screen: _touch);
                yield return null;
            }

            _input.EndTouch(1, to, queueEventOnly: true, screen: _touch);
            yield return null;
            Assert.Less(Vector3.Distance(camera, Tool.Camera.transform.position), 0.01f, "the camera did not move");
            Assert.Less(math.distance(MapAt(to), Tool.Centre), 1f, "the preview followed the finger");
            Assert.AreEqual(0, Session.Hotels.Count);

            // Rotate, reshape and widen with the step bar buttons.
            var yaw = Tool.YawDegrees;
            Click(Tool.RotateRightButton, touch: true);
            yield return null;
            Assert.AreEqual((yaw + 15f) % 360f, Tool.YawDegrees, 1e-3f, "Rotate right");
            Click(Tool.AngledButton, touch: true);
            yield return null;
            Assert.AreEqual(HotelShape.Angled, Tool.Layout.Shape, "Angled");
            Click(Tool.RightAddButton, touch: true);
            yield return null;
            Click(Tool.LeftAddButton, touch: true);
            yield return null;
            Assert.AreEqual(1, Tool.Layout.LeftSections);
            Assert.AreEqual(1, Tool.Layout.RightSections);
            Assert.AreEqual(Tool.Layout, Tool.Preview.HotelView.Layout, "the preview follows the layout");
            foreach (var module in HotelFootprint.For(Tool.Layout, Tool.Centre, Tool.YawDegrees))
            {
                // Every module grabs the preview, wings included, not only the entrance block.
                var ground = new Vector3(module.Centre.x, CameraRig.Current.GroundY(module.Centre), module.Centre.y);
                Assert.IsTrue(Tool.IsOnPreview(Tool.Camera.WorldToScreenPoint(ground)), $"a press on the module at {module.Centre} is on the preview");
            }

            // Tap a valid spot for that layout, then Place.
            var valid = HotelScreenSpot(r => r.IsValid);
            yield return Tap(valid);
            Assert.IsTrue(Tool.HotelCheck.IsValid, Tool.HotelCheck.Issue.ToString());
            Assert.AreEqual(0, Session.Hotels.Count, "a tap never builds, not even on a valid spot");
            var layout = Tool.Layout;
            var at = Tool.Centre;
            var placedYaw = Tool.YawDegrees;
            Click(Tool.StepBar.ConfirmButton, touch: true);
            yield return null;
            Assert.AreEqual(1, Session.Hotels.Count, "Place builds");
            var hotel = Session.Hotels.All[0];
            Assert.AreEqual(layout, hotel.Layout);
            Assert.Less(math.distance(at, hotel.Position.Value), 0.01f);
            Assert.AreEqual(placedYaw, hotel.YawDegrees, 1e-3f);
            Assert.IsFalse(Tool.IsActive, "the tool ends");
        }

        [UnityTest]
        public IEnumerator Keyboard_Hotel_QAndERotate_EnterPlaces_EscapeGoesBackThenEnds()
        {
            yield return NewGameOverTheValley();
            yield return StartTool();
            yield return ScrollToHotelCard();
            Click(Tool.Picker.CardOf(SmallRegularHotel));
            yield return null;
            Assert.AreEqual(ApartmentToolState.Place, Tool.State);
            var yaw = Tool.YawDegrees;
            _input.PressAndRelease(_keyboard.eKey);
            yield return null;
            Assert.AreEqual((yaw + 15f) % 360f, Tool.YawDegrees, 1e-3f, "E rotates right");
            _input.PressAndRelease(_keyboard.qKey);
            yield return null;
            Assert.AreEqual(yaw, Tool.YawDegrees, 1e-3f, "Q rotates left");

            Tool.ChangeSections(HotelSide.Right, 1);
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            Assert.AreEqual(ApartmentToolState.ChooseDesign, Tool.State, "Escape goes back to the design choice");
            Assert.IsNull(Tool.LayoutRow, "the layout controls are gone");
            Assert.IsNull(Tool.Preview, "the preview is gone");
            Assert.AreEqual(0, Session.Hotels.Count);
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(Tool.IsActive, "Escape in the design choice ends the tool");
            yield return null; // the UI sees the same Escape as a navigation cancel; let it pass
            yield return null;

            yield return StartTool();
            yield return ScrollToHotelCard();
            Click(Tool.Picker.CardOf(SmallRegularHotel));
            yield return null;
            Assert.AreEqual(Tool.Layout, SmallRegularHotel.SmallestHotelLayout, "a new placement starts small again");
            Tool.MoveTo(MapAt(HotelScreenSpot(r => r.IsValid)), true);
            Tool.StepBar.Root.panel.focusController.focusedElement?.Blur();
            _input.PressAndRelease(_keyboard.enterKey);
            yield return null;
            Assert.AreEqual(1, Session.Hotels.Count, "Enter places on a valid spot");
            Assert.IsFalse(Tool.IsActive);
        }
    }
}
