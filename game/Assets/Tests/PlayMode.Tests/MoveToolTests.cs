using System.Collections;
using Mogul.Presentation.Demolition;
using Mogul.Presentation.Session;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Tools.Buildings;
using Mogul.UI.Build;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The move preview (game-play-demolish-move-structures task 6.2, building-relocation spec).</summary>
    public sealed class MoveToolTests : HudFixture
    {
        private static GameSession Session => SimulationRunner.Current.Session;

        public static BuiltServiceBuilding BuildGarage(float2? avoid = null)
        {
            var design = ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.MaintenanceGarageId);
            var spot = ServiceBuildingPresenterTests.FindSpot(Session, design, 0f, r => r.IsValid, avoid);
            var result = new BuildServiceBuildingCommand(design.Id, spot, 0f).Execute(Session);
            Assert.IsTrue(result.Built);
            return result.Building;
        }

        private static MoveTool StartMove(StructureRef structure)
        {
            Assert.IsTrue(StructureActions.StartMove(structure), "the move preview starts");
            var tool = Object.FindFirstObjectByType<MoveTool>();
            Assert.IsNotNull(tool);
            Assert.IsTrue(tool.IsActive);
            Assert.AreSame(tool, BuildToolRegistry.Current.Active);
            return tool;
        }

        [UnityTest]
        public IEnumerator Move_StartsAPreview_TheBuildingStillStands()
        {
            yield return NewGame();
            var garage = BuildGarage();
            yield return null;
            var r = new StructureRef(StructureKind.ServiceBuilding, garage.Id);
            var tool = StartMove(r);
            yield return null;

            Assert.IsNotNull(tool.Ghost, "a ghost of the garage's own view");
            Assert.IsNotNull(StructureRemovalPresenter.ViewOf(r), "the garage still stands");
            Assert.IsNotNull(tool.StepBar);
            Assert.GreaterOrEqual(tool.RotateLeftButton.resolvedStyle.minWidth.value, 44f);
            StringAssert.Contains("move", tool.StepBar.PriceText);
            tool.End();
        }

        [UnityTest]
        public IEnumerator OverlappingItsOldSpot_IsValid()
        {
            yield return NewGame();
            var garage = BuildGarage();
            var tool = StartMove(new StructureRef(StructureKind.ServiceBuilding, garage.Id));

            tool.MoveTo(garage.Centre + new float2(5f, 0f));
            yield return null;

            Assert.IsTrue(tool.Quote.IsValid, tool.Quote.Issue);
            Assert.IsTrue(tool.StepBar.IsValid);
            tool.End();
        }

        [UnityTest]
        public IEnumerator Cancelled_LeavesTheBuildingAndTheBalance()
        {
            yield return NewGame();
            var garage = BuildGarage();
            var at = garage.Centre;
            var balance = Session.BalanceTaler;
            var tool = StartMove(new StructureRef(StructureKind.ServiceBuilding, garage.Id));
            tool.MoveTo(at + new float2(8f, 3f));
            tool.RotateRight();
            yield return null;

            Click(tool.StepBar.CancelButton);
            yield return null;

            Assert.IsFalse(tool.IsActive);
            Assert.AreEqual(at, Session.ServiceBuildings.Find(garage.Id).Centre);
            Assert.AreEqual(balance, Session.BalanceTaler);
            Assert.IsTrue(tool.Ghost == null, "the ghost is gone");
            Assert.IsNull(BuildToolRegistry.Current.Active);
        }

        [UnityTest]
        public IEnumerator NotEnoughMoney_DisablesConfirm_WithTheBuildText()
        {
            yield return NewGame();
            var garage = BuildGarage();
            Session.BuildValues.Record(new StructureRef(StructureKind.ServiceBuilding, garage.Id), 400_000); // the garage has no price line, so give it a value to move
            Session.BalanceTaler = 10;
            var tool = StartMove(new StructureRef(StructureKind.ServiceBuilding, garage.Id));
            tool.MoveTo(garage.Centre + new float2(5f, 0f));
            yield return null;

            Assert.IsFalse(tool.StepBar.IsValid);
            StringAssert.Contains("Not enough money: ", tool.StepBar.Reason);
            Assert.IsFalse(tool.StepBar.ConfirmButton.enabledSelf);
            tool.Confirm();
            Assert.AreEqual(10, Session.BalanceTaler, "nothing is charged");
            tool.End();
        }

        [UnityTest]
        public IEnumerator Confirm_MovesTheBuilding_AndChargesTheShownPrice()
        {
            yield return NewGame();
            var garage = BuildGarage();
            var r = new StructureRef(StructureKind.ServiceBuilding, garage.Id);
            var tool = StartMove(r);
            var to = garage.Centre + new float2(6f, 0f);
            tool.MoveTo(to);
            yield return null;
            Assert.IsTrue(tool.Quote.IsValid, tool.Quote.Issue);
            var price = tool.Quote.Price.TotalTaler;
            var balance = Session.BalanceTaler;

            Click(tool.StepBar.ConfirmButton);
            yield return null;

            Assert.IsFalse(tool.IsActive);
            Assert.AreEqual(to, Session.ServiceBuildings.Find(garage.Id).Centre);
            Assert.AreEqual(balance - price, Session.BalanceTaler);
            var view = StructureRemovalPresenter.ViewOf(r);
            Assert.IsNotNull(view, "the view stays, at the new spot");
        }
    }
}
