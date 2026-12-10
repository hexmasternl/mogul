using System;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>Guest amenities in the game: pass offices, locker rooms and toilet blocks (game-play-guest-amenities design §1–2).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The amenities built in this game.</summary>
        public AmenityRegistry Amenities { get; } = new AmenityRegistry();

        /// <summary>Raised after an amenity is added to <see cref="Amenities"/> (after <see cref="TreesCleared"/>).</summary>
        public event Action<BuiltAmenity> AmenityBuilt;

        /// <summary>
        /// Checks an amenity placement with the slope-side retail rules, the shared footprints of every built building, the
        /// play area and the slopes, without changing anything (for previews).
        /// </summary>
        public ServiceBuildingPlacementResult CheckAmenity(in AmenityDesign design, float2 centre, float yawDegrees)
        {
            if (Field == null)
            {
                throw new InvalidOperationException("This session has no height field to place buildings on.");
            }

            var result = AmenityPlacement.Evaluate(Field, Regions, design, centre, yawDegrees, BuildingFootprints(), Trees, _removedTrees);
            if (result.IsValid && !InPlayAreaAll(result.Outline))
            {
                return result.WithIssue(ServicePlacementIssue.OutsidePlayArea);
            }

            return result.IsValid && OnSlope(result.Outline) ? result.WithIssue(ServicePlacementIssue.OnSlope) : result;
        }

        /// <summary>The price of an amenity: its design's build cost and the trees under it.</summary>
        public Quote QuoteAmenity(string designId, in ServiceBuildingPlacementResult placement) =>
            Costs.QuoteBuilding(designId, placement.Trees?.Length ?? 0);

        internal BuiltAmenity AddAmenity(string designId, float2 centre, float yawDegrees, in ServiceBuildingPlacementResult placement)
        {
            var amenity = Amenities.Add(designId, centre, yawDegrees, placement);
            RecordBuilt(StructureKind.Amenity, amenity.Id);
            ClearTrees(placement.Trees);
            AmenityBuilt?.Invoke(amenity);
            return amenity;
        }
    }
}
