using System.Linq;
using System.Reflection;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Tests.Grooming;
using Mogul.Tests.Maintenance;
using Mogul.UI.Hud;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.UIElements;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Hud
{
    /// <summary>staff-panel spec (game-play-mechanic-pool task 3.1), edit mode: the panel and the Resort menu built in code.</summary>
    public sealed class StaffPanelTests
    {
        /// <summary>A tap or click on <paramref name="button"/>: runs its click handlers as the pointer would, unless it is disabled.</summary>
        public static void Tap(Button button)
        {
            if (!button.enabledInHierarchy)
            {
                return;
            }

            var invoke = typeof(Clickable).GetMethod("Invoke", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(EventBase) }, null);
            Assert.IsNotNull(invoke, "Clickable.Invoke");
            using var e = ClickEvent.GetPooled();
            invoke.Invoke(button.clickable, new object[] { e });
        }

        private static StaffPanel Panel(GameSession session) => new StaffPanel(new VisualElement { name = StaffPanel.InstanceName }, () => session);

        [Test]
        public void ResortMenu_HasStaffDirectlyBelowLand_AndTappingItClosesTheMenuAndOpensThePanel()
        {
            var session = MaintenanceTestWorld.Session();
            var root = new VisualElement();
            var pill = new Button { name = "resort-pill" };
            pill.Add(new VisualElement { name = "resort-pill-chevron" });
            pill.Add(new VisualElement { name = "resort-pill-icon" });
            root.Add(pill);
            root.Add(new VisualElement { name = "resort-menu" });
            root.Add(new VisualElement { name = "resort-menu-dismiss" });
            var menu = new ResortMenuController(root, null);
            var staff = Panel(session);
            menu.AddEntry(new ResortMenuEntry(ResortMenuController.SettingsId, "Settings", "hud-icon--settings", () => { }));
            menu.AddEntry(new ResortMenuEntry("lift-passes", "Lift passes", null, () => { }));
            menu.AddEntry(new ResortMenuEntry(ExpansionPanel.EntryId, ExpansionPanel.EntryLabel, ExpansionPanel.IconClass, () => { }), 1);
            menu.AddEntry(new ResortMenuEntry(StaffPanel.EntryId, StaffPanel.EntryLabel, StaffPanel.IconClass, staff.Open), 2);

            Assert.AreEqual(ExpansionPanel.EntryId, menu.Entries[1].Id);
            Assert.AreEqual(StaffPanel.EntryId, menu.Entries[2].Id, "directly below Land");
            var button = menu.EntryButton(StaffPanel.EntryId);
            Assert.IsNotNull(button.Q<Label>(), "a label");
            Assert.IsNotNull(button.Q(className: StaffPanel.IconClass), "an icon");

            menu.Open();
            Tap(button);

            Assert.IsFalse(menu.IsOpen, "the Resort menu closes");
            Assert.IsTrue(staff.IsOpen, "the Staff panel opens");
        }

        [Test]
        public void PanelValues()
        {
            var session = GroomerDriverTests.TwoGarages(0, out var a, out var b);
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(600f, 300f), 400f);
            session.Maintenance.BreakdownScale = 0;
            new HireMechanicCommand(a.Id).Execute(session);
            new HireMechanicCommand(a.Id).Execute(session);
            new HireMechanicCommand(b.Id).Execute(session);
            GroomerDriverTests.Step(session, At(12, 4, 9), 600); // one night: 3 of 4 groomers driven
            var mechanic = session.Mechanics.All[0];
            session.Maintenance.SetCondition(lift.Id, 70.0);
            session.Maintenance.FindWorkForIdleMechanics();
            session.Maintenance.AdvanceMechanics(mechanic.RemainingSeconds + 11.0);
            var servicer = session.Mechanics.All.Single(m => m.ClaimedLiftId == lift.Id);

            var panel = Panel(session);
            panel.Open();

            Assert.AreEqual("3 / 8 mechanics", panel.CountLabel.text);
            StringAssert.Contains("Tl 230 per mechanic", panel.WageLabel.text);
            StringAssert.Contains("Tl 690 per day", panel.WageLabel.text);
            Assert.AreEqual("Groomers: 4 · drivers last night: 3", panel.GroomersLabel.text);
            Assert.AreEqual(3, panel.RowCount);
            Assert.AreEqual("Servicing " + session.Maintenance.ConditionOf(lift.Id).Lift.Label, panel.ActivityOf(servicer.Id).text);
            StringAssert.Contains(a.Id.ToString(), panel.HomeOf(session.Mechanics.All[0].Id).text, "home garage");
        }

        [Test]
        public void BeforeTheFirstGarage_HireIsDisabledWithItsReason()
        {
            var session = MaintenanceTestWorld.Session();
            var panel = Panel(session);
            panel.Open();

            Assert.IsFalse(panel.HireButton.enabledSelf);
            Assert.AreEqual("Build a maintenance garage first to hire mechanics", panel.HireNote.text);
            Tap(panel.HireButton);
            Assert.AreEqual(0, session.Mechanics.Count);
        }

        [Test]
        public void HireFromThePanel_ListsTheMechanicAtTheGarage()
        {
            var session = MaintenanceTestWorld.Session();
            MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            var panel = Panel(session);
            panel.Open();

            Tap(panel.HireButton);

            Assert.AreEqual(1, panel.RowCount);
            Assert.AreEqual("At the garage", panel.ActivityOf(session.Mechanics.All[0].Id).text);
            Assert.AreEqual("1 / 4 mechanics", panel.CountLabel.text);
        }

        [Test]
        public void AtTheCap_HireIsDisabledWithItsReason()
        {
            var session = MaintenanceTestWorld.Session();
            MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            var panel = Panel(session);
            panel.Open();
            for (var i = 0; i < 5; i++)
            {
                Tap(panel.HireButton);
            }

            Assert.AreEqual(4, session.Mechanics.Count);
            Assert.IsFalse(panel.HireButton.enabledSelf);
            Assert.AreEqual("Build another maintenance garage to hire more", panel.HireNote.text);
        }

        [Test]
        public void TouchOnly_OpenHireAndDismissWithConfirm()
        {
            var session = MaintenanceTestWorld.Session();
            MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            var panel = Panel(session);
            panel.Open();
            Tap(panel.HireButton);
            Tap(panel.HireButton);
            var id = session.Mechanics.All[0].Id;

            Tap(panel.DismissOf(id));
            Assert.IsTrue(panel.Confirm.IsOpen, "Dismiss asks first");
            Tap(panel.Confirm.CancelButton);
            Assert.AreEqual(2, session.Mechanics.Count, "Cancel keeps the mechanic");

            Tap(panel.DismissOf(id));
            Tap(panel.Confirm.ConfirmButton);
            Assert.AreEqual(1, session.Mechanics.Count);
            Assert.AreEqual(1, panel.RowCount);
            Assert.IsTrue(panel.HireButton.ClassListContains("details-panel__wide-button"));
            Assert.IsTrue(panel.DismissOf(session.Mechanics.All[0].Id).ClassListContains("details-panel__control"), "a 48 px hit target");

            Tap(panel.CloseButton);
            Assert.IsFalse(panel.IsOpen);
        }

        [Test]
        public void DriverAtNight_DismissIsDisabled_WithDrivingTonight()
        {
            var session = NightRunStepTests.Resort(1, out _);
            GroomerDriverTests.Step(session, At(12, 3, 19, 5));
            var panel = Panel(session);
            panel.Open();
            var id = session.Mechanics.All[0].Id;

            Assert.IsFalse(panel.DismissOf(id).enabledSelf);
            Assert.AreEqual("Driving tonight", panel.DismissNoteOf(id).text);
            StringAssert.StartsWith("Driving groomer", panel.ActivityOf(id).text);
        }
    }
}
