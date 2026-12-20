using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>object-details-panel spec: the panel, lift details, garage details, confirming dismissal, other buildings (tasks 4.2–4.4).</summary>
    public sealed class DetailsPanelTests : HudFixture
    {
        private static GameSession Session => SimulationRunner.Current.Session;

        private static DetailsPanel Details => GameUi.Details;

        private static BuiltServiceBuilding Build(string designId, float2? avoid = null)
        {
            var design = ServiceBuildingCatalogue.Get(designId);
            var spot = ServiceBuildingPresenterTests.FindSpot(Session, design, 0f, r => r.IsValid, avoid);
            var result = new BuildServiceBuildingCommand(designId, spot, 0f).Execute(Session);
            Assert.IsTrue(result.Built);
            return result.Building;
        }

        private static void Select(SelectionKind kind, int id)
        {
            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(kind, id)));
            Assert.IsTrue(Details.IsOpen, "the panel opens");
        }

        [UnityTest]
        public IEnumerator Panel_ClosesWithTheCloseButton_AndWithEscape()
        {
            yield return NewGame();
            var lift = WorldSelectionTests.ChairInView();
            Select(SelectionKind.Lift, lift);
            yield return null;
            Assert.IsTrue(IsShown(Details.Container));
            Assert.AreEqual(Session.Maintenance.ConditionOf(lift).Lift.Label, Details.Title.text, "the lift's label");
            StringAssert.EndsWith(" " + lift, Details.Title.text);
            Click(Details.CloseButton);
            yield return null;
            Assert.IsFalse(Details.IsOpen);
            Assert.IsNull(WorldSelectionHub.Current, "nothing is selected");

            Select(SelectionKind.Lift, lift);
            yield return null;
            using (var evt = NavigationCancelEvent.GetPooled())
            {
                Details.Panel.SendEvent(evt);
            }

            yield return null;
            Assert.IsFalse(Details.IsOpen, "Escape closes");
        }

        [UnityTest]
        public IEnumerator LiftPanel_ChangesFromMechanicOnTheWayToBeingServiced_WhileOpen()
        {
            yield return NewGame();
            var garage = Build(ServiceBuildingCatalogue.MaintenanceGarageId);
            var lift = WorldSelectionTests.ChairInView();
            var m = Session.Maintenance;
            m.BreakdownScale = 0;
            var mechanic = new HireMechanicCommand(garage.Id).Execute(Session);
            m.SetCondition(lift, 41.0);
            m.BreakDown(lift);
            Select(SelectionKind.Lift, lift);
            var content = (LiftDetailsContent)Details.Content;
            yield return null;
            Assert.AreEqual("41% · Poor", content.ConditionLabel.text);
            Assert.AreEqual("Mechanic on the way", content.StatusLabel.text);

            m.AdvanceMechanics(mechanic.RemainingSeconds + 10.0 + 1.0);
            Assert.AreEqual(MechanicActivity.Working, mechanic.Activity);
            yield return null;
            Assert.AreSame(content, Details.Content, "not reopened");
            Assert.AreEqual("Being serviced", content.StatusLabel.text);
        }

        [UnityTest]
        public IEnumerator GaragePanel_ListsTheMechanic_TheWage_AndManageMechanics_WithoutHireOrDismiss()
        {
            yield return NewGame();
            var garage = Build(ServiceBuildingCatalogue.MaintenanceGarageId);
            var lift = WorldSelectionTests.ChairInView();
            var m = Session.Maintenance;
            m.BreakdownScale = 0;
            Select(SelectionKind.ServiceBuilding, garage.Id);
            var content = (GarageDetailsContent)Details.Content;
            yield return null;
            Assert.AreEqual("Maintenance garage", Details.Title.text);
            Assert.AreEqual("Tl 230 per mechanic per day", content.WageLabel.text);

            Assert.IsNotNull(new HireMechanicCommand().Execute(Session));
            yield return null;
            var mechanic = m.State.Mechanics[0];
            m.SetCondition(lift, 70.0);
            m.FindWorkForIdleMechanics();
            m.AdvanceMechanics(mechanic.RemainingSeconds + 11.0);
            yield return null;
            var label = m.ConditionOf(lift).Lift.Label;
            Assert.AreEqual("Servicing " + label, content.ActivityOf(mechanic.Id).text);
            Assert.AreEqual("1", content.NeedingWorkLabel.text);
            Assert.IsTrue(IsShown(content.ManageButton));
            Assert.IsNull(Details.Container.Q<Button>("garage-hire"), "no Hire mechanic");
            Assert.IsNull(Details.Container.Q<Button>("mechanic-dismiss-" + mechanic.Id), "no Dismiss");

            var opened = 0;
            content.OpenStaff = () => opened++;
            Click(content.ManageButton);
            yield return null;
            Assert.AreEqual(1, opened, "Manage mechanics opens the Staff panel");
        }

        [UnityTest]
        public IEnumerator RescueStationPanel_ShowsItsVehicles_TheWage_AndHirePatroller_At1280x720WithTouch()
        {
            yield return NewGame(true);
            var texture = UseClearedScreenSize(1280, 720);
            var station = Build(ServiceBuildingCatalogue.RescueStationId);
            Select(SelectionKind.ServiceBuilding, station.Id);
            yield return null;
            Assert.AreEqual("Rescue station", Details.Title.text);
            var content = (RescueStationDetailsContent)Details.Content;
            CollectionAssert.AreEqual(new[] { "Snowmobile", "Snowmobile with rescue sled" }, content.Vehicles.Names.ToArray());
            Assert.IsNotNull(Details.Container.Q<Button>("rescue-hire"), "Hire patroller (game-play-ski-patrol-rescue)");
            content.Hire();
            content.Hire();
            yield return Frames(3);
            Capture(texture, "rescue-station-5.1-1280x720-touch");
            var screen = Details.Container.panel.visualTree.worldBound;
            Assert.IsTrue(screen.Contains(Details.Container.worldBound.min) && screen.Contains(Details.Container.worldBound.max - new UnityEngine.Vector2(0.5f, 0.5f)), $"the panel fits on screen: {Details.Container.worldBound} in {screen}");
            foreach (var button in Details.Container.Query<Button>().Where(IsShown).ToList())
            {
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} width {button.layout}");
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} height {button.layout}");
            }
        }

        [UnityTest]
        public IEnumerator MedicalCentrePanel_ShowsTreatmentFigures_AndNoHireControls()
        {
            yield return NewGame();
            var clinic = Build(ServiceBuildingCatalogue.MedicalCentreId);
            Select(SelectionKind.ServiceBuilding, clinic.Id);
            yield return null;
            Assert.AreEqual("Medical centre", Details.Title.text);
            Assert.IsInstanceOf<MedicalCentreDetailsContent>(Details.Content);
            Assert.IsNull(Details.Container.Q<Button>("rescue-hire"));
            Assert.IsNull(Details.Container.Q<Button>("garage-hire"));
        }

        [UnityTest]
        public IEnumerator PanelControls_AreHitTargets()
        {
            yield return NewGame();
            var garage = Build(ServiceBuildingCatalogue.MaintenanceGarageId);
            new HireMechanicCommand(garage.Id).Execute(Session);
            Select(SelectionKind.ServiceBuilding, garage.Id);
            yield return Frames(3);
            var buttons = Details.Container.Query<Button>().Where(IsShown).ToList();
            Assert.GreaterOrEqual(buttons.Count, 2, "close, manage mechanics");
            foreach (var button in buttons)
            {
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} width {button.layout}");
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} height {button.layout}");
            }
        }
    }
}
