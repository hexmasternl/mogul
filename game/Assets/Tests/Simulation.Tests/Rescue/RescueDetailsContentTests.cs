using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.UIElements;
using static Mogul.Tests.Rescue.RescueTestWorld;

namespace Mogul.Tests.Rescue
{
    /// <summary>object-details-panel "Rescue station details", "Rescue statistics …", "Confirming patroller dismissal", "Medical centre details" (task 5.1).</summary>
    public sealed class RescueDetailsContentTests
    {
        private static readonly float2 StationAt = new float2(1200f, 150f);
        private static readonly float2 ClinicAt = new float2(1000f, 120f);

        internal static ConfirmDialog Dialog()
        {
            var root = new VisualElement();
            root.Add(new Label { name = "details-confirm-message" });
            root.Add(new Button { name = "details-confirm-ok" });
            root.Add(new Button { name = "details-confirm-cancel" });
            return new ConfirmDialog(root);
        }

        private static (GameSession, RescueStationDetailsContent, ConfirmDialog, int) Open()
        {
            var s = Session();
            var station = Station(s, StationAt);
            var dialog = Dialog();
            var content = new RescueStationDetailsContent(() => s, station.Id, dialog);
            content.Refresh();
            return (s, content, dialog, station.Id);
        }

        [Test]
        public void RescueStation_ShowsTheWage_TheVehicles_AndHirePatroller()
        {
            var (_, content, _, _) = Open();
            Assert.IsTrue(content.IsValid);
            Assert.AreEqual("Rescue station", content.Title);
            StringAssert.Contains("200 per patroller per day", content.WageLabel.text);
            Assert.AreEqual(RescueStationDetailsContent.HireText, content.HireButton.text);
            Assert.IsTrue(content.HireButton.enabledSelf);
            Assert.AreEqual(DisplayStyle.None, content.FullLabel.style.display.value, "no reason line while a patroller can be hired");
            CollectionAssert.AreEqual(new[] { "Snowmobile", "Snowmobile with rescue sled" }, content.Vehicles.Names);
        }

        [Test]
        public void HirePatroller_IsDisabledAtTwo()
        {
            var (s, content, _, id) = Open();
            content.Hire();
            content.Hire();
            Assert.AreEqual(2, s.Rescue.PatrollersAt(id));
            Assert.IsFalse(content.HireButton.enabledSelf, "a full station");
            Assert.AreEqual(DisplayStyle.Flex, content.FullLabel.style.display.value, "the reason is shown");
            Assert.AreEqual("Full: 2 patrollers per station", content.FullLabel.text);
        }

        [Test]
        public void APatrollerOnARescue_ShowsRidingThenTreating_WithoutReopening()
        {
            var (s, content, _, id) = Open();
            content.Hire();
            var p = s.Rescue.Patrollers[0];
            Injured(s, StationAt + new float2(0f, 200f), At(11.0));
            content.Refresh();
            var slope = s.Visitors.SlopeName(1);
            Assert.AreEqual("Riding to " + slope, content.ActivityOf(p.Id).text);
            Assert.IsNotNull(content.DismissOf(p.Id), "a Dismiss button");
            RunUntil(s, At(11.0), () => p.Activity == Mogul.Simulation.Rescue.PatrollerActivity.Treating, At(12.0));
            content.Refresh();
            Assert.AreEqual("Treating a skier on " + slope, content.ActivityOf(p.Id).text);
        }

        [Test]
        public void Dismiss_AsksFirst_AndCancelChangesNothing()
        {
            var (s, content, dialog, id) = Open();
            content.Hire();
            var p = s.Rescue.Patrollers[0];
            content.AskDismiss(p.Id);
            Assert.IsTrue(dialog.IsOpen, "Confirm / Cancel");
            dialog.Cancel();
            Assert.AreEqual(1, s.Rescue.PatrollersAt(id), "still employed");
            content.AskDismiss(p.Id);
            dialog.Confirm();
            Assert.AreEqual(0, s.Rescue.PatrollersAt(id), "dismissed");
            Assert.AreEqual("No patrollers yet", content.EmptyLabel.text);
        }

        [Test]
        public void TodaysFigures_ShowWaitingInjuriesRescuesAndTheAverage_OrADash()
        {
            var (s, content, _, _) = Open();
            s.Rescue.Step(At(10.0), At(10.0) + 6);
            content.Refresh();
            Assert.AreEqual(RescueStationDetailsContent.NoResponseText, content.ResponseLabel.text, "a dash without rescues");
            s.Visitors.MinorInjuriesToday = 1;
            s.Visitors.ModerateInjuriesToday = 2;
            s.Rescue.State.RescuesToday = 2;
            s.Rescue.State.ResponseSecondsToday = 20 * 60;
            content.Refresh();
            Assert.AreEqual("0", content.WaitingLabel.text);
            Assert.AreEqual("3", content.InjuriesLabel.text);
            Assert.AreEqual("2", content.RescuesLabel.text);
            Assert.AreEqual("10 min", content.ResponseLabel.text);
        }

        [Test]
        public void MedicalCentre_ShowsPatientsInTreatment_PatientsToday_AndFees_WithoutHireControls()
        {
            var s = Session();
            var clinic = Clinic(s, ClinicAt);
            var content = new MedicalCentreDetailsContent(() => s, clinic.Id);
            var v = Injured(s, ClinicAt, At(11.0));
            s.Visitors.Admit(v, clinic.Id, ClinicAt, At(11.0));
            var day = s.Rescue.State.ClinicDayOf(clinic.Id);
            s.Rescue.Step(At(11.0), At(11.0) + 6);
            day = s.Rescue.State.ClinicDayOf(clinic.Id);
            day.Patients = 2;
            day.FeesTaler = 480;
            content.Refresh();
            Assert.AreEqual("Medical centre", content.Title);
            Assert.AreEqual("1", content.InTreatmentLabel.text);
            Assert.AreEqual("2", content.PatientsTodayLabel.text);
            StringAssert.Contains("480", content.FeesTodayLabel.text);
            Assert.IsNull(content.Root.Q<Button>(RescueStationDetailsContent.HireText), "no hire controls");
            Assert.IsNull(content.Root.Q<Button>("rescue-hire"));
        }
    }
}
