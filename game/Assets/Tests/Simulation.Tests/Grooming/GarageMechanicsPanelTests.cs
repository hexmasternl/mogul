using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Services;
using Mogul.Tests.Hud;
using Mogul.Tests.Maintenance;
using Mogul.UI.Details;
using Mogul.UI.Hud;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.UIElements;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>object-details-panel "Maintenance garage details" with the mechanic pool (game-play-mechanic-pool task 3.2).</summary>
    public sealed class GarageMechanicsPanelTests
    {
        private static ConfirmDialog Dialog()
        {
            var root = new VisualElement();
            root.Add(new Label { name = "details-confirm-message" });
            root.Add(new Button { name = "details-confirm-ok" });
            root.Add(new Button { name = "details-confirm-cancel" });
            return new ConfirmDialog(root);
        }

        [Test]
        public void GaragePanel_ListsServicing_OffersManageMechanics_AndNoHireOrDismiss()
        {
            var session = NightRunStepTests.Resort(0, out _, mechanics: 1);
            session.Calendar.Set(At(12, 3, 10));
            var garage = session.ServiceBuildings.All.Single(g => g.Design.Kind == ServiceBuildingKind.MaintenanceGarage);
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(600f, 300f), 400f);
            var mechanic = session.Mechanics.All[0];
            session.Maintenance.SetCondition(lift.Id, 70.0);
            session.Maintenance.FindWorkForIdleMechanics();
            session.Maintenance.AdvanceMechanics(mechanic.RemainingSeconds + 11.0);

            var panel = new GarageDetailsContent(() => session, garage.Id, Dialog());
            panel.Refresh();

            Assert.AreEqual("Servicing " + session.Maintenance.ConditionOf(lift.Id).Lift.Label, panel.ActivityOf(mechanic.Id).text);
            Assert.AreEqual(GarageDetailsContent.ManageText, panel.ManageButton.text);
            Assert.IsTrue(panel.ManageButton.ClassListContains("details-panel__control"), "details-panel__control: 48 px");
            var buttons = panel.Root.Query<Button>().ToList();
            Assert.IsFalse(buttons.Any(b => b.text.StartsWith("Hire")), "no Hire mechanic");
            Assert.IsFalse(buttons.Any(b => b.text == "Dismiss"), "no Dismiss");
        }

        [Test]
        public void ManageMechanics_OpensTheStaffPanel()
        {
            var session = NightRunStepTests.Resort(0, out _, mechanics: 1);
            var garage = session.ServiceBuildings.All.Single(g => g.Design.Kind == ServiceBuildingKind.MaintenanceGarage);
            var staff = new StaffPanel(new VisualElement(), () => session);
            var before = ResearchLinks.OpenStaff;
            ResearchLinks.OpenStaff = staff.Open;
            try
            {
                var panel = new GarageDetailsContent(() => session, garage.Id, Dialog());
                panel.Refresh();
                StaffPanelTests.Tap(panel.ManageButton);
            }
            finally
            {
                ResearchLinks.OpenStaff = before;
            }

            Assert.IsTrue(staff.IsOpen);
        }

        [Test]
        public void AtNight_AGroomerWithoutADriver_ShowsNoDriver()
        {
            var session = NightRunStepTests.Resort(1, out var slopes, mechanics: 1);
            var garage = session.ServiceBuildings.All.Single(g => g.Design.Kind == ServiceBuildingKind.MaintenanceGarage);
            GroomerDriverTests.Step(session, At(12, 3, 19));
            var driver = session.Grooming.Drivers.Single();
            var leg = session.Grooming.CurrentRun.RouteOf(garage.Id, driver.Index).Legs[0];
            session.Calendar.Set((long)((leg.ArriveSeconds + leg.GroomEndSeconds) * 0.5));

            var panel = new GarageDetailsContent(() => session, garage.Id, Dialog());
            panel.Refresh();

            Assert.AreEqual("Standard groomer: Grooming Slope " + slopes[0].Id, panel.GroomerText(driver.Index));
            Assert.AreEqual("Standard groomer: No driver", panel.GroomerText(1 - driver.Index));
            Assert.AreEqual("Driving groomer on Slope " + slopes[0].Id, panel.ActivityOf(driver.MechanicId).text);
        }
    }
}
