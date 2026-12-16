using System;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;
using Mogul.UI.Build;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Game scene's per-game HUD data (game-player-hud design §7): where the HUD reads the resort's figures and
    /// notifications from. With a game the balance, weather, snow depths and visitor counts come from the running
    /// game (game-play-economy design §5, game-ui-hud-updates design §1); the notifications are still placeholders.
    /// Created per game by <c>GameSceneController</c>, never a static.
    /// </summary>
    public sealed class HudSession
    {
        /// <param name="game">The running game whose balance the HUD shows; null: the placeholder balance only.</param>
        public HudSession(Func<GameSession> game = null)
        {
            PlaceholderStatus = new PlaceholderResortStatusSource();
            PlaceholderNotifications = new PlaceholderNotificationFeed();
            GameStatus = game != null ? new SessionResortStatusSource(PlaceholderStatus, game) : null;
            Status = (IResortStatusSource)GameStatus ?? PlaceholderStatus;
            Notifications = PlaceholderNotifications;
            Tools = new BuildToolRegistry();
        }

        public IResortStatusSource Status { get; }

        public INotificationFeed Notifications { get; }

        /// <summary>The build tools of this game (design §6).</summary>
        public BuildToolRegistry Tools { get; }

        /// <summary>The placeholder behind the non-money figures of <see cref="Status"/>, for the Debug panel.</summary>
        public PlaceholderResortStatusSource PlaceholderStatus { get; }

        /// <summary>The session-backed source behind <see cref="Status"/> when a game was given; null otherwise.</summary>
        public SessionResortStatusSource GameStatus { get; }

        /// <summary>The placeholder behind <see cref="Notifications"/>, for the Debug panel.</summary>
        public PlaceholderNotificationFeed PlaceholderNotifications { get; }

        /// <summary>The Debug panel's balance nudge: through the game's ledger when there is a game.</summary>
        public void AddToBalance(long taler)
        {
            if (GameStatus != null)
            {
                GameStatus.AddToBalance(taler);
            }
            else
            {
                PlaceholderStatus.AddToBalance(taler);
            }
        }
    }
}
