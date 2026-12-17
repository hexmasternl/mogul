namespace Mogul.Simulation.Grooming
{
    /// <summary>
    /// What last night's grooming run did with a slope (slope-grooming "Night grooming result per slope",
    /// game-play-grooming-order design D4).
    /// </summary>
    public enum GroomingNightResult
    {
        /// <summary>Not yet through a night run (a new slope, an older save).</summary>
        None,

        /// <summary>A groomer, or a team, finished it.</summary>
        Groomed,

        /// <summary>Its grooming is switched off.</summary>
        GroomingOff,

        /// <summary>Skipped: no maintenance garage is built.</summary>
        NoGarage,

        /// <summary>Skipped: a black slope and no winch groomer in the fleet.</summary>
        NeedsWinch,

        /// <summary>Skipped while a groomer able to groom it stood parked without a driver.</summary>
        NoDriver,

        /// <summary>Skipped: no groomer, nor team, had time left for it.</summary>
        NoTimeLeft,
    }
}
