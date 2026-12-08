namespace Mogul.Simulation.Terrain
{
    /// <summary>
    /// The base map's fixed dimensions and altitude reference. World Y is metres above the valley
    /// floor, so <c>altitude = Y + ValleyFloor</c>. Nothing else hard-codes these numbers.
    /// </summary>
    public static class MapAltitude
    {
        /// <summary>Altitude of the valley floor (m above sea level), the reference level.</summary>
        public const float ValleyFloor = 1200f;

        /// <summary>Highest altitude a tree may stand at: 1,000 m above the valley floor.</summary>
        public const float Treeline = 2200f;

        /// <summary>Altitude of the summit: 1,600 m above the valley floor.</summary>
        public const float Summit = 2800f;

        /// <summary>
        /// Lowest altitude of the summit band (summit-stations): a lift whose top station exit stands at or above it is a
        /// summit lift. The top of the upper mountain band, 200 m below the summit.
        /// </summary>
        public const float SummitBand = 2600f;

        /// <summary>Width and depth of the base map (m).</summary>
        public const float MapSize = 4096f;

        /// <summary>Length of the fall-line stretch that steepness is measured over (m).</summary>
        public const float SteepnessBaseline = 30f;

        /// <summary>Lowest and highest altitude the stored height field can hold.</summary>
        public const float StoredMin = 1150f;
        public const float StoredMax = 2850f;

        public static float FromWorldY(float worldY) => worldY + ValleyFloor;

        public static float ToWorldY(float altitude) => altitude - ValleyFloor;
    }
}
