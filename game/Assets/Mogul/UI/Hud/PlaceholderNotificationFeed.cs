using System;
using Mogul.Simulation.Views;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// Stands in for the simulation's notifications (game-player-hud design §7). Raises nothing by itself; the
    /// development Debug panel and tests raise samples through <see cref="Raise"/>.
    /// </summary>
    public sealed class PlaceholderNotificationFeed : INotificationFeed
    {
        private long _nextId = 1;

        public event Action<Notification> Raised;

        /// <summary>Raises a notification with the next id at <paramref name="gameTime"/> game seconds.</summary>
        public Notification Raise(NotificationSeverity severity, string title, string message, double gameTime = 0d)
        {
            var notification = new Notification(_nextId++, severity, title, message, gameTime);
            Raised?.Invoke(notification);
            return notification;
        }
    }
}
