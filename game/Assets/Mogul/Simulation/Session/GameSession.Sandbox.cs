namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Sandbox games (game-play-new-game-setup design §5; spec sandbox-mode): unlimited money through the ledger, and no
    /// achievements. Applied when a game is created and again when a save is restored, so a loaded Sandbox game is the
    /// same as a new one.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>True in a Sandbox game (a shortcut for <c>Setup.IsSandbox</c>).</summary>
        public bool IsSandbox => Setup.IsSandbox;

        /// <summary>Switches the Sandbox rules on in a Sandbox game; changes nothing in other modes.</summary>
        private void ApplySandbox()
        {
            // Every booking is still recorded (Finance, Statistics), but the balance never moves and every purchase is allowed.
            Ledger.Unlimited = IsSandbox;
            if (!IsSandbox)
            {
                return;
            }

            DisableAchievements(); // a Sandbox game earns no achievements (game-play-new-game-setup open question, #83)
        }
    }
}
