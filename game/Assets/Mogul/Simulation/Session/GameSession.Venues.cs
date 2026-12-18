using System;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Structures;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Building food and drink venues (game-play-food-drink-catalogue-expansion design §6, §8): the full placement check,
    /// the price and adding a placed venue with its rotation, floor height and build date.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>
        /// Checks a venue placement against the terrain, the regions, the built slopes, the play area, the other buildings
        /// and the standing trees, without changing anything (for previews). One reason, in order: outside the map, on a
        /// slope, outside the valley, too steep, too uneven, no slope to the valley nearby, outside the play area, space
        /// taken. The result lists the trees under the full footprint.
        /// </summary>
        public VenuePlacementResult CheckVenue(in VenueDesign design, float2 centre, float yawDegrees)
        {
            if (Field == null)
            {
                throw new InvalidOperationException("This session has no height field to place buildings on.");
            }

            // A session without map regions (tests, tools) counts every place as valley, as before venues were checked on a move.
            var result = VenuePlacement.Evaluate(Field, Regions ?? AllValley.Instance, design, centre, yawDegrees, SlopeNetwork);
            if (result.Issue == VenuePlacementIssue.OutsideMap)
            {
                return result;
            }

            var footprint = new BuildingFootprint(centre, yawDegrees, design.FullFootprint);
            result = result.WithTrees(footprint.TreesInside(Trees, _removedTrees));
            if (!result.IsValid)
            {
                return result;
            }

            if (!InPlayAreaAll(result.Outline))
            {
                return result.WithIssue(VenuePlacementIssue.OutsidePlayArea);
            }

            return footprint.OverlapsAny(BuildingFootprints()) ? result.WithIssue(VenuePlacementIssue.SpaceTaken) : result;
        }

        /// <summary>The price of a venue: its design's build cost and the trees under it.</summary>
        public Quote QuoteVenue(string designId, in VenuePlacementResult placement) =>
            Costs.QuoteBuilding(designId, placement.Trees?.Length ?? 0);

        /// <summary>Adds a checked and paid venue at its spot, records its build date and removes the trees under it.</summary>
        internal BuiltVenue AddVenue(string designId, float2 centre, float yawDegrees, in VenuePlacementResult placement)
        {
            var venue = Venues.Add(designId);
            venue.Position = centre;
            venue.YawDegrees = yawDegrees;
            venue.FloorHeight = placement.FloorAltitude;
            RecordBuilt(StructureKind.Venue, venue.Id);
            ClearTrees(placement.Trees);
            VenueBuilt?.Invoke(venue);
            return venue;
        }

        private sealed class AllValley : Mogul.Simulation.Terrain.Generation.IMapRegions
        {
            public static readonly AllValley Instance = new AllValley();

            public Mogul.Simulation.Terrain.Generation.MapRegion Classify(float x, float z) => Mogul.Simulation.Terrain.Generation.MapRegion.Valley;
        }

        /// <summary>The hour of day (0–24) on the game clock.</summary>
        public double HourOfDay => Mogul.Simulation.Visitors.VisitorSystem.HourOf(Calendar.GameSeconds);

        /// <summary>Whether today is a season day (the Igloo Bar's condition, design §3).</summary>
        public bool IsSeasonToday => Mogul.Simulation.Visitors.VisitorSystem.IsSeasonDay(Mogul.Simulation.Visitors.VisitorSystem.DayOf(Calendar.GameSeconds));

        /// <summary>
        /// The status of <paramref name="venue"/> now (design §3): from the clock, its class, the guests inside and, for a
        /// slopeside venue, whether it has a slope to the valley.
        /// </summary>
        public VenueState VenueStateOf(BuiltVenue venue)
        {
            if (venue == null)
            {
                throw new ArgumentNullException(nameof(venue));
            }

            var design = venue.Design;
            var connected = design.PlacementClass != VenuePlacementClass.Slopeside || PartySlopes.IsConnected(venue);
            return VenueHours.Status(design, HourOfDay, Visitors.VenueGuests(venue.Id), connected, IsSeasonToday, LiftHours.OpenHour);
        }
    }
}
