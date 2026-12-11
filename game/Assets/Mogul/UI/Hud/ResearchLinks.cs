using System;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// Where research-related buttons lead (game-play-research-panel design §5, §7): the Game scene sets these when its
    /// HUD is built and clears them when it goes away, so a build tool's locked card or a notification action can
    /// open the Research panel or the build row without knowing the scene.
    /// </summary>
    public static class ResearchLinks
    {
        /// <summary>Opens the Research panel; null when no game HUD is up.</summary>
        public static Action OpenResearch { get; set; }

        /// <summary>Opens the build row; null when no game HUD is up.</summary>
        public static Action OpenBuildMenu { get; set; }

        /// <summary>Opens the Staff panel (game-play-mechanic-pool); null when no game HUD is up.</summary>
        public static Action OpenStaff { get; set; }

        /// <summary>Opens the Bank panel (game-play-bank-loans); null when no game HUD is up.</summary>
        public static Action OpenBank { get; set; }

        /// <summary>Opens the Lift passes panel with its Parking section in view (game-play-parking-lot-upgrade D5).</summary>
        public static Action OpenParkingFee { get; set; }
    }
}
