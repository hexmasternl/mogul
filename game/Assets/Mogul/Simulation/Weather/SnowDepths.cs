using Unity.Mathematics;

namespace Mogul.Simulation.Weather
{
    /// <summary>
    /// The Top and Valley snow depths (game-play-weather design §4–§5, game-ui-hud-updates design §2): they start at
    /// 114 cm and 64 cm and are stepped once per game hour crossed. Each step adds the hour's fresh snow at each height,
    /// then melts it when the air there is above 0 °C (melt rate × air temperature) or, on a dry hour at or below 0 °C,
    /// settles it by a fraction of the depth; a depth never goes below 0 cm. Rain neither adds nor removes snow beyond
    /// the melt of its warm air. The rates come from the balance file (<c>Economy.SnowBalance</c>).
    /// </summary>
    public sealed class SnowDepths
    {
        public const float StartTopCm = 114f;
        public const float StartValleyCm = 64f;

        public float TopCm { get; private set; } = StartTopCm;

        public float ValleyCm { get; private set; } = StartValleyCm;

        /// <summary>
        /// Steps one game hour at the Top and in the valley: fresh snow, then melt above 0 °C or settling on a dry
        /// cold hour, clamped at 0.
        /// </summary>
        /// <param name="meltCmPerDegreeHour">Depth lost per °C above 0 per hour.</param>
        /// <param name="settleFractionPerHour">Share of the depth lost per dry hour at or below 0 °C.</param>
        public void StepHour(in WeatherSample top, in WeatherSample valley, double meltCmPerDegreeHour, double settleFractionPerHour)
        {
            TopCm = Step(TopCm, top, meltCmPerDegreeHour, settleFractionPerHour);
            ValleyCm = Step(ValleyCm, valley, meltCmPerDegreeHour, settleFractionPerHour);
        }

        /// <summary>One height's depth after one hour of <paramref name="sample"/>'s weather.</summary>
        public static float Step(float depthCm, in WeatherSample sample, double meltCmPerDegreeHour, double settleFractionPerHour)
        {
            var fresh = math.max(0f, sample.SnowCm);
            double depth = depthCm + fresh;
            if (sample.AirC > 0f)
            {
                depth -= meltCmPerDegreeHour * sample.AirC;
            }
            else if (fresh <= 0f)
            {
                depth -= settleFractionPerHour * depth;
            }

            return (float)System.Math.Max(0.0, depth);
        }

        public void Restore(float topCm, float valleyCm)
        {
            TopCm = math.max(0f, topCm);
            ValleyCm = math.max(0f, valleyCm);
        }
    }
}
