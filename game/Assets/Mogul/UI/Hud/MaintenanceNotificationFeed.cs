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

        private void Raise(NotificationSeverity severity, string title, string message) =>
            Raised?.Invoke(new Notification(_nextId++, severity, title, message, _gameTime?.Invoke() ?? 0d));
    }
}
