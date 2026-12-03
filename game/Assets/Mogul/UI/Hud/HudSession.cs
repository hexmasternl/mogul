using Mogul.Simulation.Views;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Game scene's per-game HUD data (game-player-hud design §7): where the HUD reads the resort's figures and
    /// notifications from. Until the simulation exists it holds the placeholder sources; the simulation change
    /// replaces only this wiring. Created per game by <c>GameSceneController</c>, never a static.
    /// </summary>
    public sealed class HudSession
    {
        public HudSession()
        {
            PlaceholderStatus = new PlaceholderResortStatusSource();
            PlaceholderNotifications = new PlaceholderNotificationFeed();
            Status = PlaceholderStatus;
            Notifications = PlaceholderNotifications;
        }

        public IResortStatusSource Status { get; }

        public INotificationFeed Notifications { get; }

        /// <summary>The placeholder behind <see cref="Status"/>, for the Debug panel.</summary>
        public PlaceholderResortStatusSource PlaceholderStatus { get; }

        /// <summary>The placeholder behind <see cref="Notifications"/>, for the Debug panel.</summary>
        public PlaceholderNotificationFeed PlaceholderNotifications { get; }
    }
}
