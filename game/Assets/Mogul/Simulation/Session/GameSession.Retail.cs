using System;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>Retail buildings in the game: ski rentals and sports shops (game-play-ski-rental-and-shop design §1–2).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The retail buildings built in this game.</summary>
        public RetailRegistry Retail { get; } = new RetailRegistry();

        /// <summary>Raised after a retail building is added to <see cref="Retail"/> (after <see cref="TreesCleared"/>).</summary>
        public event Action<BuiltRetail> RetailBuilt;

        /// <summary>
        /// Checks a retail placement with the service building rules (map, region, flatness, floor, trees), the shared
        /// footprints of every built building, the play area and the slopes, without changing anything (for previews).
        /// </summary>
        public ServiceBuildingPlacementResult CheckRetail(in RetailDesign design, float2 centre, float yawDegrees)
        {
            if (Field == null)
            {
                throw new InvalidOperationException("This session has no height field to place buildings on.");
            }

            var result = ServiceBuildingPlacement.Evaluate(Field, Regions, design.FootprintM, design.ValleyOnly, centre, yawDegrees,
                BuildingFootprints(), Trees, _removedTrees);
            if (result.IsValid && !InPlayAreaAll(result.Outline))
            {
                return result.WithIssue(ServicePlacementIssue.OutsidePlayArea);
            }

            return result.IsValid && OnSlope(result.Outline) ? result.WithIssue(ServicePlacementIssue.OnSlope) : result;
        }

        /// <summary>The price of a retail building: its design's build cost and the trees under it.</summary>
        public Quote QuoteRetail(string designId, in ServiceBuildingPlacementResult placement) =>
            Costs.QuoteBuilding(designId, placement.Trees?.Length ?? 0);

        internal BuiltRetail AddRetail(string designId, float2 centre, float yawDegrees, in ServiceBuildingPlacementResult placement)
        {
            var building = Retail.Add(designId, centre, yawDegrees, placement);
            RecordBuilt(StructureKind.Retail, building.Id);
            ClearTrees(placement.Trees);
            RetailBuilt?.Invoke(building);
            return building;
        }

        /// <summary>What the built retail buildings cost per game hour at their price-list running cost.</summary>
        private double RetailRunningCostPerHourTaler(PriceList prices)
        {
            double sum = 0;
            var all = Retail.All;
            for (var i = 0; i < all.Count; i++)
            {
                if (prices.TryGetBuilding(all[i].DesignId, out var p))
                {
                    sum += p.RunningPerHourTaler;
                }
            }

            return sum;
        }
    }
}
