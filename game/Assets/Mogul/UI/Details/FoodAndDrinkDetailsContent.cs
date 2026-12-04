using System;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// A restaurant's, bar's or dancing's details (structure-details spec "Food and drink facts"): the common facts and
    /// its number of seats (indoor plus terrace).
    /// </summary>
    public sealed class FoodAndDrinkDetailsContent : IDetailsContent
    {
        private readonly Func<GameSession> _session;

        public FoodAndDrinkDetailsContent(Func<GameSession> session, int venueId)
        {
            _session = session;
            VenueId = venueId;
            Root = new VisualElement { name = "venue-details" };
            Facts = new StructureFactsBlock(Root, new StructureRef(StructureKind.Venue, venueId));
            SeatsLabel = DetailsRows.Row(Root, "Seats", "venue-seats");
        }

        public int VenueId { get; }

        public VisualElement Root { get; }

        public StructureFactsBlock Facts { get; }

        public Label SeatsLabel { get; }

        private BuiltVenue Venue => _session()?.Venues.Find(VenueId);

        public string Title => Venue?.Design.Name ?? "Food and drink";

        public bool IsValid => Venue != null;

        public void Refresh()
        {
            var venue = Venue;
            if (venue == null)
            {
                return;
            }

            Facts.Refresh(_session());
            SeatsLabel.text = venue.Seats.ToString();
        }
    }
}
