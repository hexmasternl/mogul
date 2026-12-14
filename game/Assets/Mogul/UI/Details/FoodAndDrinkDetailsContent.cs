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
    /// game-play-food-drink-catalogue-expansion 8.1 adds the opening hours, the status now, the guests today and, for a
    /// slopeside venue, its party hours and "Party closed: no slope to the valley" while it has no slope to the valley.
    /// Every row updates on <see cref="Refresh"/>.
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
            HoursLabel = DetailsRows.Row(Root, "Hours", "venue-hours");
            PartyHoursLabel = DetailsRows.Row(Root, "Party", "venue-party-hours");
            StatusLabel = DetailsRows.Row(Root, "Status", "venue-status");
            GuestsTodayLabel = DetailsRows.Row(Root, "Guests today", "venue-guests-today");
            SeatsLabel = DetailsRows.Row(Root, "Seats", "venue-seats");
            PartyClosedMark = DetailsRows.Mark(Root, PartyClosedText, "venue-party-closed");
            SummitViewMark = DetailsRows.Mark(Root, SummitViewText, "venue-summit-view");
        }

        public int VenueId { get; }

        public VisualElement Root { get; }

        public StructureFactsBlock Facts { get; }

        public Label SeatsLabel { get; }

        public Label HoursLabel { get; }

        /// <summary>"16:00–19:00" for a slopeside venue; its row is hidden for the others.</summary>
        public Label PartyHoursLabel { get; }

        public Label StatusLabel { get; }

        public Label GuestsTodayLabel { get; }

        public const string PartyClosedText = "Party closed: no slope to the valley";

        public VisualElement PartyClosedMark { get; }

        public bool ShowsPartyClosed => DetailsRows.IsMarkShown(PartyClosedMark);

        /// <summary>"16:30–21:00" style opening hours of <paramref name="design"/>, with the lifts opening at <paramref name="liftOpening"/>.</summary>
        public static string HoursText(in VenueDesign design, double liftOpening) =>
            $"{Clock(VenueHours.Opens(design, liftOpening))}–{Clock(design.PlacementClass == VenuePlacementClass.Slopeside ? VenueHours.MountainCloses : VenueHours.Closes(design))}";

        public static string PartyHoursText => $"{Clock(VenueHours.PartyOpens)}–{Clock(VenueHours.PartyCloses)}";

        /// <summary>The player-facing status: Open, Full, Party, Party closed or "Closed · opens 16:30".</summary>
        public static string StatusText(in VenueState state)
        {
            switch (state.Status)
            {
                case VenueStatus.Open: return "Open";
                case VenueStatus.Full: return "Full";
                case VenueStatus.Party: return "Party";
                case VenueStatus.PartyClosed: return "Party closed";
                default: return double.IsNaN(state.NextOpeningHour) ? "Closed" : $"Closed · opens {Clock(state.NextOpeningHour)}";
            }
        }

        /// <summary>An hour of day as "16:30".</summary>
        public static string Clock(double hour)
        {
            var minutes = (int)System.Math.Round(hour * 60.0) % (24 * 60);
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }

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

            var session = _session();
            Facts.Refresh(session);
            var design = venue.Design;
            var slopeside = design.PlacementClass == VenuePlacementClass.Slopeside;
            HoursLabel.text = HoursText(design, GameSession.LiftOpeningHour);
            PartyHoursLabel.text = PartyHoursText;
            PartyHoursLabel.parent.style.display = slopeside ? DisplayStyle.Flex : DisplayStyle.None;
            StatusLabel.text = StatusText(session.VenueStateOf(venue));
            var structure = new StructureRef(StructureKind.Venue, VenueId);
            GuestsTodayLabel.text = (session.Visitors.Income.GuestsByVenueToday.TryGetValue(structure, out var guests) ? guests : 0).ToString();
            DetailsRows.ShowMark(PartyClosedMark, slopeside && !session.PartySlopes.IsConnected(venue));
            SeatsLabel.text = venue.Seats.ToString();
            DetailsRows.ShowMark(SummitViewMark, _session().HasSummitView(VenueId));
        }
    }
}
