using Mogul.Simulation.Economy.Banking;

namespace Mogul.Simulation.Session
{
    /// <summary>The bank: loans, overdraft interest and the debt rules (game-play-bank-loans design §1, §2).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The resort's loans, days below zero, debt status and collateral.</summary>
        public Bank Bank { get; private set; }

        private void InitBanking() => Bank = new Bank(Ledger, Finance, Balance.Bank);
    }
}
