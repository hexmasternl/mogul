using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;
using Mogul.Tests.Maintenance;
using Mogul.UI.Details;
using Mogul.UI.Hud;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// The lift panel's status texts and Certificate section, and the inspection notifications
    /// (game-play-lift-inspections tasks 5.1-5.3; object-details-panel and lift-inspections specs).
    /// </summary>
    public sealed class LiftInspectionPanelTests
    {
        private static long At(int year, int month, int day, int hour = 0, int minute = 0) => InspectionTests.At(year, month, day, hour, minute);

        private static LiftDetailsContent Panel(GameSession session, int liftId)
        {
            var panel = new LiftDetailsContent(() => session, liftId);
            panel.Refresh();
            return panel;
        }

        private static string Status(GameSession session, int liftId) =>
            LiftDetailsContent.StatusText(session.Maintenance, session.Maintenance.ConditionOf(liftId), session.Inspections);

        // ---- 5.1 status texts ---------------------------------------------------------------------------------

        [Test]
        public void FailedLiftWithoutDoneWork_ReadsNoCertificate_AndMechanicWorkComesFirst()
        {
            var session = InspectionTests.FailedWorld(out var liftId, out var mechanic);
            Assert.AreEqual("No certificate", Status(session, liftId));

            session.Maintenance.FindWorkForIdleMechanics();
            Assert.AreEqual(liftId, mechanic.ClaimedLiftId);
            Assert.AreEqual("Mechanic on the way", Status(session, liftId), "mechanic work is the more useful information");
        }

        [Test]
        public void ServicedLiftWithABookedReinspection_ReadsAwaitingInspection_AndWaitNowReadsStopped()
        {
            var session = InspectionTests.FailedWorld(out var liftId, out _);
            session.Maintenance.FindWorkForIdleMechanics();
            session.Calendar.Set(At(2027, 10, 2, 14, 30));
            session.Maintenance.AdvanceMechanics(1_000_000);

            Assert.AreEqual("Awaiting inspection", Status(session, liftId));
            var panel = Panel(session, liftId);
            Assert.AreEqual("Awaiting inspection", panel.StatusLabel.text);
            Assert.AreEqual("Stopped", panel.WaitLabel.text);
        }

        [Test]
        public void ExpiredCertificateWithOpenWork_ReadsNoCertificate()
        {
            var session = InspectionTests.FailedWorld(out var liftId, out _, out _, false);
            session.Calendar.Set(At(2027, 10, 31, 23, 59));
            InspectionTests.RunTo(session, At(2027, 11, 2, 9));

            Assert.AreEqual(CertificateState.Expired, session.Inspections.CertificateOf(liftId).State);
            Assert.AreEqual("No certificate", Status(session, liftId));
        }

        [Test]
        public void ARunningLiftWithAValidCertificate_ReadsRunning()
        {
            var session = InspectionTests.World(At(2027, 3, 1, 10));
            var lift = InspectionTests.TBar(session);

            Assert.AreEqual("Running", Status(session, lift.Id));
            Assert.AreEqual("Running", LiftDetailsContent.StatusText(session.Maintenance, session.Maintenance.ConditionOf(lift.Id)));
        }

        // ---- 5.2 Certificate section --------------------------------------------------------------------------

        [Test]
        public void ValidCertificate_ShowsTheLastDay_TheYearlyInspection_AndNoFindings()
        {
            var session = InspectionTests.World(At(2027, 3, 1, 10));
            var lift = InspectionTests.TBar(session);

            var panel = Panel(session, lift.Id);

            Assert.AreEqual("Valid until 31 Oct 2027", panel.Certificate.StateLabel.text);
            Assert.AreEqual("Yearly · " + (1 + lift.Id % 20) + " Oct 2027 07:00", panel.Certificate.NextLabel.text);
            Assert.AreEqual(UnityEngine.UIElements.DisplayStyle.None, panel.Certificate.FindingsLabel.style.display.value);
            Assert.AreEqual(UnityEngine.UIElements.DisplayStyle.None, panel.Certificate.WorkLabel.style.display.value);
        }

        [Test]
        public void FailedLiftBeingServiced_ShowsWithdrawn_TheFindings_AndTheWorkInProgress()
        {
            var session = InspectionTests.FailedWorld(out var liftId, out _);
            session.Maintenance.FindWorkForIdleMechanics();

            var panel = Panel(session, liftId);

            Assert.AreEqual("Withdrawn", panel.Certificate.StateLabel.text);
            StringAssert.Contains("Not serviced in 60 days", panel.Certificate.FindingsLabel.text);
            Assert.AreEqual("Full service: in progress", panel.Certificate.WorkLabel.text);
            Assert.AreEqual("None booked", panel.Certificate.NextLabel.text);
        }

        [Test]
        public void Section_UpdatesLive_WhenTheReinspectionPasses()
        {
            var session = InspectionTests.FailedWorld(out var liftId, out _);
            session.Maintenance.FindWorkForIdleMechanics();
            var panel = Panel(session, liftId);
            session.Calendar.Set(At(2027, 10, 2, 14, 30));
            session.Maintenance.AdvanceMechanics(1_000_000);
            panel.Refresh();
            Assert.AreEqual("Withdrawn", panel.Certificate.StateLabel.text);
            Assert.AreEqual("Full service: done", panel.Certificate.WorkLabel.text);
            Assert.AreEqual("Re-inspection · 3 Oct 2027 07:00", panel.Certificate.NextLabel.text);

            session.Inspections.StreamState = InspectionTests.PassSeed;
            InspectionTests.RunTo(session, At(2027, 10, 3, 9));
            panel.Refresh();

            Assert.AreEqual("Valid until 31 Oct 2028", panel.Certificate.StateLabel.text);
            Assert.AreEqual(UnityEngine.UIElements.DisplayStyle.None, panel.Certificate.FindingsLabel.style.display.value);
        }

        [Test]
        public void History_OpensByClickOrTap_AndShowsTheFiveNewestWithDateKindResultAndFee()
        {
            var session = InspectionTests.World(At(2027, 3, 1, 10));
            var lift = InspectionTests.TBar(session);
            var cert = session.Inspections.CertificateOf(lift.Id);
            session.Inspections.StreamState = InspectionTests.PassSeed;
            for (var i = 0; i < 6; i++)
            {
                session.Inspections.RunInspection(cert, InspectionKind.Yearly, At(2027, 4, 1 + i, 7)); // 7 in all with the acceptance
                session.Inspections.StreamState = InspectionTests.PassSeed;
            }

            var panel = Panel(session, lift.Id);
            var button = panel.Certificate.HistoryButton;
            Assert.GreaterOrEqual(button.style.minWidth.value.value, 44f);
            Assert.GreaterOrEqual(button.style.minHeight.value.value, 44f);
            Assert.IsFalse(panel.Certificate.IsHistoryOpen);

            panel.Certificate.ToggleHistory(); // what a click or a tap on the button does

            Assert.IsTrue(panel.Certificate.IsHistoryOpen);
            var rows = panel.Certificate.HistoryRows;
            Assert.AreEqual(LiftCertificate.HistorySize, rows.Count);
            Assert.AreEqual("6 Apr 2027 07:00 · Yearly · Passed · Tl 2,500", rows[0], "newest first");
            Assert.AreEqual("2 Apr 2027 07:00 · Yearly · Passed · Tl 2,500", rows[4]);

            panel.Certificate.ToggleHistory();
            Assert.IsFalse(panel.Certificate.IsHistoryOpen);
        }

        // ---- 5.3 notifications --------------------------------------------------------------------------------

        private static List<Notification> Feed(GameSession session, out MaintenanceNotificationFeed feed)
        {
            var raised = new List<Notification>();
            feed = new MaintenanceNotificationFeed(session.Maintenance, () => 7.0, session);
            feed.Raised += raised.Add;
            return raised;
        }

        private static float2 MiddleOf(GameSession session, int liftId)
        {
            var lift = session.Maintenance.ConditionOf(liftId).Lift;
            return (lift.Base + lift.Top) * 0.5f;
        }

        [Test]
        public void PassedYearlyInspection_RaisesOneInfoWithTheLiftAsLocation()
        {
            var session = InspectionTests.World(At(2027, 3, 1, 10));
            var lift = InspectionTests.TBar(session);
            var raised = Feed(session, out var feed);
            using (feed)
            {
                session.Calendar.Set(At(2027, 10, 2, 6, 59));
                session.Inspections.StreamState = InspectionTests.PassSeed;
                InspectionTests.RunTo(session, At(2027, 10, 2, 9));
            }

            var n = raised.Single(x => x.Title.Contains("passed"));
            Assert.AreEqual("T-bar " + lift.Id + " passed its inspection", n.Title);
            Assert.AreEqual(NotificationSeverity.Info, n.Severity);
            Assert.AreEqual(MiddleOf(session, lift.Id), n.WorldFocus.Value, "Show me moves the camera to the lift");
        }

        [Test]
        public void FailedInspection_RaisesOneWarningNamingTheWork()
        {
            var session = InspectionTests.World(At(2027, 3, 1, 10));
            var lift = InspectionTests.TBar(session);
            var raised = Feed(session, out var feed);
            using (feed)
            {
                session.Calendar.Set(At(2027, 10, 2, 6, 59));
                session.Inspections.StreamState = InspectionTests.FailSeed;
                InspectionTests.RunTo(session, At(2027, 10, 2, 9));
            }

            var n = raised.Single(x => x.Title.Contains("failed"));
            Assert.AreEqual("T-bar " + lift.Id + " failed its inspection: Full service needed", n.Title);
            Assert.AreEqual(NotificationSeverity.Warning, n.Severity);
            Assert.AreEqual(MiddleOf(session, lift.Id), n.WorldFocus.Value);
        }

        [Test]
        public void ExpiredCertificate_RaisesOneWarning()
        {
            var session = InspectionTests.World(At(2027, 3, 1, 10));
            var lift = InspectionTests.TBar(session);
            session.Inspections.WithdrawAndBook(lift.Id); // never re-inspected: no mechanic
            var raised = Feed(session, out var feed);
            using (feed)
            {
                session.Calendar.Set(At(2027, 10, 31, 23, 59));
                InspectionTests.RunTo(session, At(2027, 11, 1, 9));
            }

            var n = raised.Where(x => x.Title.Contains("expired")).ToList();
            Assert.AreEqual(1, n.Count);
            Assert.AreEqual("T-bar " + lift.Id + "'s certificate has expired: it stays closed until it passes an inspection", n[0].Title);
            Assert.AreEqual(NotificationSeverity.Warning, n[0].Severity);
            Assert.AreEqual(MiddleOf(session, lift.Id), n[0].WorldFocus.Value);
        }

        [Test]
        public void MajorIncident_RaisesOneUrgent()
        {
            var session = InspectionTests.World(At(2027, 1, 12, 10));
            var lift = InspectionTests.TBar(session);
            session.Inspections.RidersOnLine = _ => 12;
            var raised = Feed(session, out var feed);
            using (feed)
            {
                session.Maintenance.BreakDown(lift.Id);
                InspectionTests.RunTo(session, At(2027, 1, 12, 15));
            }

            var n = raised.Where(x => x.Title.StartsWith("Major incident")).ToList();
            Assert.AreEqual(1, n.Count);
            Assert.AreEqual("Major incident on T-bar " + lift.Id + ": riders stranded for 4 hours", n[0].Title);
            Assert.AreEqual(NotificationSeverity.Urgent, n[0].Severity);
            Assert.AreEqual(MiddleOf(session, lift.Id), n[0].WorldFocus.Value);
        }

        [Test]
        public void Reminder_IsRaisedOnceOn24September_AsInfo()
        {
            var session = InspectionTests.World(At(2027, 9, 20, 10));
            InspectionTests.TBar(session);
            var raised = Feed(session, out var feed);
            using (feed)
            {
                session.Calendar.Set(At(2027, 9, 24, 7, 59));
                InspectionTests.RunTo(session, At(2027, 9, 26, 10));
            }

            var n = raised.Where(x => x.Title == MaintenanceNotificationFeed.ReminderTitle).ToList();
            Assert.AreEqual(1, n.Count);
            Assert.AreEqual(NotificationSeverity.Info, n[0].Severity);
            Assert.AreEqual("Yearly lift inspections start on 1 October: service worn lifts now", n[0].Title);
        }
    }
}
