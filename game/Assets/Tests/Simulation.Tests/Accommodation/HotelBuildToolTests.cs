using System.Linq;
using Mogul.Presentation.Buildings.Hotels;
using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Session;
using Mogul.Tools.Buildings;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tests.Accommodation
{
    /// <summary>
    /// Hotel placement in the accommodation tool (game-play-hotel-build-tool task 4.3): the smallest Straight preview facing
    /// downhill, moving and rotating around the entrance, validity text and tint, tree marks, Place, too little money and
    /// Cancel, driven through the tool's public methods in edit mode.
    /// </summary>
    public sealed class HotelBuildToolTests
    {
        public const string KitPath = "Assets/Mogul/Content/Prefabs/Buildings/Hotels/HotelKitSet.asset";

        private static readonly float2 At = HotelTestWorld.At;
        private GameObject _go;

        internal static AccommodationDesign SmallRegular => HotelCatalogue.Get(HotelSize.Small, HotelVariant.Regular);

        internal static ApartmentBuildTool NewTool(GameObject go, GameSession session)
        {
            var tool = go.AddComponent<ApartmentBuildTool>();
            tool.PickerAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(AccommodationPickerTests.PickerPath);
            tool.StepBarAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Mogul/UI/Build/BuildStepBar.uxml");
            tool.HotelKit = AssetDatabase.LoadAssetAtPath<HotelKitSet>(KitPath);
            tool.SessionOverride = session;
            return tool;
        }

        private ApartmentBuildTool Placing(GameSession session, AccommodationDesign design)
        {
            _go = new GameObject("accommodation tool");
            var tool = NewTool(_go, session);
            tool.Begin(new VisualElement());
            tool.ChooseDesign(design);
            Assert.AreEqual(ApartmentToolState.Place, tool.State);
            return tool;
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null)
            {
                var tool = _go.GetComponent<ApartmentBuildTool>();
                if (tool != null && tool.IsActive)
                {
                    tool.End();
                }

                Object.DestroyImmediate(_go);
            }
        }

        [Test]
        public void ChoosingSmallRegular_ShowsTheSmallestStraightPreview_FacingDownhill()
        {
            // Ground falling 2° towards +x: downhill is a yaw of 90°.
            var session = HotelTestWorld.Session();
            var field = session.Field;
            var t = math.tan(math.radians(2f));
            for (var z = 0; z < field.SizeZ; z++)
            {
                for (var x = 0; x < field.SizeX; x++)
                {
                    field.Heights[z * field.SizeX + x] = HotelTestWorld.Floor - x * field.Spacing * t;
                }
            }

            var tool = Placing(session, SmallRegular);
            Assert.AreEqual(new HotelLayout(SmallRegular.Hotel, HotelShape.Straight), tool.Layout);
            Assert.AreEqual(90f, tool.YawDegrees, 1e-3f, "the front faces downhill");
            Assert.AreEqual("Place the hotel", tool.StepBar.Title);
            StringAssert.StartsWith("Small Regular hotel", tool.StepBar.Figures);
            Assert.IsNotNull(tool.Preview.HotelView);
            Assert.AreEqual(tool.Layout, tool.Preview.HotelView.Layout);
            Assert.AreEqual(tool.HotelCheck.FloorAltitude, tool.Preview.HotelView.Placement.Value.FloorAltitude, 1e-3f, "floor and plinth from hotel-placement");
            Assert.AreEqual(0, session.Hotels.Count, "the preview never touches the session");
        }

        [Test]
        public void ValidSpot_ReadsGoodSpot_AndEnablesPlace()
        {
            var tool = Placing(HotelTestWorld.Session(), SmallRegular);
            tool.MoveTo(At, true);
            Assert.IsTrue(tool.HotelCheck.IsValid, tool.HotelCheck.Issue.ToString());
            Assert.AreEqual("Good spot for the hotel.", tool.StepBar.Reason);
            Assert.IsTrue(tool.StepBar.IsValid, "Place is enabled");
            Assert.IsFalse(tool.Preview.IsTinted);
        }

        [Test]
        public void RotateRightTwice_TurnsThirtyDegreesAroundTheEntrance_AndRechecks()
        {
            var tool = Placing(HotelTestWorld.Session(), SmallRegular);
            tool.MoveTo(At, true);
            var yaw = tool.YawDegrees;
            var checks = tool.Checks;
            tool.RotateRight();
            tool.RotateRight();
            Assert.AreEqual((yaw + 30f) % 360f, tool.YawDegrees, 1e-3f);
            Assert.AreEqual(At, tool.Centre, "the entrance block stays put");
            Assert.AreEqual(checks + 2, tool.Checks);
            Assert.AreEqual(tool.YawDegrees, tool.Preview.HotelView.transform.eulerAngles.y, 0.01f);
        }

        [Test]
        public void OutsideTheMap_AndOverAnApartment_AreInvalid_AndDisablePlace()
        {
            var session = HotelTestWorld.Session();
            var apartment = ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular);
            Assert.IsTrue(new BuildApartmentCommand(apartment, At + new float2(0f, -8f), 0f).Execute(session).Built);
            var tool = Placing(session, SmallRegular);

            tool.MoveTo(new float2(5f, 300f), true);
            Assert.AreEqual(HotelPlacementIssue.OutsideMap, tool.HotelCheck.Issue);
            Assert.AreEqual("Outside the map.", tool.StepBar.Reason);
            Assert.IsFalse(tool.StepBar.IsValid);

            tool.MoveTo(At, true);
            Assert.AreEqual(HotelPlacementIssue.SpaceTaken, tool.HotelCheck.Issue);
            Assert.AreEqual("Space taken by another building.", tool.StepBar.Reason);
            Assert.IsFalse(tool.StepBar.IsValid);
            Assert.IsTrue(tool.Preview.IsTinted, "the invalid colour");
            tool.Place();
            Assert.AreEqual(0, session.Hotels.Count);
            Assert.IsTrue(tool.IsActive);
        }

        [Test]
        public void ValidInAForest_MarksAndCountsTheTrees()
        {
            var trees = new[] { At + new float2(0f, -4f), At + new float2(-10f, -8f), At + new float2(10f, -8f), At + new float2(0f, 20f) };
            var tool = Placing(HotelTestWorld.Session(true, 1_000_000_000L, trees), SmallRegular);
            tool.MoveTo(At, true);
            tool.Rotate(-tool.YawDegrees);
            Assert.IsTrue(tool.HotelCheck.IsValid);
            Assert.AreEqual(3, tool.HotelCheck.Trees.Length);
            Assert.AreEqual(3, tool.Preview.MarkedTrees);
            StringAssert.EndsWith("3 trees removed", tool.StepBar.Figures);
            Assert.AreEqual("Good spot for the hotel.", tool.StepBar.Reason);
        }

        [Test]
        public void Place_BuildsTheHotel_ChargesTheShownPrice_AndEndsTheTool()
        {
            var session = HotelTestWorld.Session(true, 1_000_000_000L, At + new float2(0f, -4f));
            var tool = Placing(session, SmallRegular);
            tool.MoveTo(At, true);
            tool.Rotate(-tool.YawDegrees + 45f);
            var quote = tool.Quote;
            Assert.IsNotNull(quote);
            var before = session.BalanceTaler;
            tool.Place();
            Assert.IsFalse(tool.IsActive);
            var hotel = session.Hotels.All.Single();
            Assert.AreSame(hotel, tool.BuiltHotel);
            Assert.AreEqual(tool.Layout, hotel.Layout);
            Assert.AreEqual(At, hotel.Position.Value);
            Assert.AreEqual(45f, hotel.YawDegrees, 1e-3f);
            Assert.AreEqual(quote.TotalTaler, before - session.BalanceTaler);
            Assert.AreEqual(1, session.RemovedTrees.Count());
        }

        [Test]
        public void TooLittleMoney_BuildsNothing_AndShowsTheMoneyIsShort()
        {
            var session = HotelTestWorld.Session(true, 1_000L);
            var tool = Placing(session, SmallRegular);
            tool.MoveTo(At, true);
            Assert.IsTrue(tool.HotelCheck.IsValid);
            Assert.IsFalse(tool.StepBar.Affordability.IsOk, "the step bar shows the money is short");
            tool.Place();
            Assert.AreEqual(0, session.Hotels.Count);
            Assert.AreEqual(1_000L, session.BalanceTaler);
            Assert.IsTrue(tool.IsActive);
        }

        [Test]
        public void CancelInAForest_LeavesEveryTree_AndShowsTheChoiceAgain()
        {
            var session = HotelTestWorld.Session(true, 1_000_000_000L, At + new float2(0f, -4f), At + new float2(10f, -8f));
            var tool = Placing(session, SmallRegular);
            tool.MoveTo(At, true);
            tool.SetLayout(tool.Layout.WithSections(HotelSide.Right, 2, out _));
            Assert.IsTrue(tool.HotelCheck.Trees.Length > 0);
            tool.Back();
            Assert.AreEqual(ApartmentToolState.ChooseDesign, tool.State);
            Assert.IsNull(tool.Preview);
            Assert.AreEqual(0, session.RemovedTrees.Count());
            Assert.AreEqual(0, session.Hotels.Count);
            Assert.AreEqual(HotelPlacementIssue.None, session.CheckHotel(tool.Layout, At, 0f).Issue, "later checks don't see the preview");
        }
    }
}
