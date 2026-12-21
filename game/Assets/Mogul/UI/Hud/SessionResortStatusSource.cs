using System;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Game scene's status source (game-play-economy design §5): with a running game every figure comes from the
    /// session — the balance from its ledger, the weather and snow depths from its weather, the Resort and Slopes
    /// counts from its visitors (game-ui-hud-updates design §1). Only without a game are the placeholder's figures
    /// shown. Allocation-free.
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
                if (game == null)
                {
                    return status;
                }

                // The weather figures come from the session's weather (game-play-weather design §7).
                var heights = game.WeatherHeights;
                var village = game.WeatherAt(heights.Village);
                var wind = game.WeatherAt(heights.Mid).WindKmh;
                // The visitor figures come from the session's visitors (game-ui-hud-updates design §1).
                return status.WithBalance(game.Ledger.Unlimited ? ResortStatus.UnlimitedBalance : game.BalanceTaler) // Sandbox: Unlimited
                    .WithWeather(village.AirC, game.SnowDepths.TopCm, game.SnowDepths.ValleyCm, village.Sky, wind)
                    .WithVisitors(game.VisitorsInResort, game.VisitorsOnSlopes);
            }
        }

        /// <summary>
        /// The debug panel's money nudge: changes the balance by <paramref name="taler"/> through the game's ledger (and makes the game
        /// ineligible for achievements), or the placeholder without a game.
        /// </summary>
        public void AddToBalance(long taler)
        {
            var game = _game();
            if (game != null)
            {
                // A debug cheat changes the game: it is no longer eligible for achievements, for good (game-play-achievements design §6).
                game.DisableAchievements();
                if (taler >= 0)
                {
                    game.Ledger.Receive(taler, Mogul.Simulation.Economy.Finance.FinanceCategory.OtherIncome);
                }
                else
                {
                    game.Ledger.Book(-taler, Mogul.Simulation.Economy.Finance.FinanceCategory.OtherExpenses);
                }
            }
            else
            {
                _placeholder.AddToBalance(taler);
            }
        }
    }
}
