using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>The slope quote (task 3.2) and building a slope (task 3.3) of game-play-slope-creator.</summary>
    public sealed class SlopeBuildTests
    {
        private static readonly float2 Top = new float2(600f, 1000f);
        private static readonly float2 Bottom = new float2(600f, 400f);

        private static SlopeRequest Down() => new SlopeRequest(Top, 60f, Bottom, 60f);

        private static GameSession Forest(out MapCover cover)
        {
            cover = new MapCover();
            for (var z = 420f; z < 980f; z += 20f)
            {
                cover.Trees.Add(new TreePlacement { Position = new float2(600f, z), Scale = 1f });
                cover.Trees.Add(new TreePlacement { Position = new float2(660f, z), Scale = 1f });
            }

            cover.Rocks.Add(new RockPlacement { Position = new float2(595f, 800f), Scale = 1f });
            return GameSession.FromMap(SlopeSmoothingTests.HumpyHill(), cover);
        }

        [Test]
        public void QuotePartsMatchTheClearedCoverAndSmoothedArea()
        {
            var session = Forest(out _);
            var estimate = session.EstimateSlope(Down());
            var prices = session.Prices;
            Assert.That(estimate.Trees.Length, Is.EqualTo(28));
            Assert.That(estimate.Rocks.Length, Is.EqualTo(1));
            Assert.That(estimate.Quote.Trees, Is.EqualTo(28));
            Assert.That(estimate.Quote.Rocks, Is.EqualTo(1));
            Assert.That(estimate.Quote.RawPartTaler(QuotePartKind.Slope), Is.EqualTo(600 * prices.PerSlopeMetreTaler));
            Assert.That(estimate.Quote.RawPartTaler(QuotePartKind.Clearing), Is.EqualTo(28 * prices.PerTreeTaler + prices.PerRockTaler));
            var square = (long)System.Math.Ceiling(estimate.Smoothing.ReshapedArea - 1e-6);
            var cubic = (long)System.Math.Ceiling(estimate.Smoothing.EarthMoved - 1e-6);
            Assert.That(square, Is.GreaterThan(0));
            Assert.That(estimate.Quote.RawPartTaler(QuotePartKind.Earthworks), Is.EqualTo(square * prices.PerSquareMetreTaler + cubic * prices.PerCubicMetreTaler));
        }

        [Test]
        public void SmoothGroundHasNoSmoothingPart()
        {
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            var quote = session.EstimateSlope(Down()).Quote;
            Assert.That(quote.Parts.Select(p => p.Kind), Has.No.Member(QuotePartKind.Earthworks));
            Assert.That(quote.RawTotalTaler, Is.EqualTo(600 * DefaultPrices.List.PerSlopeMetreTaler));
        }

        [Test]
        public void DefaultPriceListHasTheSlopePrice()
        {
            Assert.That(DefaultPrices.List.PerSlopeMetreTaler, Is.EqualTo(DefaultPrices.List.PerSlopeMetreTaler));
            Assert.That(DefaultPrices.List.PerSlopeMetreTaler, Is.GreaterThan(0));
        }

        [Test]
        public void BuildChargesClearsSmoothsAndAddsToTheNetwork()
        {
            var session = Forest(out var cover);
            var estimate = session.EstimateSlope(Down());
            var before = session.BalanceTaler;
            var hx = 300;
            var hz = 350;
            var humpBefore = session.Field[hx, hz];
            var otherTree = cover.Trees.Count - 1; // a tree at x 660, outside the 30 m strip

            var result = session.BuildSlope(Down(), estimate.Quote);

            Assert.That(result.Built, Is.True);
            Assert.That(session.BalanceTaler, Is.EqualTo(before - estimate.Quote.TotalTaler));
            Assert.That(session.RemovedTrees.OrderBy(t => t), Is.EqualTo(estimate.Trees));
            Assert.That(session.RemovedTrees, Has.No.Member(otherTree));
            Assert.That(session.RemovedRocks, Is.EqualTo(estimate.Rocks));
            Assert.That(session.Field[hx, hz], Is.LessThan(humpBefore - 0.4f), "The hump was smoothed.");
            Assert.That(session.SlopeNetwork.Slopes.Count, Is.EqualTo(1));
            Assert.That(session.SlopeNetwork.Zones.Count, Is.EqualTo(2));
            Assert.That(result.Slope.Colour, Is.EqualTo(estimate.Plan.Profile.Colour));
        }

        [Test]
        public void UnaffordableSlopeBuildsNothing()
        {
            var session = Forest(out _);
            session.BalanceTaler = 100;
            var heights = (float[])session.Field.Heights.Clone();
            var result = session.BuildSlope(Down());
            Assert.That(result.Built, Is.False);
            Assert.That(session.BalanceTaler, Is.EqualTo(100));
            Assert.That(session.RemovedTrees, Is.Empty);
            Assert.That(session.SlopeNetwork.Slopes, Is.Empty);
            Assert.That(session.Field.Heights, Is.EqualTo(heights));
        }

        [Test]
        public void InvalidOrRepricedSlopeBuildsNothing()
        {
            var session = Forest(out _);
            Assert.That(session.BuildSlope(new SlopeRequest(Bottom, 60f, Top, 60f)).Built, Is.False, "Uphill is refused.");
            var stale = new Quote(new[] { new QuotePart(QuotePartKind.Slope, 1) }, 0, 0);
            Assert.That(session.BuildSlope(Down(), stale).Built, Is.False, "A re-priced slope is refused.");
            Assert.That(session.SlopeNetwork.Slopes, Is.Empty);
        }

        [Test]
        public void SecondSlopeJoinsTheExistingStartZone()
        {
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            Assert.That(session.BuildSlope(Down()).Built, Is.True);
            var zone = session.SlopeNetwork.ZoneAt(Top);
            var result = session.BuildSlope(new SlopeRequest(zone.Centre, zone.Diameter, new float2(800f, 450f), 60f, null, 30f, zone.Id));
            Assert.That(result.Built, Is.True);
            Assert.That(session.SlopeNetwork.Zones.Count, Is.EqualTo(3));
            Assert.That(session.SlopeNetwork.SlopesFrom(zone.Id).Count, Is.EqualTo(2));
        }

        [Test]
        public void TreesInANewZoneArePricedAndRemoved()
        {
            var cover = new MapCover();
            cover.Trees.Add(new TreePlacement { Position = new float2(620f, 1010f), Scale = 1f }); // start zone, beside the strip
            cover.Trees.Add(new TreePlacement { Position = new float2(575f, 395f), Scale = 1f }); // end zone, beside the strip
            cover.Trees.Add(new TreePlacement { Position = new float2(640f, 1000f), Scale = 1f }); // outside the 60 m zone
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), cover);

            var estimate = session.EstimateSlope(Down());
            Assert.That(estimate.Trees, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(estimate.Quote.Trees, Is.EqualTo(2));

            Assert.That(session.BuildSlope(Down(), estimate.Quote).Built, Is.True);
            Assert.That(session.RemovedTrees.OrderBy(t => t), Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void AJoinedZoneIsNotPricedAgain()
        {
            var cover = new MapCover();
            cover.Trees.Add(new TreePlacement { Position = new float2(620f, 1010f), Scale = 1f });
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), cover);
            var zone = session.SlopeNetwork.AddZone(Top, 60f); // built by an earlier slope

            var joined = session.EstimateSlope(new SlopeRequest(zone.Centre, zone.Diameter, Bottom, 60f, null, 30f, zone.Id));
            Assert.That(joined.Trees, Is.Empty, "The joined zone's clearing is not priced again.");

            var fresh = session.EstimateSlope(Down());
            Assert.That(fresh.Trees, Is.EqualTo(new[] { 0 }), "A new zone in the same place would be.");
        }
    }
}
