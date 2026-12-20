using System;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>Checking, pricing and adding hotels built with the hotel build tool (game-play-hotel-build-tool design D2).</summary>
    public sealed partial class GameSession
    {
        /// <summary>
        /// Checks a hotel placement (hotel-placement spec) against the terrain, the valley, every built building's footprint
        /// and the standing trees, then the play area and the slopes, module by module, without changing anything (for previews).
        /// </summary>
        public HotelPlacementResult CheckHotel(in HotelLayout layout, float2 position, float yawDegrees)
        {
            if (Field == null)
            {
                throw new InvalidOperationException("This session has no height field to place buildings on.");
            }

            var result = HotelPlacement.Evaluate(Field, Regions, layout, position, yawDegrees, BuildingFootprints(), Trees, _removedTrees);
            if (!result.IsValid)
            {
                return result;
            }

            foreach (var rect in result.Footprint)
            {
                if (!InPlayArea4(rect))
                {
                    return result.WithIssue(HotelPlacementIssue.OutsidePlayArea);
                }
            }

            foreach (var rect in result.Footprint)
            {
                if (OnSlope(rect))
                {
                    return result.WithIssue(HotelPlacementIssue.OnSlope);
                }
            }

            return result;
        }

        /// <summary>The price of a hotel at a checked spot: the design's build cost scaled by its rooms, and the trees under it.</summary>
        public Quote QuoteHotel(in HotelLayout layout, in HotelPlacementResult placement) =>
            Costs.QuoteHotel(layout, placement.Trees?.Length ?? 0);

        /// <summary>The price of a hotel at a spot (checks the spot for its trees).</summary>
        public Quote QuoteHotel(in HotelLayout layout, float2 position, float yawDegrees) =>
            QuoteHotel(layout, CheckHotel(layout, position, yawDegrees));

        /// <summary>Adds a checked and paid hotel, records its build date and value, removes its trees and raises <see cref="HotelBuilt"/>.</summary>
        internal BuiltHotel AddHotel(in HotelLayout layout, float2 position, float yawDegrees, in HotelPlacementResult placement)
        {
            var hotel = Hotels.Add(layout, position, yawDegrees, placement.FloorAltitude);
            RecordBuilt(StructureKind.Hotel, hotel.Id);
            ClearTrees(placement.Trees);
            HotelBuilt?.Invoke(hotel);
            return hotel;
        }
    }
}
