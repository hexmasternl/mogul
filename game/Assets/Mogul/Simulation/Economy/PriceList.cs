using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Economy
{
    /// <summary>A lift type's prices (game-play-economy design §2): build = 2 × station + metres × per metre.</summary>
    public readonly struct LiftPrice
    {
        public LiftPrice(long stationTaler, long perMetreTaler, long runningPerHourTaler)
        {
            StationTaler = stationTaler;
            PerMetreTaler = perMetreTaler;
            RunningPerHourTaler = runningPerHourTaler;
        }

        /// <summary>Price of one station (every lift has two).</summary>
        public long StationTaler { get; }

        /// <summary>Price per whole metre of line between the station centres.</summary>
        public long PerMetreTaler { get; }

        /// <summary>Running cost per game hour while the lift runs.</summary>
        public long RunningPerHourTaler { get; }
    }

    /// <summary>A building design's prices (design §2): a fixed build cost and a running cost per game hour.</summary>
    public readonly struct BuildingPrice
    {
        public BuildingPrice(long buildTaler, long runningPerHourTaler)
        {
            BuildTaler = buildTaler;
            RunningPerHourTaler = runningPerHourTaler;
        }

        public long BuildTaler { get; }

        /// <summary>Running cost per game hour for as long as the building stands.</summary>
        public long RunningPerHourTaler { get; }
    }

    /// <summary>
    /// The one price list for everything buildable (build-costs spec, design §1): lift types and building designs
    /// keyed by their stable catalogue ids, plus the clearing and terrain unit prices. Plain data; the game uses
    /// <see cref="DefaultPrices.List"/>.
    /// </summary>
    public sealed class PriceList
    {
        private readonly Dictionary<string, LiftPrice> _lifts;
        private readonly Dictionary<string, BuildingPrice> _buildings;

        public PriceList(IDictionary<string, LiftPrice> lifts, IDictionary<string, BuildingPrice> buildings,
            long perTreeTaler, long perRockTaler, long perCubicMetreTaler, long perSquareMetreTaler, long? perSlopeMetreTaler = null,
            PriceRounding rounding = null)
        {
            _lifts = new Dictionary<string, LiftPrice>(lifts ?? throw new ArgumentNullException(nameof(lifts)), StringComparer.Ordinal);
            _buildings = new Dictionary<string, BuildingPrice>(buildings ?? throw new ArgumentNullException(nameof(buildings)), StringComparer.Ordinal);
            PerTreeTaler = perTreeTaler;
            PerRockTaler = perRockTaler;
            PerCubicMetreTaler = perCubicMetreTaler;
            PerSquareMetreTaler = perSquareMetreTaler;
            PerSlopeMetreTaler = perSlopeMetreTaler ?? BalanceCatalogue.Shipped.Terrain.PerSlopeMetreTaler;
            Rounding = rounding ?? BalanceCatalogue.Shipped.Rounding;
        }

        /// <summary>Road, parking, bus stop and bus prices (game-play-parking-roads-shuttle).</summary>
        public InfrastructurePrices Infrastructure { get; set; } = InfrastructurePrices.Default;

        private ParkingBalance _parking;

        /// <summary>Parking lot type prices and the parking fee (game-play-parking-lot-upgrade; the shipped values when unset).</summary>
        public ParkingBalance Parking
        {
            get => _parking ?? BalanceCatalogue.Shipped.Parking;
            set => _parking = value;
        }

        private IReadOnlyDictionary<string, long> _venueSpend;

        /// <summary>
        /// The spend per visit of each food and drink design (game-play-food-drink-catalogue-expansion design §2); the
        /// shipped values when unset.
        /// </summary>
        public IReadOnlyDictionary<string, long> VenueSpend
        {
            get => _venueSpend ?? BalanceCatalogue.Shipped.VenueSpendPerVisitTaler;
            set => _venueSpend = value;
        }

        /// <summary>What a guest pays for one visit to a venue of this design; 0 for an unknown design.</summary>
        public long VenueSpendPerVisit(string designId) =>
            designId != null && VenueSpend.TryGetValue(designId, out var taler) ? taler : 0L;

        /// <summary>The rounding rule every quote from this list is rounded by (price-rounding).</summary>
        public PriceRounding Rounding { get; }

        /// <summary>
        /// The game's construction prices multiplier (game-play-new-game-setup design §2, game-difficulty "Construction
        /// prices"): every build price from this list is multiplied by it before rounding. 1 (Normal) changes nothing.
        /// Running costs are not multiplied.
        /// </summary>
        public double ConstructionFactor { get; private set; } = 1.0;

        /// <summary>
        /// The one build-price function (design §2): <paramref name="rawTaler"/> times <see cref="ConstructionFactor"/>,
        /// rounded half away from zero to whole Taler; exactly <paramref name="rawTaler"/> at 1.
        /// </summary>
        public long Construction(long rawTaler) =>
            ConstructionFactor == 1.0 ? rawTaler : (long)Math.Round(rawTaler * ConstructionFactor, MidpointRounding.AwayFromZero);

        /// <summary>
        /// A build quote from raw parts: each part through <see cref="Construction"/>, then the price rounding rule. Every
        /// preview, card and booking of a build prices through here, so they agree.
        /// </summary>
        public Quote QuoteBuild(IReadOnlyList<QuotePart> rawParts, int trees, int rocks)
        {
            if (rawParts == null)
            {
                throw new ArgumentNullException(nameof(rawParts));
            }

            if (ConstructionFactor == 1.0)
            {
                return Rounding.RoundQuote(rawParts, trees, rocks);
            }

            var parts = new QuotePart[rawParts.Count];
            for (var i = 0; i < parts.Length; i++)
            {
                parts[i] = new QuotePart(rawParts[i].Kind, Construction(rawParts[i].RawTaler));
            }

            return Rounding.RoundQuote(parts, trees, rocks);
        }

        /// <summary>
        /// This list with construction prices multiplied by <paramref name="factor"/> (the same entries, running costs and
        /// spend); this list itself when the factor is already the one it has.
        /// </summary>
        public PriceList WithConstructionFactor(double factor)
        {
            if (!(factor > 0.0) || double.IsInfinity(factor))
            {
                throw new ArgumentOutOfRangeException(nameof(factor), factor, "The construction factor must be above 0.");
            }

            if (factor == ConstructionFactor)
            {
                return this;
            }

            return new PriceList(_lifts, _buildings, PerTreeTaler, PerRockTaler, PerCubicMetreTaler, PerSquareMetreTaler, PerSlopeMetreTaler, Rounding)
            {
                Infrastructure = Infrastructure,
                _parking = _parking,
                _venueSpend = _venueSpend,
                ConstructionFactor = factor,
            };
        }

        /// <summary>Price per whole metre of slope for preparation and markers (game-play-slope-creator design §6).</summary>
        public long PerSlopeMetreTaler { get; }

        /// <summary>Price per tree removed.</summary>
        public long PerTreeTaler { get; }

        /// <summary>Price per boulder or rock outcrop removed.</summary>
        public long PerRockTaler { get; }

        /// <summary>Price per m³ of earth moved (cut plus fill).</summary>
        public long PerCubicMetreTaler { get; }

        /// <summary>Price per m² of ground reshaped (square and blend band).</summary>
        public long PerSquareMetreTaler { get; }

        public IReadOnlyDictionary<string, LiftPrice> Lifts => _lifts;

        public IReadOnlyDictionary<string, BuildingPrice> Buildings => _buildings;

        public bool TryGetLift(string typeId, out LiftPrice price)
        {
            if (typeId != null && _lifts.TryGetValue(typeId, out price))
            {
                return true;
            }

            price = default;
            return false;
        }

        public bool TryGetBuilding(string designId, out BuildingPrice price)
        {
            if (designId != null && _buildings.TryGetValue(designId, out price))
            {
                return true;
            }

            price = default;
            return false;
        }

        public LiftPrice Lift(string typeId) =>
            TryGetLift(typeId, out var price) ? price : throw new KeyNotFoundException($"No price list entry for lift type '{typeId}'.");

        public BuildingPrice Building(string designId) =>
            TryGetBuilding(designId, out var price) ? price : throw new KeyNotFoundException($"No price list entry for building '{designId}'.");

        /// <summary>The share of an old lift's line price credited when it is replaced (lift-replacement "Replacement price").</summary>
        public const double SalvageShare = 0.2;

        /// <summary>A line length in whole metres, as every lift price counts it (build-costs "Lift price follows its length").</summary>
        public static long WholeMetres(float lengthM) => (long)System.Math.Round(lengthM, System.MidpointRounding.AwayFromZero);

        /// <summary>
        /// A lift's line price without trees (game-play-lift-upgrades design §5): the type's station price times its
        /// stations plus its price per metre times the line length in whole metres; the build price adds the trees.
        /// </summary>
        public long LinePrice(string typeId, int stations, float lengthM)
        {
            var price = Lift(typeId);
            return Construction(stations * price.StationTaler + WholeMetres(lengthM) * price.PerMetreTaler); // × the construction factor (design §2)
        }

        /// <summary>An upgrade's price: its share times the lift's line price, rounded to whole Tl (lift-upgrades "Upgrade price").</summary>
        public static long UpgradePrice(double share, long linePrice) =>
            (long)System.Math.Round(share * linePrice, System.MidpointRounding.AwayFromZero);

        /// <summary>
        /// A replacement's price: the new type's line price minus a salvage credit of 20 % of the old lift's line price,
        /// never below zero (lift-replacement "Replacement price").
        /// </summary>
        public static long ReplacementPrice(long newLinePrice, long oldLinePrice) =>
            System.Math.Max(0L, newLinePrice - (long)System.Math.Round(SalvageShare * oldLinePrice, System.MidpointRounding.AwayFromZero));
    }
}
