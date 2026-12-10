using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Economy
{
    /// <summary>The Terrain work part of a lift price (game-play-lift-station-levelling task 3.1).</summary>
    public sealed class LevellingPriceTests
    {
        private static readonly float2 Base = TowLineSolverTests.Base;

        private static CostCalculator Costs => new CostCalculator(DefaultPrices.List);

        private static TowLinePlan Solve(SyntheticTowTerrain terrain) => TowLineSolverTests.Solve(terrain, TowLineSolverTests.TopFor(300f, 15f));

        [Test]
        public void NoLevelling_NoTerrainWorkPart()
        {
            var quote = Costs.QuoteTowLine(Solve(SyntheticTowTerrain.Slope(15f)));
            Assert.IsFalse(quote.Parts.Any(p => p.Kind == QuotePartKind.TerrainWork));
            Assert.AreEqual(0, Costs.TerrainWorkTaler(null));
        }

        [Test]
        public void SteeperGround_CostsMoreTerrainWork_AndItIsInTheTotal()
        {
            var gentle = Solve(TowStationLevellingTests.Pieces((0f, 18f), (Base.y + 25f, 15f)));
            var steep = Solve(TowStationLevellingTests.Pieces((0f, 26f), (Base.y + 25f, 15f)));
            Assert.AreEqual(1, gentle.Levellings.Count, string.Join(", ", gentle.Issues));
            Assert.AreEqual(1, steep.Levellings.Count, string.Join(", ", steep.Issues));
            var a = Costs.QuoteTowLine(gentle);
            var b = Costs.QuoteTowLine(steep);
            Assert.Greater(a.RawPartTaler(QuotePartKind.TerrainWork), 0);
            Assert.Greater(b.RawPartTaler(QuotePartKind.TerrainWork), a.RawPartTaler(QuotePartKind.TerrainWork));
            Assert.AreEqual(a.Parts.Sum(p => p.Taler), a.TotalTaler);
        }

        [Test]
        public void TreesInTheLevelling_AreChargedOnce_UnderTerrainWork()
        {
            var tree = Base + new float2(1f, -2f); // in the base footprint, inside the levelling
            var terrain = TowStationLevellingTests.Pieces((0f, 20f), (Base.y + 25f, 15f)).WithTree(tree);
            var plan = Solve(terrain);
            Assert.AreEqual(1, plan.Levellings.Count, string.Join(", ", plan.Issues));
            CollectionAssert.Contains(plan.Levellings[0].Trees, 0);
            CollectionAssert.DoesNotContain(plan.ClearedTrees, 0, "not in the line's clearing part");
            var without = Solve(TowStationLevellingTests.Pieces((0f, 20f), (Base.y + 25f, 15f)));
            Assert.AreEqual(DefaultPrices.List.PerTreeTaler,
                Costs.TerrainWorkTaler(plan.Levellings) - Costs.TerrainWorkTaler(without.Levellings));
        }
    }
}
