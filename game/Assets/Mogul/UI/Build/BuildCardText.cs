using Mogul.Simulation.Economy;
using Mogul.UI.Hud;

namespace Mogul.UI.Build
{
    /// <summary>The texts of a build card's price row (game-ui-build-cards design §4).</summary>
    public static class BuildCardText
    {
        /// <summary>"Tl 120,000" for a building, "from Tl 85,000" for a lift (a minimum price).</summary>
        public static string Price(CardPrice price) => (price.IsMinimum ? "from " : string.Empty) + HudFormat.Taler(price.Taler);
    }
}
