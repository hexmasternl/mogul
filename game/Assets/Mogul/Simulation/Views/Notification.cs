using System;

namespace Mogul.Simulation.Views
{
    /// <summary>One message to the player (game-player-hud design §5). Immutable.</summary>
    public sealed class Notification
    {
        public Notification(long id, NotificationSeverity severity, string title, string message, double raisedAtGameTime,
            Unity.Mathematics.float2? worldFocus = null)
        {
            Id = id;
            Severity = severity;
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Message = message ?? string.Empty;
            RaisedAtGameTime = raisedAtGameTime;
            WorldFocus = worldFocus;
        }

        /// <summary>Unique within a game session.</summary>
        public long Id { get; }

        public NotificationSeverity Severity { get; }

        /// <summary>One short line, e.g. "Queue at Dorfbahn: 16 min".</summary>
        public string Title { get; }

        /// <summary>The full text shown when the notification is opened.</summary>
        public string Message { get; private set; }

        /// <summary>Game time it was raised, in game seconds since the start of the session (day 1, 00:00).</summary>
        public double RaisedAtGameTime { get; }

        /// <summary>
        /// The map point (x, z) the notification is about, when it has one: the drawer then offers Show me
        /// (player-notifications "Show me moves the camera to the problem"). A plain value so it survives saving.
        /// </summary>
        public Unity.Mathematics.float2? WorldFocus { get; }

        /// <summary>Raised when <see cref="Message"/> is updated (a count in it changed).</summary>
        public event Action<Notification> Changed;

        /// <summary>Updates the message text (the stuck count of a place, design §4) and tells listeners.</summary>
        public void Retext(string message)
        {
            Message = message ?? string.Empty;
            Changed?.Invoke(this);
        }
    }
}
