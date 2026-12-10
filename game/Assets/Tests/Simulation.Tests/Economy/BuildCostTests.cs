using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Accommodation;
using Mogul.Tests.Lifts;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Economy
{
    /// <summary>Quotes, charging and affordability (build-costs spec; game-play-economy task 2.4).</summary>
    public sealed class BuildCostTests
    {
        private static readonly LiftPrice TBar = DefaultPrices.List.Lift(TowLiftCatalogue.TBarId);

        private static GameSession TowSession(params float2[] trees)
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            foreach (var t in trees)
            {
                terrain = terrain.WithTree(t);
            }

            return new GameSession(terrain, terrain.RemovedTrees);
        }

        [Test]
        public void LiftPrice_GrowsWithLength_ByThePricePerMetre()
        {
            var session = TowSession();
            var short400 = session.PlanTowLine(TowLiftCatalogue.TBar, Base, TopFor(400f, 15f));
            var long800 = session.PlanTowLine(TowLiftCatalogue.TBar, Base, TopFor(800f, 15f));
            Assert.IsTrue(short400.IsValid && long800.IsValid, string.Join(", ", short400.Issues.Concat(long800.Issues)));
            var a = session.QuoteTowLine(short400);
            var b = session.QuoteTowLine(long800);
            Assert.AreEqual(400 * TBar.PerMetreTaler, b.RawTotalTaler - a.RawTotalTaler);
            Assert.AreEqual(2 * TBar.StationTaler, a.RawPartTaler(QuotePartKind.Stations));
            Assert.AreEqual(400 * TBar.PerMetreTaler, a.RawPartTaler(QuotePartKind.Line));
            Assert.AreEqual(0, a.RawPartTaler(QuotePartKind.Clearing));
        }

        [Test]
        public void LiftPrice_CountsTheCorridorTrees()
        {
            var session = TowSession(Base + new float2(0.5f, 120f), Base + new float2(-1f, 200f), Base + new float2(60f, 200f));
            var plan = session.PlanTowLine(TowLiftCatalogue.TBar, Base, TopFor(400f, 15f));
            Assert.IsTrue(plan.IsValid, string.Join(", ", plan.Issues));
            Assert.AreEqual(2, plan.ClearedTrees.Length);
            var quote = session.QuoteTowLine(plan);
            Assert.AreEqual(2, quote.Trees);
            Assert.AreEqual(2 * DefaultPrices.List.PerTreeTaler, quote.RawPartTaler(QuotePartKind.Clearing));
            Assert.AreEqual(2 * TBar.StationTaler + 400 * TBar.PerMetreTaler + 2 * DefaultPrices.List.PerTreeTaler, quote.RawTotalTaler);
            Assert.AreEqual(DefaultPrices.List.Rounding.Round(quote.RawTotalTaler), quote.TotalTaler, "the price is rounded once, on its total");
        }

        [Test]
        public void ApartmentPrice_IsTheDesignPlusItsTrees()
        {
            var centre = new float2(60f, 60f);
            var id = ApartmentCatalogue.IdOf(ApartmentSize.Medium, ApartmentVariant.Regular);
            var cover = new MapCover();
            cover.Trees.Add(new TreePlacement { Position = centre, Scale = 1f });
            cover.Trees.Add(new TreePlacement { Position = centre + new float2(2f, 2f), Scale = 1f });
            cover.Trees.Add(new TreePlacement { Position = centre + new float2(40f, 0f), Scale = 1f });
            var session = GameSession.FromMap(ApartmentPlacementTests.Field((x, z) => 1500f, 121), cover);
            var design = ApartmentCatalogue.Get(id);
            var placement = session.CheckApartment(design, centre, 0f);
            Assert.IsTrue(placement.IsValid, placement.Issue.ToString());
            var quote = session.QuoteApartment(design, placement);
            Assert.AreEqual(DefaultPrices.List.Building(id).BuildTaler + 2 * DefaultPrices.List.PerTreeTaler, quote.RawTotalTaler);
            Assert.AreEqual(DefaultPrices.List.Rounding.Round(quote.RawTotalTaler), quote.TotalTaler, "rounded by the price rounding rule");

            var before = session.BalanceTaler;
            var result = new BuildApartmentCommand(id, centre, 0f, quote).Execute(session);
            Assert.IsTrue(result.Built);
            Assert.AreEqual(before - quote.TotalTaler, session.BalanceTaler);
        }

        [Test]
        public void LargerFlatten_CostsMore_AndClearingIsPriced()
        {
            var spot = new float2(400f, 400f);
            var cover = new MapCover();
            cover.Trees.Add(new TreePlacement { Position = spot + new float2(2f, 3f), Scale = 1f });
            cover.Rocks.Add(new RockPlacement { Position = spot + new float2(-4f, 5f), Scale = 1f });
            var session = GameSession.FromMap(FlattenCheckTests.Slope(8f), new MapCover());
            var small = session.PlanFlatten(spot, 20f);
            var large = session.PlanFlatten(spot, 40f);
            Assert.Greater(session.QuoteFlatten(large).TotalTaler, session.QuoteFlatten(small).TotalTaler);
            Assert.AreEqual(0, session.QuoteFlatten(large).RawPartTaler(QuotePartKind.Clearing));

            var forest = GameSession.FromMap(FlattenCheckTests.Slope(8f), cover);
            var quote = forest.QuoteFlatten(forest.PlanFlatten(spot, 20f));
            Assert.AreEqual(1, quote.Trees);
            Assert.AreEqual(1, quote.Rocks);
            Assert.AreEqual(DefaultPrices.List.PerTreeTaler + DefaultPrices.List.PerRockTaler, quote.RawPartTaler(QuotePartKind.Clearing));
            Assert.Greater(quote.PartTaler(QuotePartKind.Earthworks), 0);
        }

        [Test]
        public void Flatten_ChargesExactlyTheQuote()
        {
            var session = GameSession.FromMap(FlattenCheckTests.Slope(8f), new MapCover());
            var plan = session.PlanFlatten(new float2(400f, 400f), 16f);
            Assert.IsEmpty(session.CheckFlatten(plan));
            var quote = session.QuoteFlatten(plan);
            var before = session.BalanceTaler;
            var result = session.Flatten(plan, quote);
            Assert.IsTrue(result.Applied);
            Assert.AreEqual(quote, result.Quote);
            Assert.AreEqual(before - quote.TotalTaler, session.BalanceTaler);
        }

        [Test]
        public void TowLift_ChargesExactlyTheQuote()
        {
            var session = TowSession(Base + new float2(0.5f, 120f));
            var plan = session.PlanTowLine(TowLiftCatalogue.TBar, Base, TopFor(640f, 15f));
            var quote = session.QuoteTowLine(plan);
            var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, Base, TopFor(640f, 15f), quote).Execute(session);
            Assert.IsTrue(result.Built, result.Affordability.ToString());
            Assert.AreEqual(Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Start.BalanceTaler - quote.TotalTaler, session.BalanceTaler);
            Assert.AreEqual(2 * TBar.StationTaler + 640 * TBar.PerMetreTaler + DefaultPrices.List.PerTreeTaler, quote.RawTotalTaler);
            Assert.AreEqual(360_000, quote.TotalTaler, "a 640 m T-bar and one tree: Tl 360,150 before rounding");
        }

        [Test]
        public void UnaffordableBuild_IsRefused_AndChangesNothing()
        {
            var session = TowSession();
            session.BalanceTaler = 200_000;
            var plan = session.PlanTowLine(TowLiftCatalogue.TBar, Base, TopFor(640f, 15f));
            var quote = session.QuoteTowLine(plan);
            Assert.AreEqual(AffordabilityKind.TooExpensive, session.CanAfford(quote).Kind);
            var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, Base, TopFor(640f, 15f), quote).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(AffordabilityKind.TooExpensive, result.Affordability.Kind);
            Assert.AreEqual(quote.TotalTaler, result.Affordability.PriceTaler);
            Assert.AreEqual(200_000, session.BalanceTaler);
            Assert.IsEmpty(session.Lifts.TowLifts);
        }

        [Test]
        public void NegativeBalance_RefusesEvenACheapBuild()
        {
            var session = GameSession.FromMap(FlattenCheckTests.Slope(8f), new MapCover());
            session.BalanceTaler = -1_500;
            var plan = session.PlanFlatten(new float2(400f, 400f), 4f);
            var quote = session.QuoteFlatten(plan);
            Assert.AreEqual(AffordabilityKind.NegativeBalance, session.CanAfford(quote).Kind);
            var result = session.Flatten(plan, quote);
            Assert.IsFalse(result.Applied);
            Assert.AreEqual(AffordabilityKind.NegativeBalance, result.Affordability.Kind);
            Assert.AreEqual(-1_500, session.BalanceTaler);
            Assert.IsEmpty(session.Flattens);
        }

        [Test]
        public void ExactBalance_IsEnough()
        {
            var ledger = new Ledger(500);
            var quote = new Quote(new[] { new QuotePart(QuotePartKind.Building, 500) }, 0, 0);
            Assert.IsTrue(ledger.Charge(quote).IsOk);
            Assert.AreEqual(0, ledger.BalanceTaler);
        }

        [Test]
        public void StaleQuote_IsRefused()
        {
            var session = TowSession();
            var stale = session.QuoteTowLine(session.PlanTowLine(TowLiftCatalogue.TBar, Base, TopFor(400f, 15f)));
            var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, Base, TopFor(640f, 15f), stale).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(AffordabilityKind.PriceChanged, result.Affordability.Kind);
            Assert.AreEqual(Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Start.BalanceTaler, session.BalanceTaler);
        }
    }
}
