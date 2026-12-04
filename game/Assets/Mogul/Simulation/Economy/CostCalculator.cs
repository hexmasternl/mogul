using System;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain.Editing;

namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// Turns a build plan into a <see cref="Quote"/> (build-costs spec, game-play-economy design §3). The tree and rock
    /// counts come from the clearing the session already computes, so the price and the removal always agree.
    /// </summary>
    public sealed class CostCalculator
    {
        public CostCalculator(PriceList prices) => Prices = prices ?? throw new ArgumentNullException(nameof(prices));

        public PriceList Prices { get; }

        /// <summary>
        /// A tow line: two stations, the line between the station centres in whole metres, and the corridor trees.
        /// </summary>
        public Quote QuoteTowLine(TowLinePlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            return QuoteLine(plan.Type.Id, plan.Length, plan.ClearedTrees.Length);
        }

        /// <summary>Any lift line: two stations at the type's station price, whole metres at its per-metre price, and the trees.</summary>
        public Quote QuoteLine(string liftTypeId, float lengthM, int trees)
        {
            var price = Prices.Lift(liftTypeId);
            var metres = (long)Math.Round(lengthM, MidpointRounding.AwayFromZero);
            return new Quote(new[]
            {
                new QuotePart(QuotePartKind.Stations, 2 * price.StationTaler),
                new QuotePart(QuotePartKind.Line, metres * price.PerMetreTaler),
                new QuotePart(QuotePartKind.Clearing, trees * Prices.PerTreeTaler),
            }, trees, 0);
        }

        /// <summary>An apartment: the design's build cost and the trees under it.</summary>
        public Quote QuoteApartment(in ApartmentDesign design, in ApartmentPlacementResult placement) =>
            QuoteBuilding(design.Id, placement.Trees?.Length ?? 0);

        /// <summary>Any priced building design and the trees removed under it.</summary>
        public Quote QuoteBuilding(string designId, int trees) =>
            new Quote(new[]
            {
                new QuotePart(QuotePartKind.Building, Prices.Building(designId).BuildTaler),
                new QuotePart(QuotePartKind.Clearing, trees * Prices.PerTreeTaler),
            }, trees, 0);

        /// <summary>
        /// A flatten: earth moved (cut plus fill, whole m³ rounded up), ground reshaped (the square and its band,
        /// whole m² rounded up) and the trees and rocks it clears.
        /// </summary>
        public Quote QuoteFlatten(FlattenPlan plan, int trees, int rocks)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            var cubicMetres = (long)Math.Ceiling(Math.Max(0.0, plan.Volume) - 1e-6);
            var squareMetres = (long)Math.Ceiling(ReshapedArea(plan.Side, plan.Band) - 1e-6);
            return new Quote(new[]
            {
                new QuotePart(QuotePartKind.Earthworks, cubicMetres * Prices.PerCubicMetreTaler + squareMetres * Prices.PerSquareMetreTaler),
                new QuotePart(QuotePartKind.Clearing, trees * Prices.PerTreeTaler + rocks * Prices.PerRockTaler),
            }, trees, rocks);
        }

        /// <summary>The square of <paramref name="side"/> plus every point within <paramref name="band"/> of it (m²).</summary>
        public static double ReshapedArea(float side, float band) =>
            (double)side * side + 4.0 * side * band + Math.PI * band * band;
    }
}
