using Mogul.Simulation.Session;
using Mogul.Tests.Lifts;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>A new game starts with Tl 2,000,000 (game-play-larger-start task 3.2).</summary>
    public sealed class StartingBalanceTests
    {
        [Test]
        public void ANewGameSession_StartsWithTwoMillionTaler()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            var session = new GameSession(terrain, terrain.RemovedTrees);
            Assert.AreEqual(2_000_000L, GameSession.StartingBalanceTaler);
            Assert.AreEqual(2_000_000L, session.BalanceTaler);
        }
    }
}
