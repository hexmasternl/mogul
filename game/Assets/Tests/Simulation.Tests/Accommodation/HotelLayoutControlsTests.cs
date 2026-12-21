using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Session;
using Mogul.Tools.Buildings;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tests.Accommodation
{
    /// <summary>
    /// The hotel layout controls on the step bar (game-play-hotel-build-tool task 4.4; hotel-build-tool "Editing the layout
    /// during placement"): Shape and − / + per wing, the limits, the live rooms, guests and price, and a wider hotel
    /// running onto steep ground. Driven through the controls' own buttons in edit mode.
    /// </summary>
    public sealed class HotelLayoutControlsTests
    {
        private static readonly float2 At = HotelTestWorld.At;
        private GameObject _go;

        private ApartmentBuildTool Placing(GameSession session, AccommodationDesign design)
        {
            _go = new GameObject("accommodation tool");
            var tool = HotelBuildToolTests.NewTool(_go, session);
            tool.Prefabs = UnityEditor.AssetDatabase.LoadAssetAtPath<Mogul.Presentation.Buildings.ApartmentPrefabSet>(
                "Assets/Mogul/Content/Prefabs/Buildings/Apartments/ApartmentPrefabSet.asset");
            tool.Begin(new VisualElement());
            tool.ChooseDesign(design);
            Assert.AreEqual(ApartmentToolState.Place, tool.State);
            tool.MoveTo(At, true);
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
        public void HotelPlacement_ShowsTheLayoutRow_AboveTheButtons()
        {
            var tool = Placing(HotelTestWorld.Session(), HotelBuildToolTests.SmallRegular);
            Assert.IsNotNull(tool.LayoutRow);
            var buttons = tool.StepBar.Root.Q("step-bar-buttons");
            Assert.AreSame(buttons.parent, tool.LayoutRow.parent, "a second row of the step bar");
            Assert.Less(tool.LayoutRow.parent.IndexOf(tool.LayoutRow), buttons.parent.IndexOf(buttons), "above Back / Place / Cancel");
            Assert.AreEqual("Straight", tool.StraightButton.text);
            Assert.AreEqual("Angled", tool.AngledButton.text);
            Assert.IsTrue(tool.StraightButton.ClassListContains("step-bar__layout-shape--selected"));
            Assert.IsFalse(tool.AngledButton.ClassListContains("step-bar__layout-shape--selected"));
            Assert.AreEqual("0", tool.LeftCountLabel.text);
            Assert.AreEqual("0", tool.RightCountLabel.text);
            Assert.IsFalse(tool.LeftRemoveButton.enabledSelf, "no sections: − disabled");
            Assert.IsTrue(tool.LeftAddButton.enabledSelf);
            StringAssert.Contains("· 18 rooms", tool.StepBar.Figures);
            StringAssert.Contains("36 guests", tool.StepBar.Figures);
        }

        [Test]
        public void ApartmentPlacement_HasNoLayoutRow()
        {
            var tool = Placing(HotelTestWorld.Session(), AccommodationDesign.All[0]);
            Assert.IsFalse(tool.Design.IsHotel);
            Assert.IsNull(tool.LayoutRow);
            Assert.IsNull(tool.StepBar.Root.Q("step-bar-hotel-layout"));
        }

        [Test]
        public void WidenTheRightWingTwice_Gives42Rooms_And84Guests_WithTheEntranceUnmoved()
        {
            var tool = Placing(HotelTestWorld.Session(), HotelBuildToolTests.SmallRegular);
            var price = tool.Quote.TotalTaler;
            var entrance = tool.Preview.HotelView.transform.position;

            HotelPickerTests.Press(tool.RightAddButton);
            HotelPickerTests.Press(tool.RightAddButton);

            Assert.AreEqual(2, tool.Layout.RightSections);
            Assert.AreEqual(0, tool.Layout.LeftSections);
            Assert.AreEqual("2", tool.RightCountLabel.text);
            Assert.AreEqual("0", tool.LeftCountLabel.text);
            Assert.AreEqual(At, tool.Centre, "the entrance block stays where it is");
            Assert.AreEqual(entrance.x, tool.Preview.HotelView.transform.position.x, 1e-3f);
            Assert.AreEqual(entrance.z, tool.Preview.HotelView.transform.position.z, 1e-3f);
            Assert.AreEqual(tool.Layout, tool.Preview.HotelView.Layout, "the preview follows at once");
            StringAssert.Contains("42 rooms", tool.StepBar.Figures);
            StringAssert.Contains("84 guests", tool.StepBar.Figures);
            Assert.Greater(tool.Quote.TotalTaler, price, "the price follows the rooms");
            Assert.IsTrue(tool.RightRemoveButton.enabledSelf);
        }

        [Test]
        public void SmallHotelWithFourSectionsOnTheLeft_DisablesPlus_KeepsMinus()
        {
            var tool = Placing(HotelTestWorld.Session(), HotelBuildToolTests.SmallRegular);
            Assert.AreEqual(4, tool.Layout.Design.MaxSectionsPerWing, "a Small hotel takes 4 sections per wing");
            for (var i = 0; i < 4; i++)
            {
                HotelPickerTests.Press(tool.LeftAddButton);
            }

            Assert.AreEqual(4, tool.Layout.LeftSections);
            Assert.IsFalse(tool.LeftAddButton.enabledSelf, "+ disabled at the limit");
            Assert.IsTrue(tool.LeftRemoveButton.enabledSelf, "− still enabled");
            Assert.IsTrue(tool.RightAddButton.enabledSelf, "the other wing is not at its limit");

            tool.ChangeSections(HotelSide.Left, 1);
            Assert.AreEqual(4, tool.Layout.LeftSections, "nothing beyond the limit");
        }

        [Test]
        public void SwitchToAngled_KeepsTheRooms_AndChecksAgain()
        {
            var tool = Placing(HotelTestWorld.Session(), HotelBuildToolTests.SmallRegular);
            tool.ChangeSections(HotelSide.Left, 2);
            tool.ChangeSections(HotelSide.Right, 2);
            var rooms = HotelCapacity.Rooms(tool.Layout);
            var checks = tool.Checks;

            HotelPickerTests.Press(tool.AngledButton);

            Assert.AreEqual(HotelShape.Angled, tool.Layout.Shape);
            Assert.AreEqual(rooms, HotelCapacity.Rooms(tool.Layout), "the rooms stay the same");
            Assert.Greater(tool.Checks, checks, "the spot is checked again");
            Assert.AreEqual(HotelShape.Angled, tool.Preview.HotelView.Layout.Shape);
            Assert.IsTrue(tool.AngledButton.ClassListContains("step-bar__layout-shape--selected"));
            Assert.IsFalse(tool.StraightButton.ClassListContains("step-bar__layout-shape--selected"));
            StringAssert.Contains($"{rooms} rooms", tool.StepBar.Figures);

            HotelPickerTests.Press(tool.StraightButton);
            Assert.AreEqual(HotelShape.Straight, tool.Layout.Shape);
        }

        [Test]
        public void WiderHotelOntoSteepGround_ReadsTooSteep_AndDisablesPlace()
        {
            // Flat inside the smallest hotel's reach around the entrance, a 20° cone beyond it: widening runs a wing out
            // onto the steep ground.
            var session = HotelTestWorld.Session();
            var reach = 0f;
            foreach (var rect in HotelFootprint.For(HotelBuildToolTests.SmallRegular.SmallestHotelLayout, At, 0f))
            {
                rect.Bounds(out var min, out var max);
                reach = math.max(reach, math.max(math.length(min - At), math.length(max - At)));
            }

            reach += 2f;
            var field = session.Field;
            var t = math.tan(math.radians(20f));
            for (var z = 0; z < field.SizeZ; z++)
            {
                for (var x = 0; x < field.SizeX; x++)
                {
                    var d = math.length(new float2(x, z) * field.Spacing - At);
                    field.Heights[z * field.SizeX + x] = HotelTestWorld.Floor - math.max(0f, d - reach) * t;
                }
            }

            var tool = Placing(session, HotelBuildToolTests.SmallRegular);
            Assert.IsTrue(tool.HotelCheck.IsValid, tool.HotelCheck.Issue.ToString());
            Assert.IsTrue(tool.StepBar.IsValid);

            for (var i = 0; i < 4 && tool.HotelCheck.IsValid; i++)
            {
                HotelPickerTests.Press(tool.RightAddButton);
            }

            Assert.AreEqual(HotelPlacementIssue.TooSteep, tool.HotelCheck.Issue);
            Assert.AreEqual("Ground too steep here.", tool.StepBar.Reason);
            Assert.IsFalse(tool.StepBar.IsValid, "Place is disabled");
            Assert.IsTrue(tool.Preview.IsTinted);
        }
    }
}
