using System.Collections;
using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Tools.Buildings;
using Mogul.UI.Build;
using Mogul.UI.Build.Apartment;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// Chalets, guesthouses and hostels through the accommodation build tool in the Game scene
    /// (game-play-chalets-guesthouses-hostels task 4.2): touch only, and the keyboard rules on a chalet.
    /// </summary>
    public sealed partial class ApartmentBuildToolTests
    {
        private static LodgingDesign HostelSmall => LodgingCatalogue.Get("hostel.small");

        private static LodgingDesign ChaletSmall => LodgingCatalogue.Get("chalet.small");

        /// <summary>Opens the tool and chooses <paramref name="design"/> with taps only, scrolling the choice to its card.</summary>
        private static IEnumerator StartPlacingByTouch(AccommodationDesign design)
        {
            var menu = Hud.BuildMenu;
            if (!menu.IsOpen)
            {
                Click(menu.BuildButton, touch: true);
            }

            yield return null;
            Click(menu.TileOf(BuildCategory.Accommodation), touch: true);
            yield return null;
            var card = Tool.Picker.CardOf(design);
            card.GetFirstAncestorOfType<ScrollView>().ScrollTo(card);
            yield return null;
            yield return null;
            Click(card, touch: true);
            yield return null;
        }

        /// <summary>Like ScreenSpot, over most of the screen (the camera may not centre on the valley floor).</summary>
        private static Vector2 WideScreenSpot(System.Func<ApartmentPlacementResult, bool> wanted)
        {
            for (var y = 0.2f; y <= 0.8f; y += 0.02f)
            {
                for (var x = 0.2f; x <= 0.8f; x += 0.02f)
                {
                    var screen = new Vector2(Screen.width * x, Screen.height * y);
                    if (Tool.ScreenToMap(screen, out var map) && wanted(Session.CheckAccommodation(Tool.Design, map, Tool.YawDegrees)))
                    {
                        return screen;
                    }
                }
            }

            Assert.Inconclusive("no such spot in view");
            return default;
        }

        /// <summary>A Small hostel fits here at every yaw and 15 m around, so the spot under the screen centre is roomy.</summary>
        private static bool RoomyHostelSpot(float2 p)
        {
            for (var yaw = 0f; yaw < 360f; yaw += 45f)
            {
                foreach (var d in new[] { float2.zero, new float2(15f, 0f), new float2(-15f, 0f), new float2(0f, 15f), new float2(0f, -15f) })
                {
                    if (!Session.CheckLodging(HostelSmall, p + d, yaw).IsValid)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        [UnityTest]
        public IEnumerator Touch_BuildsAHostel_WithTapsOnly()
        {
            AddDevices();
            yield return NewGame();
            Session.BalanceTaler = 10_000_000;
            // Look at the valley: the roomy Small hostel spot nearest the camera focus (rings of 20 m). The focus may be held
            // inside the camera limits, so the camera turns to look downhill from further away.
            float2? valley = null;
            var focus = Mogul.Presentation.Viewing.CameraRig.Current.View.Focus;
            for (var ring = 0; ring < 80 && valley == null; ring++)
            {
                var steps = ring == 0 ? 1 : 6 * ring;
                for (var i = 0; i < steps; i++)
                {
                    var a = 2f * math.PI * i / steps;
                    var p = focus + ring * 20f * new float2(math.cos(a), math.sin(a));
                    if (RoomyHostelSpot(p))
                    {
                        valley = p;
                        break;
                    }
                }
            }

            Assert.IsNotNull(valley, "a Small hostel fits somewhere in the valley");
            var view = Mogul.Presentation.Viewing.CameraRig.Current.View;
            Mogul.Presentation.Viewing.CameraRig.Current.SetView(new Mogul.Simulation.Viewing.CameraView(valley.Value, 180f, view.Pitch, view.Distance * 1.5f));
            yield return null;
            yield return null;
            yield return StartPlacingByTouch(HostelSmall);
            Assert.AreEqual(ApartmentToolState.Place, Tool.State);
            Assert.AreEqual("hostel.small", Tool.Design.Id);
            Assert.AreEqual("Place the hostel", Tool.StepBar.Title);
            Assert.IsNotNull(Tool.Preview.LodgingView);

            var valid = WideScreenSpot(r => r.IsValid);
            yield return Tap(valid);
            Assert.Less(math.distance(MapAt(valid), Tool.Centre), 0.5f, "the preview moved to the tap");
            Assert.IsTrue(Tool.Check.IsValid, Tool.Check.Issue.ToString());
            Assert.AreEqual("Good spot for the hostel.", Tool.StepBar.Reason);
            Assert.AreEqual(0, Session.Lodging.Count, "a tap never builds");

            Click(Tool.RotateRightButton, touch: true);
            yield return null;
            Click(Tool.RotateLeftButton, touch: true);
            yield return null;
            if (!Tool.Check.IsValid)
            {
                Assert.Inconclusive("the spot changed after rotating");
            }

            var before = Session.BalanceTaler;
            Click(Tool.StepBar.ConfirmButton, touch: true);
            yield return null;
            Assert.AreEqual(1, Session.Lodging.Count, "Place builds the hostel");
            Assert.AreEqual("hostel.small", Session.Lodging.All[0].DesignId);
            Assert.Less(Session.BalanceTaler, before, "its price is charged");
            Assert.IsFalse(Tool.IsActive);
            Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible, "the Build button is shown again");
        }

        [UnityTest]
        public IEnumerator Keyboard_OnAChalet_QAndERotate_EscapeGoesBackThenEnds_EnterPlaces()
        {
            AddDevices();
            yield return NewGame();
            Session.BalanceTaler = 10_000_000;
            yield return StartTool();
            Click(Tool.Picker.CardOf(ChaletSmall));
            yield return null;
            Assert.AreEqual("Place the chalet", Tool.StepBar.Title);

            var yaw = Tool.YawDegrees;
            _input.PressAndRelease(_keyboard.eKey);
            yield return null;
            Assert.AreEqual((yaw + 15f) % 360f, Tool.YawDegrees, 1e-3f, "E rotates right");
            _input.PressAndRelease(_keyboard.qKey);
            yield return null;
            _input.PressAndRelease(_keyboard.qKey);
            yield return null;
            Assert.AreEqual((yaw + 345f) % 360f, Tool.YawDegrees, 1e-3f, "Q rotates left");
            Assert.AreEqual(Tool.YawDegrees, Tool.Preview.YawDegrees, 1e-3f);

            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            Assert.AreEqual(ApartmentToolState.ChooseDesign, Tool.State, "Escape goes back to the choice");
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            Assert.IsFalse(Tool.IsActive, "Escape in the choice ends the tool");
            yield return null;
            yield return null;

            yield return StartTool();
            Click(Tool.Picker.CardOf(ChaletSmall));
            yield return null;
            Tool.MoveTo(MapAt(ScreenSpot(r => r.IsValid)));
            Assert.IsTrue(Tool.Check.IsValid);
            Tool.StepBar.Root.panel.focusController.focusedElement?.Blur();
            _input.PressAndRelease(_keyboard.enterKey);
            yield return null;
            Assert.AreEqual(1, Session.Lodging.Count, "Enter places the chalet on a valid spot");
            Assert.IsFalse(Tool.IsActive);
        }

        [UnityTest]
        public IEnumerator BuiltChalet_BlocksAnApartment_SpaceTakenByAnotherBuilding()
        {
            yield return NewGame();
            Session.BalanceTaler = 10_000_000;
            yield return StartPlacing(Medium);
            var spot = MapAt(ScreenSpot(r => r.IsValid));
            Assert.IsTrue(new BuildLodgingCommand(ChaletSmall.Id, spot, Tool.YawDegrees).Execute(Session).Built);
            Tool.MoveTo(spot, true);
            Assert.AreEqual(PlacementIssue.SpaceTaken, Tool.Check.Issue);
            Assert.AreEqual(ApartmentIssueText.SpaceTaken, Tool.StepBar.Reason);
            Assert.IsFalse(Tool.StepBar.ConfirmButton.enabledSelf);
        }
    }
}
