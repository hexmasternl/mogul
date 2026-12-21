namespace Mogul.Simulation.Terrain
{
    /// <summary>
    /// The constants every map shares (game-play-map-selection design §1): its size and the steepness baseline. The
    /// altitudes of a map (valley floor, treeline, summit band, summit, stored range) and the world-Y conversion live
    /// in its <see cref="MapProfile"/>, which a game takes from its session.
    /// </summary>
    public static class MapAltitude
    {
        /// <summary>Width and depth of every map (m).</summary>
        public const float MapSize = 4096f;

        /// <summary>Length of the fall-line stretch that steepness is measured over (m).</summary>
        public const float SteepnessBaseline = 30f;
    }
}
