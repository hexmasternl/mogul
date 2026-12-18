using System.Collections;
using System.Linq;
using Mogul.Simulation.Services;
using Mogul.Simulation.Visitors;
using Mogul.Tools.Services;
using Mogul.UI.Build.Services;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The two lot cards, the entry road in the preview and its connection hint (game-play-parking-lot-upgrade 2.2).</summary>
    public sealed partial class ServiceBuildToolTests
    {
        private IEnumerator StartPlacing(ServiceCard lotCard, bool touch)
        {
            yield return StartTool();
            var card = Tool.Picker.CardOf(lotCard.Key);
            Assert.IsNotNull(card, lotCard.Key);
            Tool.Picker.Root.Q<ScrollView>("service-picker-scroll").ScrollTo(card);
            yield return null;
            yield return null;
            Click(card, touch);
            yield return null;
            Assert.IsTrue(Tool.IsPlacingLot);
            Assert.IsNotNull(Tool.Preview.Lot);
        }

        /// <summary>
        /// A valid lot spot (at the tool's lot size) whose entry road, at yaw <c>yaw</c>, ends 2 m from the main road on
        /// the lot's side; null when the map has none.
        /// </summary>
        private static (float2 Centre, float Yaw)? ConnectingSpot(float2 size, string typeId)
        {
            var main = Session.Roads.MainRoad;
            if (main == null)
            {
                return null;
            }

            var points = main.Points;
            for (var i = 0; i + 1 < points.Count; i++)
            {
                for (var t = 0.25f; t < 1f; t += 0.25f)
                {
                    var p = math.lerp(points[i], points[i + 1], t);
                    for (var yaw = 0f; yaw < 360f; yaw += ServiceBuildTool.RotateStepDegrees)
                    {
                        var forward = ServiceBuildingPlacement.ToWorld(float2.zero, yaw, new float2(0f, 1f));
                        var centre = p - forward * (size.y * 0.5f + 8f + 2f);
                        if (Session.CheckParkingLot(centre, yaw, size, typeId).IsValid
                            && Session.Roads.IsReachable(ParkingLotDesign.EntryRoadEndOf(centre, yaw, size), 5f))
                        {
                            return (centre, yaw);
                        }
                    }
                }
            }

            return null;
        }

        private IEnumerator TurnTo(float yaw)
        {
            var guard = 0;
            while (math.abs(math.fmod(Tool.YawDegrees - yaw + 720f, 360f)) > 0.5f && guard++ < 24)
            {
                Click(Tool.RotateRightButton, touch: true);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator LotTypes_TwoCards_EachWithPictureAndPrice()
        {
            yield return NewGame();
            yield return StartTool();
            var small = Tool.Picker.CardOf(ServiceBuildTool.ParkingLotCard.Key);
            var large = Tool.Picker.CardOf(ServiceBuildTool.LargeParkingLotCard.Key);
            Assert.IsNotNull(small, "a Parking lot card");
            Assert.IsNotNull(large, "a Large parking lot card");
            Assert.AreNotEqual(ServiceBuildTool.ParkingLotCard.Key, ServiceBuildTool.LargeParkingLotCard.Key);
            var smallTexts = small.Query<Label>().ToList().Select(l => l.text).ToList();
            var largeTexts = large.Query<Label>().ToList().Select(l => l.text).ToList();
            CollectionAssert.Contains(largeTexts, "Large parking lot");
            Assert.IsTrue(largeTexts.Any(t => t.Contains("240 spaces")), string.Join(" | ", largeTexts));
            Assert.IsTrue(largeTexts.Any(t => t.Contains("50–150 m")), string.Join(" | ", largeTexts));
            Assert.IsTrue(smallTexts.Any(t => t.Contains("60 spaces")), string.Join(" | ", smallTexts));
            Assert.AreEqual(ParkingLotTypes.Large.Id, ServiceBuildTool.LargeParkingLotCard.ThumbnailId);
            Assert.AreNotEqual(ServiceBuildTool.ParkingLotCard.Price, ServiceBuildTool.LargeParkingLotCard.Price);
        }

        [UnityTest]
        public IEnumerator LargeLot_PlacedByTouch_WithConfirm([Values(false, true)] bool touch)
        {
            if (touch)
            {
                AddDevices();
            }

            yield return NewGame();
            yield return StartPlacing(ServiceBuildTool.LargeParkingLotCard, touch);
            Assert.AreEqual(new float2(80f, 50f), Tool.LotSize, "the Large lot starts at 80 × 50 m");
            var spot = (float2?)null;
            var field = Session.Field;
            for (var z = 80f; z < field.DepthMetres - 80f && !spot.HasValue; z += 40f)
            {
                for (var x = 80f; x < field.WidthMetres - 80f; x += 40f)
                {
                    if (Session.CheckParkingLot(new float2(x, z), Tool.YawDegrees, Tool.LotSize, ParkingLotTypes.Large.Id).IsValid)
                    {
                        spot = new float2(x, z);
                        break;
                    }
                }
            }

            if (!spot.HasValue)
            {
                Assert.Inconclusive("no spot for a Large parking lot on the map");
            }

            Tool.MoveTo(spot.Value, true);
            yield return null;
            Assert.IsTrue(Tool.Check.IsValid, Tool.Check.Issue.ToString());
            Click(Tool.StepBar.ConfirmButton, touch);
            yield return null;
            Assert.AreEqual(1, Session.ParkingLots.Count);
            Assert.AreEqual(ParkingLotTypes.Large.Id, Session.ParkingLots.All[0].TypeId);
        }

        [UnityTest]
        public IEnumerator LotPreview_ResizeByTouch_RotateByTouch_AndEntryRoad()
        {
            AddDevices();
            yield return NewGame();
            yield return StartPlacingLot(true);
            Tool.MoveTo(LotSpot(r => r.IsValid), true);
            yield return null;
            Assert.AreEqual(new float2(40f, 25f), Tool.LotSize);
            var fixedCorner = Tool.LotCorner(0);
            var right = ServiceBuildingPlacement.ToWorld(float2.zero, Tool.YawDegrees, new float2(1f, 0f));
            Tool.ResizeLot(2, Tool.LotCorner(2) + right * 20f);
            Assert.AreEqual(new float2(60f, 25f), Tool.LotSize, "20 m more along the long side");
            StringAssert.Contains("90 spaces", Tool.StepBar.Figures);
            Tool.ResizeLot(2, Tool.LotCorner(2) + right * 40f);
            Assert.AreEqual(60f, Tool.LotSize.x, "a Parking lot stops at 60 m");
            Assert.Less(math.distance(fixedCorner, Tool.LotCorner(0)), 0.01f);

            var yaw = Tool.YawDegrees;
            Click(Tool.RotateRightButton, touch: true);
            yield return null;
            Click(Tool.RotateRightButton, touch: true);
            yield return null;
            Assert.AreEqual(math.fmod(yaw + 30f, 360f), Tool.YawDegrees, 0.01f, "two taps turn it 30° clockwise");
            Assert.AreEqual(Tool.YawDegrees, Tool.Preview.Lot.YawDegrees, 0.01f, "the preview, entry road included, turns with it");
            Assert.IsNotNull(Tool.Preview.Lot.EntryRoadRenderer, "the preview draws the entry road");
            Assert.IsTrue(Tool.StepBar.Figures.Contains(ServiceBuildTool.ConnectsText) || Tool.StepBar.Figures.Contains(ServiceBuildTool.NotConnectedText),
                "the connection hint is always shown");
        }

        [UnityTest]
        public IEnumerator LotPreview_ConnectsInThePreview_AndWrongSide()
        {
            AddDevices();
            yield return NewGame();
            yield return StartPlacingLot(true);
            var found = ConnectingSpot(Tool.LotSize, ParkingLotTypes.Small.Id);
            if (!found.HasValue)
            {
                Assert.Inconclusive("no lot spot by the main road on this map");
            }

            var (centre, yaw) = found.Value;
            // Wrong side first: the entry road points away from the road.
            yield return TurnTo(math.fmod(yaw + 180f, 360f));
            Tool.MoveTo(centre, true);
            yield return null;
            Assert.IsFalse(Tool.LotConnected);
            StringAssert.Contains(ServiceBuildTool.NotConnectedText, Tool.StepBar.Figures);
            Assert.IsFalse(Tool.Preview.Lot.EntryRoadConnectedTint, "the entry road stays in the road look");

            for (var i = 0; i < 12; i++)
            {
                Click(Tool.RotateRightButton, touch: true);
                yield return null;
            }

            Tool.MoveTo(centre, true);
            yield return null;
            Assert.IsTrue(Tool.LotConnected, "turned 180°, the entry road ends by the road");
            StringAssert.Contains(ServiceBuildTool.ConnectsText, Tool.StepBar.Figures);
            Assert.IsTrue(Tool.Preview.Lot.EntryRoadConnectedTint, "the entry road shows in the valid tint");
        }

        [UnityTest]
        public IEnumerator LargeLot_Cancel_BuildsNothing()
        {
            AddDevices();
            yield return NewGame();
            yield return StartPlacing(ServiceBuildTool.LargeParkingLotCard, true);
            var balance = Session.BalanceTaler;
            Click(Tool.StepBar.CancelButton, touch: true);
            yield return null;
            yield return null;
            Assert.IsFalse(Tool.IsActive);
            Assert.AreEqual(0, Session.ParkingLots.Count);
            Assert.AreEqual(balance, Session.BalanceTaler);
        }
    }
}
