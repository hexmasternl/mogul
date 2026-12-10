using System;

namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// The shipped balance (game-economy-balance-parameters design §2): <c>Content/Resources/Economy/balance.json</c>,
    /// read once on first use like <c>ResearchCatalogue.Tree</c>. Every session uses these values unless a test hands it
    /// other ones.
    /// </summary>
    public static class BalanceCatalogue
    {
        /// <summary>The Resources path of the balance file.</summary>
        public const string BalanceResource = "Economy/balance";

        private static BalanceParameters _shipped;

        /// <summary>The shipped balance, loaded on first use.</summary>
        public static BalanceParameters Shipped => _shipped ??= LoadShipped();

        private static BalanceParameters LoadShipped()
        {
            var asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>(BalanceResource);
            if (asset == null)
            {
                throw new InvalidOperationException("The balance file is missing: Resources/" + BalanceResource);
            }

            return BalanceFile.Parse(asset.text);
        }
    }
}
