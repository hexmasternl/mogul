namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// When the resort opened for the season (game-play-resort-opening design §1): the season (by the year of its
    /// November), whether it is open, the local day index it opened on, the first-week guarantee runs still to come and
    /// whether the opening has been announced. Owned by <see cref="VisitorSystem"/> and saved with the visitors.
    /// </summary>
    public sealed class SeasonOpening
    {
        /// <summary>The season this record is about; 0 before the first check.</summary>
        public int SeasonYear;

        public bool Open;

        /// <summary>The local day index (<see cref="VisitorSystem.DayOf"/>) of the opening day; -1 while closed.</summary>
        public long OpeningDay = -1;

        /// <summary>Generation runs left in which the first-week guarantee applies.</summary>
        public int GuaranteeDaysLeft;

        /// <summary>Whether the opening notification has been raised (or is not wanted, for a migrated game).</summary>
        public bool Announced = true;

        public SeasonOpening Clone() => (SeasonOpening)MemberwiseClone();
    }
}
