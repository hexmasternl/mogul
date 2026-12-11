using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services;
using Mogul.Simulation.Visitors;
using Mogul.Tools.Services;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Parking lot entry of the Services build tool (game-play-visitor-spawning 3.2).</summary>
    public sealed partial class ServiceBuildToolTests
    {
        /// <summary>A map spot where a lot can go (and, when asked, one that clears trees).</summary>
        private static float2 LotSpot(System.Func<ServiceBuildingPlacementResult, bool> wanted)
        {
            var spot = FindLotSpot(wanted);
            if (!spot.HasValue)
            {
                Assert.Inconclusive("no such parking lot spot on the map");
            }

            return spot.Value;
        }

        private static float2? FindLotSpot(System.Func<ServiceBuildingPlacementResult, bool> wanted)
        {
            var field = Session.Field;
            for (var z = 60f; z < field.DepthMetres - 60f; z += 30f)
            {
                for (var x = 60f; x < field.WidthMetres - 60f; x += 30f)
                {
                    var at = new float2(x, z);
                    if (wanted(Session.CheckParkingLot(at, Tool != null ? Tool.YawDegrees : 0f))) // at the yaw the tool places with
                    {
                        return at;
                    }
                }
            }

            return null;
        }

        private IEnumerator StartPlacingLot(bool touch)
        {
            yield return StartTool();
            var lotCard = Tool.Picker.CardOf(ServiceBuildTool.ParkingLotCard.Key);
            Tool.Picker.Root.Q<ScrollView>("service-picker-scroll").ScrollTo(lotCard); // the picker scrolls: the lot is on its second row
            yield return null;
            yield return null;
            Click(lotCard, touch);
            yield return null;
            Assert.IsTrue(Tool.IsPlacingLot, $"the card starts placing a parking lot");
            Assert.IsNotNull(Tool.Preview.Lot, "the preview is a lot");
        }

        [UnityTest]
        public IEnumerator ParkingLot_PlacedByTouch_WithConfirm()
        {
            AddDevices();
            yield return NewGame();
            yield return StartPlacingLot(true);
            var spot = LotSpot(r => r.IsValid);
            Tool.MoveTo(spot, true);
            yield return null;
            Assert.IsTrue(Tool.Check.IsValid, Tool.Check.Issue.ToString());
            Assert.AreEqual(0, Session.ParkingLots.Count, "moving never builds");
            var balance = Session.BalanceTaler;
            Click(Tool.StepBar.ConfirmButton, touch: true);
            yield return null;
            Assert.IsFalse(Tool.IsActive, "placing ends the tool");
            Assert.AreEqual(1, Session.ParkingLots.Count, "Confirm builds the lot");
            Assert.Less(math.distance(spot, Session.ParkingLots.All[0].Centre), 0.5f);
            Assert.Less(Session.BalanceTaler, balance, "the lot is paid for");
            Assert.AreSame(Session.ParkingLots.All[0], Tool.BuiltLot);
            var presenter = Object.FindFirstObjectByType<ServiceBuildingPresenter>();
            Assert.IsNotNull(presenter);
            Assert.AreEqual(1, presenter.Lots.Count, "the lot is shown");
            Assert.AreEqual(Session.ParkingLots.All[0].Id, presenter.Lots[0].LotId);
        }

        [UnityTest]
        public IEnumerator ParkingLot_Cancel_LeavesNoTrace_AndRemovesNoTree()
        {
            AddDevices();
            yield return NewGame();
            yield return StartPlacingLot(true);
            // A spot that would clear trees where the map has one in the valley (the default map may have none).
            var spot = FindLotSpot(r => r.IsValid && r.Trees.Length > 0) ?? LotSpot(r => r.IsValid);
            Tool.MoveTo(spot, true);
            yield return null;
            Assert.AreEqual(Tool.Check.Trees.Length, Tool.Preview.MarkedTrees, "the trees it would clear are marked");
            var trees = StandingTreeInstances();
            var balance = Session.BalanceTaler;
            Click(Tool.StepBar.CancelButton, touch: true);
            yield return null;
            yield return null;
            Assert.IsFalse(Tool.IsActive);
            Assert.AreEqual(0, Session.ParkingLots.Count);
            Assert.AreEqual(balance, Session.BalanceTaler);
            Assert.AreEqual(trees, StandingTreeInstances(), "no tree was removed");
            Assert.IsNull(GameObject.Find("Parking lot preview"), "the preview is gone");
        }

        [UnityTest]
        public IEnumerator ParkingLot_CardAndButtons_AreAtLeast44Pixels()
        {
            yield return NewGame();
            yield return StartTool();
            var card = Tool.Picker.CardOf(ServiceBuildTool.ParkingLotCard.Key);
            Assert.IsNotNull(card, "the Services picker offers a Parking lot");
            yield return null;
            Assert.GreaterOrEqual(card.layout.width + 0.5f, 44f);
            Assert.GreaterOrEqual(card.layout.height + 0.5f, 44f);
            Tool.Picker.Root.Q<ScrollView>("service-picker-scroll").ScrollTo(card);
            yield return null;
            yield return null;
            Click(card);
            yield return null;
            yield return null;
            foreach (var button in Tool.StepBar.Root.Query<Button>().ToList().Where(b => b.resolvedStyle.display != DisplayStyle.None))
            {
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} width {button.layout}");
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} height {button.layout}");
            }
        }

        [UnityTest]
        public IEnumerator ParkingLot_ResizeHandles_ChangeSpacesAndPrice()
        {
            yield return NewGame();
            yield return StartPlacingLot(false);
            Tool.MoveTo(LotSpot(r => r.IsValid), true);
            yield return null;
            yield return null;
            Assert.AreEqual(4, Tool.LotHandles.Count(h => h != null), "four corner handles");
            foreach (var handle in Tool.LotHandles)
            {
                Assert.AreEqual(44f, handle.style.width.value.value, "44 reference pixels");
                Assert.AreEqual(44f, handle.style.height.value.value);
                Assert.IsTrue(handle.ClassListContains("panel"), "a press on a handle is a UI press, not a map tap");
            }

            var price = Tool.StepBar.Quote.TotalTaler;
            var fixedCorner = Tool.LotCorner(0);
            var far = Tool.LotCorner(2);
            Tool.ResizeLot(2, far + (far - fixedCorner) * 0.3f);
            Assert.Greater(Tool.LotSize.x * Tool.LotSize.y, ParkingLotDesign.FootprintM.x * ParkingLotDesign.FootprintM.y, "dragging out grows the lot");
            Assert.Less(math.distance(fixedCorner, Tool.LotCorner(0)), 0.01f, "the opposite corner stays put");
            if (Tool.Check.IsValid)
            {
                Assert.Greater(Tool.StepBar.Quote.TotalTaler, price, "a bigger lot costs more");
            }

            StringAssert.Contains("spaces", Tool.StepBar.Figures);
            if (!Tool.LotConnected)
            {
                StringAssert.Contains(ServiceBuildTool.NotConnectedText, Tool.StepBar.Figures);
            }
        }
    }
}
