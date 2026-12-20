using System;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Views;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// Turns lift maintenance events into player notifications (game-play-lift-maintenance design §5): a breakdown, a
    /// safety closure, a lift running again and the "no mechanics" warning, with the texts of the lift-condition spec.
    /// The HUD listens to it next to its other feed.
    /// </summary>
    public sealed class MaintenanceNotificationFeed : INotificationFeed, IDisposable
    {
        public const string NeedMechanicsTitle = "Lifts need maintenance: build a maintenance garage and hire a mechanic";

        /// <summary>Ids start high so they never meet the other feed's.</summary>
        private long _nextId = 1_000_000;

        private readonly MaintenanceSystem _maintenance;
        private readonly Func<double> _gameTime;
        private readonly Mogul.Simulation.Session.GameSession _session;

        /// <param name="session">The game whose lift works raise "&lt;lift&gt; has reopened" (game-play-lift-upgrades); none when null.</param>
        public MaintenanceNotificationFeed(MaintenanceSystem maintenance, Func<double> gameTime = null, Mogul.Simulation.Session.GameSession session = null)
        {
            _maintenance = maintenance ?? throw new ArgumentNullException(nameof(maintenance));
            _gameTime = gameTime;
            _maintenance.LiftBrokeDown += OnBrokeDown;
            _maintenance.LiftClosedForSafety += OnClosed;
            _maintenance.LiftBackInService += OnBack;
            _maintenance.LiftsNeedMechanics += OnNeedMechanics;
            _session = session;
            if (_session != null)
            {
                _session.LiftReopened += OnReopened;
                _session.Inspections.InspectionPassed += OnInspectionPassed;
                _session.Inspections.InspectionFailed += OnInspectionFailed;
                _session.Inspections.CertificateExpired += OnCertificateExpired;
                _session.Inspections.MajorIncident += OnMajorIncident;
                _session.Inspections.ReminderDue += OnReminder;
                _session.Grooming.MogulWarningRaised += OnMoguls;
                _session.Grooming.FirstGroomingFailureRaised += OnFirstGroomingFailure;
            }
        }

        public event Action<Notification> Raised;

        public static string BrokeDownTitle(string lift) => lift + " has broken down";

        public static string ClosedTitle(string lift) => lift + " is closed for safety";

        public static string BackTitle(string lift) => lift + " is running again";

        public void Dispose()
        {
            _maintenance.LiftBrokeDown -= OnBrokeDown;
            _maintenance.LiftClosedForSafety -= OnClosed;
            _maintenance.LiftBackInService -= OnBack;
            _maintenance.LiftsNeedMechanics -= OnNeedMechanics;
            if (_session != null)
            {
                _session.LiftReopened -= OnReopened;
                _session.Inspections.InspectionPassed -= OnInspectionPassed;
                _session.Inspections.InspectionFailed -= OnInspectionFailed;
                _session.Inspections.CertificateExpired -= OnCertificateExpired;
                _session.Inspections.MajorIncident -= OnMajorIncident;
                _session.Inspections.ReminderDue -= OnReminder;
                _session.Grooming.MogulWarningRaised -= OnMoguls;
                _session.Grooming.FirstGroomingFailureRaised -= OnFirstGroomingFailure;
            }
        }

        private string Label(int liftId) => _maintenance.ConditionOf(liftId)?.Lift.Label ?? "Lift " + liftId;

        private void OnBrokeDown(int liftId) =>
            Raise(NotificationSeverity.Warning, BrokeDownTitle(Label(liftId)), "It stays stopped until a mechanic repairs it.");

        private void OnClosed(int liftId) =>
            Raise(NotificationSeverity.Warning, ClosedTitle(Label(liftId)), "Its condition fell below 25%. It stays stopped until a mechanic services it.");

        private void OnBack(int liftId) => Raise(NotificationSeverity.Info, BackTitle(Label(liftId)), "A mechanic finished the work.");

        public static string ReopenedTitle(string lift) => lift + " has reopened";

        private void OnReopened(int liftId) => Raise(NotificationSeverity.Info, ReopenedTitle(Label(liftId)), "The works are done.");

        private void OnNeedMechanics() =>
            Raise(NotificationSeverity.Warning, NeedMechanicsTitle, "Worn lifts break down more often. Mechanics service and repair them.");

        public const string ReminderTitle = "Yearly lift inspections start on 1 October: service worn lifts now";

        public static string PassedTitle(string lift) => lift + " passed its inspection";

        public static string FailedTitle(string lift, string work) => lift + " failed its inspection: " + work + " needed";

        public static string ExpiredTitle(string lift) => lift + "'s certificate has expired: it stays closed until it passes an inspection";

        public static string IncidentTitle(string lift) => "Major incident on " + lift + ": riders stranded for 4 hours";

        private void OnInspectionPassed(int liftId, InspectionKind kind) =>
            Raise(NotificationSeverity.Info, PassedTitle(Label(liftId)), "The certificate is valid again.", LocationOf(liftId));

        private void OnInspectionFailed(int liftId, RequiredWork work) =>
            Raise(NotificationSeverity.Warning, FailedTitle(Label(liftId), InspectionTable.NameOf(work)),
                "The lift stays closed until a mechanic has done the work and it passes a re-inspection.", LocationOf(liftId));

        private void OnCertificateExpired(int liftId) =>
            Raise(NotificationSeverity.Warning, ExpiredTitle(Label(liftId)), "Open the lift to see what it needs.", LocationOf(liftId));

        private void OnMajorIncident(int liftId) =>
            Raise(NotificationSeverity.Urgent, IncidentTitle(Label(liftId)), "The resort's reputation drops, and the lift needs an inspection before it runs again.", LocationOf(liftId));

        /// <summary>The morning mogul warning (slope-grooming "Mogul warning"); Show me goes to the first slope.</summary>
        private void OnMoguls(Mogul.Simulation.Grooming.MogulWarning w) =>
            Raised?.Invoke(new Notification(_nextId++, NotificationSeverity.Warning, w.Title, w.Message, _gameTime?.Invoke() ?? 0d, w.Location,
                w.OffersOpenStaff ? Mogul.Simulation.Grooming.MogulWarning.OpenStaffLabel : null, w.OffersOpenStaff ? NotificationActions.OpenStaff : null));

        /// <summary>
        /// The first-failure warning at 19:00 (grooming-run-report "First-failure notification"): Show me goes to the
        /// first slope; Open Research while the winch groomer is not invented, Open Staff when no mechanic could drive.
        /// </summary>
        private void OnFirstGroomingFailure(Mogul.Simulation.Grooming.FirstGroomingFailure f)
        {
            string label = null, action = null;
            if (f.OffersOpenResearch)
            {
                label = Mogul.Simulation.Research.ResearchSystem.OpenResearchLabel;
                action = NotificationActions.OpenResearch;
            }
            else if (f.OffersOpenStaff)
            {
                label = Mogul.Simulation.Grooming.MogulWarning.OpenStaffLabel;
                action = NotificationActions.OpenStaff;
            }

            Raised?.Invoke(new Notification(_nextId++, NotificationSeverity.Warning, f.Title, f.Message, _gameTime?.Invoke() ?? 0d, f.Location, label, action));
        }

        private void OnReminder() =>
            Raise(NotificationSeverity.Info, ReminderTitle, "A lift that fails its inspection is closed until it passes.");

        /// <summary>The middle of the lift on the map, for the notification's Show me.</summary>
        private Unity.Mathematics.float2? LocationOf(int liftId)
        {
            var lift = _maintenance.ConditionOf(liftId)?.Lift;
            return lift == null ? (Unity.Mathematics.float2?)null : (lift.Base + lift.Top) * 0.5f;
        }

        private void Raise(NotificationSeverity severity, string title, string message, Unity.Mathematics.float2? location = null) =>
            Raised?.Invoke(new Notification(_nextId++, severity, title, message, _gameTime?.Invoke() ?? 0d, location));
    }
}
