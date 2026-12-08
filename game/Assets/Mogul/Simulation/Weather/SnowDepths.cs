using Unity.Mathematics;

namespace Mogul.Simulation.Weather
{
    /// <summary>
    /// The Top and Valley snow depths (design §4–§5): they start at 114 cm and 64 cm and only grow from fresh snow
    /// until settling and melting exist. Updated once per game hour crossed.
    /// </summary>
    public sealed class SnowDepths
    {
        public const float StartTopCm = 114f;
        public const float StartValleyCm = 64f;

        public float TopCm { get; private set; } = StartTopCm;

        public float ValleyCm { get; private set; } = StartValleyCm;

        /// <summary>Adds one hour's fresh snow at the Top and at the village.</summary>
        public void AddHour(in WeatherSample top, in WeatherSample valley)
        {
            TopCm += math.max(0f, top.SnowCm);
            ValleyCm += math.max(0f, valley.SnowCm);
        }

        public void Restore(float topCm, float valleyCm)
        {
            TopCm = math.max(0f, topCm);
            ValleyCm = math.max(0f, valleyCm);
        }
    }
}
