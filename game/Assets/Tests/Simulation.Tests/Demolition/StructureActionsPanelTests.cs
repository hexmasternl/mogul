using System.Linq;
using Mogul.Simulation.Demolition;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Viewing;
using Mogul.UI.Details;
using Mogul.UI.Hud;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.UIElements;
using static Mogul.Tests.Demolition.DemolitionTestWorld;

namespace Mogul.Tests.Demolition
{
    /// <summary>
    /// Selecting slopes and parking lots, the Demolish and Move buttons in the details panels and the demolition
    /// confirmation (game-play-demolish-move-structures 7.1, 7.2, 7.3).
    /// </summary>
    public sealed class StructureActionsPanelTests
    {
        [TearDown]
        public void TearDown() => WorldSelectionHub.Reset();

        /// <summary>The confirmation's named elements, as the HUD document has them.</summary>
        private static VisualElement ConfirmRoot()
        {
            var root = new VisualElement { name = "details-confirm" };
            root.Add(new Label { name = "details-confirm-message" });
            root.Add(new Button { name = "details-confirm-ok" });
            root.Add(new Button { name = "details-confirm-cancel" });
            return root;
        }

        /// <summary>A HUD root with the details panel's named elements, as the HUD document has them.</summary>
        private static VisualElement DetailsHud()
        {
            var hud = new VisualElement();
            var instance = new VisualElement { name = DetailsPanel.InstanceName };
            var frame = new VisualElement { name = "details-frame" };
            var panel = new VisualElement { name = "details-panel" };
            panel.Add(new Label { name = "details-title" });
            panel.Add(new Button { name = "details-close" });
            panel.Add(new ScrollView { name = "details-body" });
            panel.Add(ConfirmRoot());
            frame.Add(panel);
            instance.Add(frame);
            hud.Add(instance);
            return hud;
        }

        // 7.1 — structure-demolition "Tap a slope", "Slope panel".
        [Test]
        public void TapASlope_FindsIt_AndItsPanelHasDemolish()
        {
            var session = Hill();
            var lift = BuildTBar(session);
            var slope = BuildSlopeBeside(session, lift.Id);
            var ends = session.LiftEnds().First(e => e.LiftId == lift.Id);
            var middle = (ends.Entrance + ends.Exit) * 0.5f + new float2(25f, 0f);

            Assert.AreSame(slope, session.SlopeNetwork.SlopeAt(middle), "a tap on the slope finds it");
            var panel = new SlopeDetailsContent(() => session, slope.Id);
            panel.Refresh();
            Assert.IsTrue(panel.IsValid);
            Assert.AreEqual(new StructureRef(StructureKind.Slope, slope.Id), panel.Actions.Structure);
            Assert.IsNotNull(panel.Actions.DemolishButton);
            Assert.IsNull(panel.Actions.MoveButton, "a slope cannot be moved");
        }

        // 7.1 — structure-demolition "Tap a parking lot", "Parking lot panel".
        [Test]
        public void TapAParkingLot_FindsIt_AndItsPanelHasDemolishAndMove()
        {
            var session = Create();
            var lot = BuildParkingLot(session);

            Assert.AreEqual(lot.Id, session.ParkingLotAt(lot.Centre), "a tap on the lot finds it");
            var panel = new ParkingLotDetailsContent(() => session, lot.Id);
            panel.Refresh();
            Assert.AreEqual(new StructureRef(StructureKind.ParkingLot, lot.Id), panel.Actions.Structure);
            Assert.IsNotNull(panel.Actions.DemolishButton);
            Assert.IsNotNull(panel.Actions.MoveButton);
        }

        // 7.2 — structure-demolition "Demolish a bar": the button opens the confirmation, nothing changes yet.
        [Test]
        public void DemolishABar_OpensTheConfirmation_NothingChanges()
        {
            var session = Create();
            var bar = AddBar(session);
            var balance = session.BalanceTaler;
            var panel = new FoodAndDrinkDetailsContent(() => session, bar.Id);
            panel.Refresh();

            Assert.AreEqual(StructureActionsBlock.DemolishText, panel.Actions.DemolishButton.text);
            panel.Actions.Open();

            Assert.IsTrue(panel.Actions.IsOpen);
            StringAssert.Contains(panel.Actions.Quote.Name, panel.Actions.NameLabel.text);
            Assert.AreEqual("Refund: " + HudFormat.Taler(panel.Actions.Quote.RefundTaler), panel.Actions.RefundLabel.text);
            Assert.AreEqual(balance, session.BalanceTaler, "opening the confirmation books nothing");
            Assert.IsTrue(panel.IsValid, "the bar is still there");
        }

        // 7.2 — building-relocation "Move a hotel": the hotel panel's Move starts the move tool for that hotel.
        [Test]
        public void MoveAHotel_FromItsPanel_StartsTheMoveTool()
        {
            var session = Create();
            var hotel = AddHotel(session);
            var building = new StructureRef(StructureKind.Hotel, hotel.Id);
            var panel = new AccommodationDetailsContent(() => session, building, new ConfirmDialog(ConfirmRoot()));
            var previous = StructureActions.MoveStarter;
            StructureRef? started = null;
            StructureActions.MoveStarter = s => { started = s; return true; };
            try
            {
                Assert.IsNotNull(panel.Actions.MoveButton);
                Assert.AreEqual(StructureActionsBlock.MoveText, panel.Actions.MoveButton.text);
                Assert.IsTrue(StructureActions.StartMove(panel.Actions.Structure));
                Assert.AreEqual(building, started);
            }
            finally
            {
                StructureActions.MoveStarter = previous;
            }
        }

        // 7.2 — building-relocation "No move for lifts".
        [Test]
        public void NoMoveForLifts()
        {
            var session = Hill();
            var lift = BuildTBar(session);
            var panel = new LiftDetailsContent(() => session, lift.Id);

            Assert.IsNull(panel.Actions.MoveButton, "lifts are rebuilt, not moved");
            Assert.IsNotNull(panel.Actions.DemolishButton);
        }

        // 7.2 — structure-demolition "Touch only": buttons are 44 × 44 px and nothing needs hover or right-click.
        [Test]
        public void TouchOnly_ButtonsAreLargeEnough()
        {
            var session = Create();
            var bar = AddBar(session);
            var actions = new FoodAndDrinkDetailsContent(() => session, bar.Id).Actions;
            actions.Open();

            foreach (var button in new[] { actions.DemolishButton, actions.MoveButton, actions.ConfirmButton, actions.CancelButton })
            {
                Assert.GreaterOrEqual(button.style.minWidth.value.value, StructureActionsBlock.MinTargetPx, button.name);
                Assert.GreaterOrEqual(button.style.minHeight.value.value, StructureActionsBlock.MinTargetPx, button.name);
            }

            Assert.AreEqual(StructureActionsBlock.CancelText, actions.CancelButton.text, "an on-screen Cancel");
        }

        // 7.3 — structure-demolition "Cancelled".
        [Test]
        public void Cancelled_ChangesNothing()
        {
            var session = Create();
            var bar = AddBar(session);
            var balance = session.BalanceTaler;
            var panel = new FoodAndDrinkDetailsContent(() => session, bar.Id);
            panel.Actions.Open();

            panel.Actions.Cancel();

            Assert.IsFalse(panel.Actions.IsOpen);
            Assert.IsNull(panel.Actions.Quote);
            Assert.AreEqual(balance, session.BalanceTaler);
            Assert.IsTrue(panel.IsValid, "the bar stays");
        }

        // 7.3 — structure-demolition "Lift amounts": refund at 80 % condition, the fee and the net.
        [Test]
        public void LiftAmounts_RefundFeeAndNet()
        {
            var session = Hill();
            var lift = BuildTBar(session);
            session.Maintenance.SetCondition(lift.Id, 80.0);
            var buildValue = session.BuildValueOf(new StructureRef(StructureKind.Lift, lift.Id));
            var panel = new LiftDetailsContent(() => session, lift.Id);

            panel.Actions.Open();

            var refund = ResaleValue.Refund(buildValue, 0, session.Maintenance.ConditionOf(lift.Id).Percent / 100.0); // set to 80 %
            var fee = ResaleValue.LiftFee(buildValue);
            Assert.AreEqual(refund, panel.Actions.Quote.RefundTaler);
            Assert.AreEqual(fee, panel.Actions.Quote.FeeTaler);
            Assert.AreEqual("Refund: " + HudFormat.Taler(refund), panel.Actions.RefundLabel.text);
            Assert.AreEqual("Demolition fee: " + HudFormat.Taler(fee), panel.Actions.FeeLabel.text);
            var net = refund - fee;
            Assert.AreEqual((net >= 0 ? "Net to receive: " : "Net to pay: ") + HudFormat.Taler(System.Math.Abs(net)), panel.Actions.NetLabel.text);
        }

        // 7.3 — structure-demolition "Cannot pay the fee".
        [Test]
        public void CannotPayTheFee_ConfirmDisabled_WithReason()
        {
            var session = Hill();
            var lift = BuildTBar(session);
            session.Maintenance.SetCondition(lift.Id, 0.0);
            session.BalanceTaler = 0;
            var panel = new LiftDetailsContent(() => session, lift.Id);

            panel.Actions.Open();

            var quote = panel.Actions.Quote;
            Assume.That(quote.NetTaler, Is.LessThan(0), "a worn-out lift costs more to clear than it returns");
            Assert.IsFalse(panel.Actions.ConfirmButton.enabledSelf);
            Assert.AreEqual(quote.BlockedText(0), panel.Actions.BlockedLabel.text);
            panel.Actions.Confirm();
            Assert.IsFalse(session.IsLiftDemolishing(lift.Id), "Confirm does nothing while blocked");
            Assert.AreEqual(0, session.BalanceTaler);
        }

        // 7.3 — structure-demolition "Panel closes".
        [Test]
        public void PanelCloses_AfterConfirm()
        {
            var session = Create();
            var bar = AddBar(session);
            var details = new DetailsPanel(DetailsHud());
            var content = new FoodAndDrinkDetailsContent(() => session, bar.Id);
            details.Show(content);
            System.Action<StructureRef> close = _ => details.Close();
            StructureActions.Demolished += close;
            try
            {
                content.Actions.Open();
                var net = content.Actions.Quote.NetTaler;
                var balance = session.BalanceTaler;
                content.Actions.Confirm();

                Assert.IsFalse(details.IsOpen, "the panel closes");
                Assert.IsFalse(content.IsValid, "the bar is gone");
                Assert.AreEqual(balance + net, session.BalanceTaler, "the balance moves by the confirmed net");
            }
            finally
            {
                StructureActions.Demolished -= close;
            }
        }
    }
}
