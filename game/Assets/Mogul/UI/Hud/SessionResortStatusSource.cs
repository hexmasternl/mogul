using System;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Game scene's status source (game-play-economy design §5): the balance comes from the running game's ledger;
    /// the figures the simulation does not have yet (weather, visitors) still come from the placeholder. Without a
    /// game the placeholder's balance is shown. Allocation-free.
    /// </summary>
    public sealed class SessionResortStatusSource : IResortStatusSource
    {
        private readonly PlaceholderResortStatusSource _placeholder;
        private readonly Func<GameSession> _game;

        public SessionResortStatusSource(PlaceholderResortStatusSource placeholder, Func<GameSession> game)
        {
            _placeholder = placeholder ?? throw new ArgumentNullException(nameof(placeholder));
            _game = game ?? throw new ArgumentNullException(nameof(game));
        }

        public ResortStatus Current
        {
            get
            {
                var game = _game();
                var status = _placeholder.Current;
                return game == null ? status : status.WithBalance(game.BalanceTaler);
            }
        }

        /// <summary>Changes the balance by <paramref name="taler"/>: through the game's ledger, or the placeholder without a game.</summary>
        public void AddToBalance(long taler)
        {
            var game = _game();
            if (game != null)
            {
                game.Ledger.Receive(taler);
            }
            else
            {
                _placeholder.AddToBalance(taler);
            }
        }
    }
}
