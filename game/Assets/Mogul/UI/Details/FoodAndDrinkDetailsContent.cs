using System;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// A restaurant's, bar's or dancing's details (structure-details spec "Food and drink facts"): the common facts and
    /// its number of seats (indoor plus terrace), and "Summit view" for a Panorama restaurant near a summit station.
    /// </summary>
    public sealed class FoodAndDrinkDetailsContent : IDetailsContent
    {
        private readonly Func<GameSession> _session;

        /// <summary>The Demolish and Move buttons and the demolition confirmation (game-play-demolish-move-structures 7.2, 7.3).</summary>
        public StructureActionsBlock Actions { get; }

        public FoodAndDrinkDetailsContent(Func<GameSession> session, int venueId)
        {
            _session = session;
            VenueId = venueId;
            Root = new VisualElement { name = "venue-details" };
            Actions = new StructureActionsBlock(Root, session, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Venue, venueId), true);
            Facts = new StructureFactsBlock(Root, new StructureRef(StructureKind.Venue, venueId));
            SeatsLabel = DetailsRows.Row(Root, "Seats", "venue-seats");
            SummitViewMark = DetailsRows.Mark(Root, SummitViewText, "venue-summit-view");
        }

        public int VenueId { get; }

        public VisualElement Root { get; }

        public StructureFactsBlock Facts { get; }

        public Label SeatsLabel { get; }

        public const string SummitViewText = "Summit view";

        /// <summary>The "Summit view" row (icon and text) of a Panorama restaurant near a summit station (summit-stations).</summary>
        public VisualElement SummitViewMark { get; }

        public bool ShowsSummitView => DetailsRows.IsMarkShown(SummitViewMark);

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
            DetailsRows.ShowMark(SummitViewMark, _session().HasSummitView(VenueId));
        }
    }
}
