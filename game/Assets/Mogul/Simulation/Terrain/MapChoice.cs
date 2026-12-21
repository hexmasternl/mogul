namespace Mogul.Simulation.Terrain
{
    /// <summary>
    /// The map the next new game is played on (game-play-map-selection design §6): the New game screen sets the chosen
    /// catalogue id, the Game scene's map loader takes it before the map loads (an empty choice means the default, the
    /// base map). A continued game ignores it: its map comes from the save's header. A small static hand-off next to
    /// <see cref="Saving.SaveHub.PendingLoad"/>, because the UI cannot see the map catalogue (Presentation).
    /// </summary>
    public static class MapChoice
    {
        /// <summary>The catalogue id of the map the next new game starts on; null for the default map.</summary>
        public static string Pending { get; set; }

        /// <summary>Returns <see cref="Pending"/> and clears it, so the choice is used by one game only.</summary>
        public static string Take()
        {
            var id = Pending;
            Pending = null;
            return id;
        }

        /// <summary>Clears the choice (play mode start, no domain reload).</summary>
        public static void Reset() => Pending = null;
    }
}
