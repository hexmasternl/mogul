namespace Mogul.Simulation.Grooming
{
    /// <summary>
    /// The grooming state of one built slope (game-play-piste-grooming design §1): its build day, the grooming switch
    /// and the night it was last groomed. Days are local calendar days since 1 November 2026 (<c>GameCalendar.DayIndexAt</c>);
    /// the mogul level and current colour are derived from them, never stored.
    /// </summary>
    public sealed class SlopeGrooming
    {
        public SlopeGrooming(int slopeId, long? builtOnDay, long lastGroomedDay, bool groomingOn = true)
        {
            SlopeId = slopeId;
            BuiltOnDay = builtOnDay;
            LastGroomedDay = lastGroomedDay;
            GroomingOn = groomingOn;
        }

        public int SlopeId { get; }

        /// <summary>The day the slope was built; null when unknown (older saves).</summary>
        public long? BuiltOnDay { get; }

        /// <summary>Whether the slope is groomed in the night runs (on when built).</summary>
        public bool GroomingOn { get; set; }

        /// <summary>The night (date at 19:00) the slope was last groomed; its build day until then.</summary>
        public long LastGroomedDay { get; set; }

        /// <summary>Whether a groomer has groomed it since it was built (the panel shows "Never" otherwise).</summary>
        public bool EverGroomed { get; set; }

        /// <summary>Game seconds at which its last grooming ended (for the corduroy look); null when never groomed.</summary>
        public long? GroomedAtSeconds { get; set; }

        /// <summary>
        /// Set when the slope was skipped on a night while a groomer able to groom it stood parked without a driver;
        /// cleared when it is groomed (game-play-mechanic-pool design §3).
        /// </summary>
        public bool MissedForLackOfDriver { get; set; }
    }
}
