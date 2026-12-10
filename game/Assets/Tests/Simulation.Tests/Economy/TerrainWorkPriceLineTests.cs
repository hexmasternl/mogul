using Mogul.Simulation.Economy;
using Mogul.UI.Build;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>The Terrain work part in the lift step bars' price line (game-play-lift-station-levelling task 3.2).</summary>
    public sealed class TerrainWorkPriceLineTests
    {
        [Test]
        public void TerrainWork_IsListedWithTheOtherParts_AndInTheTotal()
        {
            var quote = new Quote(new[]
            {
                new QuotePart(QuotePartKind.Stations, 200_000),
                new QuotePart(QuotePartKind.Line, 100_000),
                new QuotePart(QuotePartKind.Clearing, 0),
                new QuotePart(QuotePartKind.TerrainWork, 40_000),
            }, 0, 0);
            Assert.AreEqual(340_000, quote.TotalTaler);
            StringAssert.Contains("terrain work", BuildStepBar.PriceLine(quote));
            Assert.AreEqual("Not enough money: " + Mogul.UI.Hud.HudFormat.Taler(340_000) + " needed.",
                BuildStepBar.AffordabilityText(new Affordability(AffordabilityKind.TooExpensive, 340_000, 100)));
        }
    }
}
