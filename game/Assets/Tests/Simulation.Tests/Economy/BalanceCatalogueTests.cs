using Mogul.Simulation.Economy;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>The shipped balance loads from Resources (game-economy-balance-parameters task 1.3).</summary>
    public sealed class BalanceCatalogueTests
    {
        [Test]
        public void Shipped_Loads()
        {
            var b = BalanceCatalogue.Shipped;
            Assert.IsNotNull(b);
            Assert.Greater(b.Start.BalanceTaler, 0);
            Assert.Greater(b.Lifts.Count, 0);
            Assert.AreSame(b, BalanceCatalogue.Shipped, "loaded once");
        }
    }
}
