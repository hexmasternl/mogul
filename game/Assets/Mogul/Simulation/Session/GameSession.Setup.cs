using Mogul.Simulation.Setup;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// The game's setup (game-play-new-game-setup design §1): mode, difficulty and scenario state, given at creation and
    /// replaced by a save's setup on load. Systems read it from here; nothing reads a global.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>How this game was set up; Career, Normal unless the game was created or loaded with another setup.</summary>
        public GameSetup Setup { get; private set; }

        /// <summary>The game's mode (a shortcut for <c>Setup.Mode</c>).</summary>
        public GameMode Mode => Setup.Mode;

        /// <summary>The game's difficulty (a shortcut for <c>Setup.Difficulty</c>).</summary>
        public DifficultyValues Difficulty => Setup.Difficulty;

        /// <summary>
        /// Makes <paramref name="setup"/> (Career, Normal when null) this game's setup: at creation, and again when a save
        /// is restored into the new session. Starting money is not touched here: it is applied once, when a new game's
        /// ledger is opened.
        /// </summary>
        private void UseSetup(GameSetup setup)
        {
            Setup = setup ?? GameSetup.CareerNormal;
            var difficulty = Setup.Difficulty;
            Prices = Balance.Prices.WithConstructionFactor(difficulty.ConstructionPrices); // the same list on Normal
            Visitors.DemandFactor = (float)difficulty.VisitorDemand; // the breakdown rate is read by the maintenance roll
            if (!Weather.Harshness.Equals(difficulty.Weather))
            {
                UseWeatherSeed(Weather.Seed); // the same seed with the game's weather harshness
            }

            if (_milestones != null)
            {
                UseScenario(); // at creation the milestones call this once they exist
            }
        }

        /// <summary>
        /// A new game's starting balance (game-difficulty "Starting money"): the balance file's starting balance times the
        /// starting money value, rounded to the money rounding step; exactly the file's balance on Normal.
        /// </summary>
        public static long StartingBalanceTaler(Mogul.Simulation.Economy.BalanceParameters balance, GameSetup setup)
        {
            var start = balance.Start.BalanceTaler;
            var factor = setup?.Difficulty.StartingMoney ?? 1.0;
            return factor == 1.0
                ? start
                : balance.Rounding.Round((long)System.Math.Round(start * factor, System.MidpointRounding.AwayFromZero));
        }
    }
}
