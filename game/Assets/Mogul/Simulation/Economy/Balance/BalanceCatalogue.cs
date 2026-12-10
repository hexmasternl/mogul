using System;

namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// The shipped balance (game-economy-balance-parameters design §2): <c>Content/Resources/Economy/balance.json</c>,
    /// read once on first use like <c>ResearchCatalogue.Tree</c>. In the editor and development builds a file that fails
    /// <see cref="BalanceValidator"/> logs one error listing every problem; release builds trust the tested file. Every
    /// session uses these values unless a test hands it other ones.
    /// </summary>
    public static class BalanceCatalogue
    {
        /// <summary>The Resources path of the balance file.</summary>
        public const string BalanceResource = "Economy/balance";

        private static BalanceParameters _shipped;

        /// <summary>The shipped balance, loaded on first use.</summary>
        public static BalanceParameters Shipped => _shipped ??= LoadShipped();

        /// <summary>
        /// Parses <paramref name="json"/> as the shipped file is parsed: in the editor and development builds its
        /// problems are logged as one error.
        /// </summary>
        public static BalanceParameters FromText(string json)
        {
            var balance = BalanceFile.Parse(json);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var problems = BalanceValidator.Check(balance);
            if (problems.Count > 0)
            {
                UnityEngine.Debug.LogError("The balance file has problems:\n" + string.Join("\n", problems));
            }
#endif
            return balance;
        }

        private static BalanceParameters LoadShipped()
        {
            var asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>(BalanceResource);
            if (asset == null)
            {
                throw new InvalidOperationException("The balance file is missing: Resources/" + BalanceResource);
            }

            return FromText(asset.text);
        }
    }
}
