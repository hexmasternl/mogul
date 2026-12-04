using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>The visitor simulation of a game (game-play-visitor-spawning).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The visitor numbers (code defaults; the runner maps VisitorSettings.asset onto it).</summary>
        public VisitorTuning VisitorTuning { get; set; } = VisitorTuning.CreateDefault();

        /// <summary>The parking lots day visitors arrive at (design §7).</summary>
        public ParkingLotRegistry ParkingLots { get; } = new ParkingLotRegistry();

        public event Action<BuiltParkingLot> ParkingLotBuilt;

        /// <summary>
        /// Checks a parking lot placement: the service-building check with the lot's 5° limit and no relief limit,
        /// then lift stations and slopes.
        /// </summary>
        public ServiceBuildingPlacementResult CheckParkingLot(float2 centre, float yawDegrees)
        {
            if (Field == null)
            {
                throw new InvalidOperationException("This session has no height field to place buildings on.");
            }

            var result = ServiceBuildingPlacement.Evaluate(Field, Regions, ParkingLotDesign.Design, centre, yawDegrees, BuildingFootprints(), Trees,
                _removedTrees, ParkingLotDesign.MaxSteepnessDegrees, float.MaxValue);
            if (!result.IsValid)
            {
                return result;
            }

            var footprint = new BuildingFootprint(centre, yawDegrees, ParkingLotDesign.FootprintM);
            foreach (var rect in Lifts.Occupied)
            {
                var yaw = math.degrees(math.atan2(rect.AxisZ.x, rect.AxisZ.y));
                if (footprint.Overlaps(new BuildingFootprint(rect.Centre, yaw, new float2(rect.HalfWidth * 2f, rect.HalfLength * 2f))))
                {
                    return result.WithIssue(ServicePlacementIssue.SpaceTaken);
                }
            }

            return OnSlope(result.Outline) ? result.WithIssue(ServicePlacementIssue.OnSlope) : result;
        }

        public Quote QuoteParkingLot(in ServiceBuildingPlacementResult placement) =>
            Costs.QuoteBuilding(ParkingLotDesign.Id, placement.Trees?.Length ?? 0);

        internal Affordability ChargeParkingLot(Quote fresh, Quote shown) => ChargeBuild(fresh, shown);

        internal BuiltParkingLot AddParkingLot(float2 centre, float yawDegrees, in ServiceBuildingPlacementResult placement)
        {
            var lot = ParkingLots.Add(centre, yawDegrees);
            ClearTrees(placement.Trees ?? Array.Empty<int>());
            ParkingLotBuilt?.Invoke(lot);
            return lot;
        }
    }
}
