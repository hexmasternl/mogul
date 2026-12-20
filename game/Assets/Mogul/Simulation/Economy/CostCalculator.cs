using System;
using System.Collections.Generic;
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
        /// A tow line: two stations, the line between the station centres in whole metres, the corridor trees and, when
        /// a station is levelled, its terrain work (lift-station-levelling).
        /// </summary>
        public Quote QuoteTowLine(TowLinePlan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            return QuoteLine(plan.Type.Id, plan.Length, plan.ClearedTrees.Length, 2, plan.Levellings);
        }

        /// <summary>Any lift line: two stations at the type's station price, whole metres at its per-metre price, and the trees.</summary>
        public Quote QuoteLine(string liftTypeId, float lengthM, int trees) => QuoteLine(liftTypeId, lengthM, trees, 2);

        /// <summary>
        /// Any lift line with <paramref name="stations"/> stations (two, or three for a gondola with a mid-station) at the
        /// type's station price, whole metres between the end station centres at its per-metre price, and the trees.
        /// </summary>
        public Quote QuoteLine(string liftTypeId, float lengthM, int trees, int stations) => QuoteLine(liftTypeId, lengthM, trees, stations, null);

        /// <summary>
        /// Any lift line, plus a <see cref="QuotePartKind.TerrainWork"/> part for its station levellings when it has any
        /// (lift-station-levelling): priced like a flatten. The trees in <paramref name="trees"/> are the line's own
        /// (corridor and footprints outside the levellings); rocks in <paramref name="lineRocks"/> are already paid by
        /// the line and are not charged again.
        /// </summary>
        public Quote QuoteLine(string liftTypeId, float lengthM, int trees, int stations, IReadOnlyList<StationLevellingPlan> levellings,
            ICollection<int> lineRocks = null)
        {
            var price = Prices.Lift(liftTypeId);
            var metres = PriceList.WholeMetres(lengthM); // Stations + Line is Prices.LinePrice(...)
            var parts = new List<QuotePart>
            {
                new QuotePart(QuotePartKind.Stations, stations * price.StationTaler),
                new QuotePart(QuotePartKind.Line, metres * price.PerMetreTaler),
                new QuotePart(QuotePartKind.Clearing, trees * Prices.PerTreeTaler),
            };
            var work = TerrainWorkTaler(levellings, lineRocks);
            if (work > 0)
            {
                parts.Add(new QuotePart(QuotePartKind.TerrainWork, work));
            }

            return Prices.Rounding.RoundQuote(parts.ToArray(), trees, 0);
        }

        /// <summary>
        /// What levelling lift stations costs with the flatten prices: earth moved (whole m³ rounded up), ground reshaped
        /// (whole m² rounded up), and every tree and rock they clear (each counted once); 0 without levellings.
        /// </summary>
        public long TerrainWorkTaler(IReadOnlyList<StationLevellingPlan> levellings, ICollection<int> lineRocks = null)
        {
            if (levellings == null || levellings.Count == 0)
            {
                return 0;
            }

            var volume = 0.0;
            var area = 0.0;
            var trees = new HashSet<int>();
            var rocks = new HashSet<int>();
            foreach (var l in levellings)
            {
                volume += Math.Max(0.0, l.Volume);
                area += l.ReshapedArea;
                trees.UnionWith(l.Trees);
                foreach (var r in l.Rocks)
                {
                    if (lineRocks == null || !lineRocks.Contains(r))
                    {
                        rocks.Add(r);
                    }
                }
            }

            var cubicMetres = (long)Math.Ceiling(volume - 1e-6);
            var squareMetres = (long)Math.Ceiling(area - 1e-6);
            return cubicMetres * Prices.PerCubicMetreTaler + squareMetres * Prices.PerSquareMetreTaler
                   + trees.Count * Prices.PerTreeTaler + rocks.Count * Prices.PerRockTaler;
        }

        /// <summary>An apartment: the design's build cost and the trees under it.</summary>
        public Quote QuoteApartment(in ApartmentDesign design, in ApartmentPlacementResult placement) =>
            QuoteBuilding(design.Id, placement.Trees?.Length ?? 0);

        /// <summary>Any priced building design and the trees removed under it.</summary>
        public Quote QuoteBuilding(string designId, int trees) =>
            Prices.Rounding.RoundQuote(new[]
            {
                new QuotePart(QuotePartKind.Building, Prices.Building(designId).BuildTaler),
                new QuotePart(QuotePartKind.Clearing, trees * Prices.PerTreeTaler),
            }, trees, 0);

        /// <summary>
        /// A hotel (game-play-hotel-build-tool design D4): the design's build cost times
        /// <see cref="Mogul.Simulation.Accommodation.Hotels.HotelPricing.Factor(in Mogul.Simulation.Accommodation.Hotels.HotelLayout)"/>
        /// (rounded to whole Taler) and the trees removed under it, then the price rounding rule.
        /// </summary>
        public Quote QuoteHotel(in Mogul.Simulation.Accommodation.Hotels.HotelLayout layout, int trees) =>
            Prices.Rounding.RoundQuote(new[]
            {
                new QuotePart(QuotePartKind.Building,
                    (long)Math.Round(Prices.Building(layout.DesignId).BuildTaler * Mogul.Simulation.Accommodation.Hotels.HotelPricing.Factor(layout),
                        MidpointRounding.AwayFromZero)),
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
            return Prices.Rounding.RoundQuote(new[]
            {
                new QuotePart(QuotePartKind.Earthworks, cubicMetres * Prices.PerCubicMetreTaler + squareMetres * Prices.PerSquareMetreTaler),
                new QuotePart(QuotePartKind.Clearing, trees * Prices.PerTreeTaler + rocks * Prices.PerRockTaler),
            }, trees, rocks);
        }

        /// <summary>
        /// A slope (game-play-slope-creator design §6): whole metres of centre line at the slope price, the trees and
        /// rocks it clears, and, only when any ground is smoothed, the earth moved (whole m³ rounded up) and the ground
        /// reshaped (whole m² rounded up).
        /// </summary>
        public Quote QuoteSlope(float lengthM, int trees, int rocks, double reshapedSquareMetres, double earthMovedCubicMetres)
        {
            var metres = (long)Math.Round(lengthM, MidpointRounding.AwayFromZero);
            var parts = new System.Collections.Generic.List<QuotePart>
            {
                new QuotePart(QuotePartKind.Slope, metres * Prices.PerSlopeMetreTaler),
                new QuotePart(QuotePartKind.Clearing, trees * Prices.PerTreeTaler + rocks * Prices.PerRockTaler),
            };
            if (reshapedSquareMetres > 0.0)
            {
                var cubic = (long)Math.Ceiling(Math.Max(0.0, earthMovedCubicMetres) - 1e-6);
                var square = (long)Math.Ceiling(reshapedSquareMetres - 1e-6);
                parts.Add(new QuotePart(QuotePartKind.Earthworks, cubic * Prices.PerCubicMetreTaler + square * Prices.PerSquareMetreTaler));
            }

            return Prices.Rounding.RoundQuote(parts, trees, rocks);
        }

        /// <summary>The square of <paramref name="side"/> plus every point within <paramref name="band"/> of it (m²).</summary>
        public static double ReshapedArea(float side, float band) =>
            (double)side * side + 4.0 * side * band + Math.PI * band * band;
    }
}
