using Mogul.Simulation.Progression;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Sandbox games (game-play-new-game-setup design §5; spec sandbox-mode): unlimited money through the ledger (milestone
    /// Taler rewards are recorded as income without moving the balance), no debt rules or loans, every feature available,
    /// every research project invented and every area unlocked, and no achievements. Applied when a game is created and
    /// again when a save is restored, so a loaded Sandbox game is the same as a new one. The rest of the game (visitors,
    /// reputation, weather, wear, staff, milestones) runs as a Career game on Normal. There is no first-lift tutorial in
    /// the code yet; when game-play-first-lift-tutorial lands it must not start when <see cref="IsSandbox"/>.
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
            Bank.Disabled = IsSandbox; // no debt rules, warnings, rescue loan, administration or loans (sandbox-mode "No debt in Sandbox")
            if (!IsSandbox)
            {
                return;
            }

            DisableAchievements(); // a Sandbox game earns no achievements (game-play-new-game-setup open question, #83)
            Research.GrantAll(); // every project invented, without notifications
            foreach (var feature in FeatureCatalogue.All)
            {
                Features.MakeAvailable(feature.Id); // also the features research does not gate
            }

            RevealAllForSandbox();
        }

        /// <summary>Unlocks every area of the play area in a Sandbox game (none is locked or fogged); no unlock notices.</summary>
        private void RevealAllForSandbox()
        {
            if (!IsSandbox || PlayArea == null)
            {
                return; // the play area comes later (UsePlayArea calls this again)
            }

            var suspended = _unlocks.Suspended;
            _unlocks.Suspended = true;
            foreach (var area in PlayArea.Definition.Areas)
            {
                PlayArea.Reveal(area.Id);
            }

            _unlocks.Suspended = suspended;
            if (!suspended)
            {
                _unlocks.Refresh();
            }
        }
    }
}
