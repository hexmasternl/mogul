using System;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>Chalets, guesthouses and hostels in the game (game-play-chalets-guesthouses-hostels design §1–2).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The lodging buildings built in this game.</summary>
        public LodgingRegistry Lodging { get; } = new LodgingRegistry();

        /// <summary>Raised after a lodging building is added to <see cref="Lodging"/> (after <see cref="TreesCleared"/>).</summary>
        public event Action<BuiltLodging> LodgingBuilt;

        /// <summary>
        /// Checks a lodging placement (lodging-placement spec) against the terrain, the valley, every built building's
        /// footprint and the standing trees, then the play area and the slopes, without changing anything (for previews).
        /// </summary>
        public ApartmentPlacementResult CheckLodging(in LodgingDesign design, float2 centre, float yawDegrees)
        {
            if (Field == null)
            {
                throw new InvalidOperationException("This session has no height field to place buildings on.");
            }

            var result = LodgingPlacement.Evaluate(Field, Regions, design, centre, yawDegrees, BuildingFootprints(), Trees, _removedTrees);
            var footprint = new BuildingFootprint(centre, yawDegrees, design.FootprintM);
            if (result.IsValid && !InPlayArea4(footprint))
            {
                return result.WithIssue(PlacementIssue.OutsidePlayArea);
            }

            return result.IsValid && OnSlope(footprint) ? result.WithIssue(PlacementIssue.OnSlope) : result;
        }

        /// <summary>The price of a lodging building: its design's build cost and the trees under it.</summary>
        public Quote QuoteLodging(in LodgingDesign design, in ApartmentPlacementResult placement) =>
            Costs.QuoteBuilding(design.Id, placement.Trees?.Length ?? 0);

        /// <summary>The placement check of any accommodation design the build tool offers (apartment or lodging rules).</summary>
        public ApartmentPlacementResult CheckAccommodation(in Mogul.Simulation.Accommodation.AccommodationDesign design, float2 centre,
            float yawDegrees) =>
            design.IsApartment ? CheckApartment(design.Apartment, centre, yawDegrees) : CheckLodging(design.Lodging, centre, yawDegrees);

        /// <summary>The price of any accommodation design at a checked spot: build cost and trees.</summary>
        public Quote QuoteAccommodation(in Mogul.Simulation.Accommodation.AccommodationDesign design, in ApartmentPlacementResult placement) =>
            Costs.QuoteBuilding(design.Id, placement.Trees?.Length ?? 0);

        internal BuiltLodging AddLodging(string designId, float2 centre, float yawDegrees, in ApartmentPlacementResult placement)
        {
            var lodging = Lodging.Add(designId, centre, yawDegrees, placement);
            RecordBuilt(StructureKind.Lodging, lodging.Id);
            ClearTrees(placement.Trees);
            LodgingBuilt?.Invoke(lodging);
            return lodging;
        }

        /// <summary>Tells the views about a lodging building restored from a save (no build date, no trees cleared).</summary>
        internal void RaiseLodgingBuilt(BuiltLodging lodging) => LodgingBuilt?.Invoke(lodging);

        /// <summary>What the built lodging costs per game hour: price-list running cost plus enabled options.</summary>
        private double LodgingRunningCostPerHourTaler(PriceList prices)
        {
            double sum = 0;
            var all = Lodging.All;
            for (var i = 0; i < all.Count; i++)
            {
                if (prices.TryGetBuilding(all[i].DesignId, out var p))
                {
                    sum += p.RunningPerHourTaler;
                }

                sum += AccommodationOptions.RunningCostPerHourTaler(new StructureRef(StructureKind.Lodging, all[i].Id));
            }

            return sum;
        }
    }
}
