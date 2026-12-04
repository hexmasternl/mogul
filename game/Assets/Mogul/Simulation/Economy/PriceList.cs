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
            long perTreeTaler, long perRockTaler, long perCubicMetreTaler, long perSquareMetreTaler, long perSlopeMetreTaler = DefaultPrices.PerSlopeMetreTaler)
        {
            _lifts = new Dictionary<string, LiftPrice>(lifts ?? throw new ArgumentNullException(nameof(lifts)), StringComparer.Ordinal);
            _buildings = new Dictionary<string, BuildingPrice>(buildings ?? throw new ArgumentNullException(nameof(buildings)), StringComparer.Ordinal);
            PerTreeTaler = perTreeTaler;
            PerRockTaler = perRockTaler;
            PerCubicMetreTaler = perCubicMetreTaler;
            PerSquareMetreTaler = perSquareMetreTaler;
            PerSlopeMetreTaler = perSlopeMetreTaler;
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
    }
}
