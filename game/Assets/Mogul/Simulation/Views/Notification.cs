using System;

namespace Mogul.Simulation.Views
{
    /// <summary>One message to the player (game-player-hud design §5). Immutable.</summary>
    public sealed class Notification
    {
        public Notification(long id, NotificationSeverity severity, string title, string message, double raisedAtGameTime,
            Unity.Mathematics.float2? worldFocus = null, string actionLabel = null, string actionId = null)
        {
            Id = id;
            Severity = severity;
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Message = message ?? string.Empty;
            RaisedAtGameTime = raisedAtGameTime;
            WorldFocus = worldFocus;
            ActionLabel = string.IsNullOrEmpty(actionLabel) || string.IsNullOrEmpty(actionId) ? null : actionLabel;
            ActionId = ActionLabel == null ? null : actionId;
        }

        /// <summary>
        /// The label of the notification's one action button (player-notifications "Notification action button"), such as
        /// "Show in build menu"; null when it has none. The UI runs the action named by <see cref="ActionId"/>.
        /// </summary>
        public string ActionLabel { get; }

        /// <summary>What the action does, one of <see cref="NotificationActions"/>; a plain value so it survives saving.</summary>
        public string ActionId { get; }

        public bool HasAction => ActionLabel != null;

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

    /// <summary>The actions a notification can carry (game-play-research-panel design §7).</summary>
    public static class NotificationActions
    {
        /// <summary>Opens the build row.</summary>
        public const string ShowInBuildMenu = "build-menu";

        /// <summary>Opens the Research panel.</summary>
        public const string OpenResearch = "research";

        /// <summary>Opens the Staff panel (game-play-mechanic-pool design §3).</summary>
        public const string OpenStaff = "staff";

        /// <summary>Opens the Bank panel (game-play-bank-loans design §9).</summary>
        public const string OpenBank = "bank";

        /// <summary>Opens the Lift passes panel at its Parking section (game-play-parking-lot-upgrade D8).</summary>
        public const string OpenParkingFee = "parking-fee";

        /// <summary>
        /// Claims a milestone's reward (game-play-milestones design §5): the action id is this prefix plus the milestone
        /// id, a plain value so it survives saving; the action is available only while the reward waits to be claimed.
        /// </summary>
        public const string ClaimMilestonePrefix = "claim-milestone:";

        /// <summary>The action id that claims milestone <paramref name="milestoneId"/>.</summary>
        public static string ClaimMilestone(string milestoneId) => ClaimMilestonePrefix + milestoneId;

        /// <summary>The milestone id of a claim action id, or null when <paramref name="actionId"/> is another action.</summary>
        public static string ClaimedMilestoneOf(string actionId) =>
            actionId != null && actionId.StartsWith(ClaimMilestonePrefix, StringComparison.Ordinal) ? actionId.Substring(ClaimMilestonePrefix.Length) : null;
    }
}
