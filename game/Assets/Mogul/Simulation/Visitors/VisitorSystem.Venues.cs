namespace Mogul.Simulation.Visitors
{
    /// <summary>Venue occupancy, visits and income (game-play-food-drink-catalogue-expansion design §3–§6).</summary>
    public sealed partial class VisitorSystem
    {
        /// <summary>The guests inside venue <paramref name="venueId"/> now (counted from the visitors, so it needs no saving).</summary>
        public int VenueGuests(int venueId)
        {
            var n = 0;
            foreach (var v in Registry.All)
            {
                if (v.State == VisitorState.InVenue && v.VenueId == venueId)
                {
                    n++;
                }
            }

            return n;
        }
    }
}
