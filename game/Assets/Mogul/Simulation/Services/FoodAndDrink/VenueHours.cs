using System;

namespace Mogul.Simulation.Services.FoodAndDrink
{
    /// <summary>What a venue is doing right now (game-play-food-drink-catalogue-expansion design §3).</summary>
    public enum VenueStatus
    {
        Open,

        /// <summary>Open, but every seat is taken.</summary>
        Full,

        /// <summary>Not open now; <see cref="VenueState.NextOpeningHour"/> says when it opens.</summary>
        Closed,

        /// <summary>A connected slopeside venue during its party hours.</summary>
        Party,

        /// <summary>A slopeside venue during party hours without a slope that runs to the valley: no party.</summary>
        PartyClosed,
    }

    /// <summary>A venue's status and, when closed, the hour (0–24, today or tomorrow) it opens next.</summary>
    public readonly struct VenueState : IEquatable<VenueState>
    {
        public VenueState(VenueStatus status, double nextOpeningHour = double.NaN)
        {
            Status = status;
            NextOpeningHour = nextOpeningHour;
        }

        public VenueStatus Status { get; }

        /// <summary>The hour the venue opens next (NaN unless <see cref="Status"/> is Closed).</summary>
        public double NextOpeningHour { get; }

        public bool Equals(VenueState other) => Status == other.Status && NextOpeningHour.Equals(other.NextOpeningHour);

        public override bool Equals(object obj) => obj is VenueState other && Equals(other);

        public override int GetHashCode() => ((int)Status * 397) ^ NextOpeningHour.GetHashCode();

        public override string ToString() => Status == VenueStatus.Closed ? $"Closed (opens {NextOpeningHour:0.##})" : Status.ToString();
    }

    /// <summary>
    /// The opening hours of every venue class as one tunable table (game-play-food-drink-catalogue-expansion design §3):
    /// valley venues 16:30–21:00 (last admission 20:30, visits end by 20:45); mountain and slopeside venues from lift
    /// opening to 16:00 (lunch stop 11:30–14:00); slopeside parties 16:00–19:00 (last stop 18:30, only while connected);
    /// the legacy Après-ski dancing from lift opening to 19:00. Lift opening comes from the caller (the shared lift-hours
    /// source when there is one, otherwise <c>GameSession.LiftHours.OpenHour</c>). The Igloo Bar is open only while the season
    /// runs. Hours are decimal (16.5 = 16:30).
    /// </summary>
    public static class VenueHours
    {
        public static double ValleyOpens = 16.5;
        public static double ValleyCloses = 21.0;
        public static double ValleyLastAdmission = 20.5;
        public static double ValleyVisitsEnd = 20.75;

        public static double MountainCloses = 16.0;
        public static double LunchFrom = 11.5;
        public static double LunchTo = 14.0;

        public static double PartyOpens = 16.0;
        public static double PartyCloses = 19.0;
        public static double PartyLastStop = 18.5;

        public static double LegacyDancingCloses = 19.0;

        /// <summary>The lift opening hour used when the caller has no lift-hours source.</summary>
        public const double DefaultLiftOpening = 8.5;

        /// <summary>The hour the venue opens for the day (a slopeside venue: its day restaurant).</summary>
        public static double Opens(in VenueDesign design, double liftOpening = DefaultLiftOpening) =>
            design.PlacementClass == VenuePlacementClass.Valley && !IsLegacyDancing(design) ? ValleyOpens : liftOpening;

        /// <summary>The hour the venue closes for the day (a slopeside venue: the end of its party).</summary>
        public static double Closes(in VenueDesign design)
        {
            if (IsLegacyDancing(design))
            {
                return LegacyDancingCloses;
            }

            switch (design.PlacementClass)
            {
                case VenuePlacementClass.Valley: return ValleyCloses;
                case VenuePlacementClass.Slopeside: return PartyCloses;
                default: return MountainCloses;
            }
        }

        /// <summary>The last hour a new guest is let in.</summary>
        public static double LastAdmission(in VenueDesign design)
        {
            if (IsLegacyDancing(design))
            {
                return LegacyDancingCloses;
            }

            switch (design.PlacementClass)
            {
                case VenuePlacementClass.Valley: return ValleyLastAdmission;
                case VenuePlacementClass.Slopeside: return PartyLastStop;
                default: return MountainCloses;
            }
        }

        /// <summary>The hour every visit must end by (a valley visit: 20:45; others: closing).</summary>
        public static double VisitsEnd(in VenueDesign design) =>
            design.PlacementClass == VenuePlacementClass.Valley && !IsLegacyDancing(design) ? ValleyVisitsEnd : Closes(design);

        /// <summary>True during the party hours of a slopeside design (connection not checked).</summary>
        public static bool IsPartyTime(in VenueDesign design, double hour) =>
            design.PlacementClass == VenuePlacementClass.Slopeside && hour >= PartyOpens && hour < PartyCloses;

        /// <summary>
        /// True when the venue is open at <paramref name="hour"/>: within its hours, for a slopeside venue after 16:00 only
        /// while <paramref name="connected"/>, and for the Igloo Bar only while <paramref name="seasonOpen"/>.
        /// </summary>
        public static bool IsOpen(in VenueDesign design, double hour, bool connected = true, bool seasonOpen = true,
            double liftOpening = DefaultLiftOpening)
        {
            if (design.Id == VenueCatalogue.IglooBarId && !seasonOpen)
            {
                return false;
            }

            if (design.PlacementClass == VenuePlacementClass.Slopeside)
            {
                return (hour >= liftOpening && hour < MountainCloses) || (connected && IsPartyTime(design, hour));
            }

            return hour >= Opens(design, liftOpening) && hour < Closes(design);
        }

        /// <summary>True when a new guest may come in at <paramref name="hour"/> (open and not past the last admission).</summary>
        public static bool Admits(in VenueDesign design, double hour, bool connected = true, bool seasonOpen = true,
            double liftOpening = DefaultLiftOpening)
        {
            if (!IsOpen(design, hour, connected, seasonOpen, liftOpening))
            {
                return false;
            }

            if (design.PlacementClass == VenuePlacementClass.Slopeside && hour >= PartyOpens)
            {
                return hour < PartyLastStop;
            }

            return hour < LastAdmission(design);
        }

        /// <summary>
        /// The status at <paramref name="hour"/>: Party / Party closed during a slopeside venue's party hours, Full when
        /// open with <paramref name="guests"/> at <paramref name="seats"/> (the design's capacity when negative), Open,
        /// or Closed with the next opening hour.
        /// </summary>
        public static VenueState Status(in VenueDesign design, double hour, int guests, bool connected = true, bool seasonOpen = true,
            double liftOpening = DefaultLiftOpening, int seats = -1)
        {
            var capacity = seats >= 0 ? seats : design.Capacity;
            var iglooShut = design.Id == VenueCatalogue.IglooBarId && !seasonOpen;
            if (!iglooShut && IsPartyTime(design, hour))
            {
                if (!connected)
                {
                    return new VenueState(VenueStatus.PartyClosed);
                }

                return new VenueState(guests >= capacity ? VenueStatus.Full : VenueStatus.Party);
            }

            if (IsOpen(design, hour, connected, seasonOpen, liftOpening))
            {
                return new VenueState(guests >= capacity ? VenueStatus.Full : VenueStatus.Open);
            }

            var opens = Opens(design, liftOpening);
            return new VenueState(VenueStatus.Closed, hour < opens ? opens : opens + 24.0);
        }

        private static bool IsLegacyDancing(in VenueDesign design) => design.Id == VenueCatalogue.LegacyApresSkiDancingId;
    }
}
