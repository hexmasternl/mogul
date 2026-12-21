namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// The game's achievement state (format 48, game-play-achievements design §6): whether the game is eligible for
    /// achievements, and the counts no other system keeps (this season's breakdowns, loans repaid, ski-patrol
    /// treatments). The unlocks themselves live in the player profile, not the save. Older saves migrate to an eligible
    /// game with zero counts.
    /// </summary>
    public sealed class AchievementsSnapshot
    {
        /// <summary>Whether achievements can unlock in this game; false for sandbox games and after a debug cheat.</summary>
        public bool Enabled = true;

        public int SeasonBreakdowns;

        public int LoansRepaid;

        public int Rescues;
    }
}
