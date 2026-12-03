using System;

namespace Mogul.Simulation.Views
{
    /// <summary>One message to the player (game-player-hud design §5). Immutable.</summary>
    public sealed class Notification
    {
        public Notification(long id, NotificationSeverity severity, string title, string message, double raisedAtGameTime)
        {
            Id = id;
            Severity = severity;
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Message = message ?? string.Empty;
            RaisedAtGameTime = raisedAtGameTime;
        }

        /// <summary>Unique within a game session.</summary>
        public long Id { get; }

        public NotificationSeverity Severity { get; }

        /// <summary>One short line, e.g. "Queue at Dorfbahn: 16 min".</summary>
        public string Title { get; }

        /// <summary>The full text shown when the notification is opened.</summary>
        public string Message { get; }

        /// <summary>Game time it was raised, in game seconds since the start of the session (day 1, 00:00).</summary>
        public double RaisedAtGameTime { get; }
    }
}
