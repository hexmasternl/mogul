using System;

namespace Mogul.Simulation.Views
{
    /// <summary>Where notifications come from (game-player-hud design §5). The HUD's queue listens to it.</summary>
    public interface INotificationFeed
    {
        event Action<Notification> Raised;
    }
}
