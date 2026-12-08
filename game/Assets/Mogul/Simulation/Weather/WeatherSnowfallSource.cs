using System;
using Mogul.Simulation.Snow;
using Unity.Mathematics;

namespace Mogul.Simulation.Weather
{
    /// <summary>
    /// The snow cover's single input from the weather (design §5): the village snowfall of the current hour. The
    /// development Debug controls override it with a set rate or a stop until <see cref="UseWeather"/> is called.
    /// </summary>
    public sealed class WeatherSnowfallSource : ISnowfallSource
    {
        private readonly Func<float> _villageSnowCmPerHour;

        /// <param name="villageSnowCmPerHour">The current hour's fresh snow at the village; 0 without a game.</param>
        public WeatherSnowfallSource(Func<float> villageSnowCmPerHour) =>
            _villageSnowCmPerHour = villageSnowCmPerHour ?? throw new ArgumentNullException(nameof(villageSnowCmPerHour));

        /// <summary>The Debug override's rate, or null while the weather decides.</summary>
        public float? Override { get; private set; }

        public bool IsOverridden => Override.HasValue;

        public float RateCmPerHour => Override ?? math.max(0f, _villageSnowCmPerHour());

        /// <summary>The Debug controls: a set rate (0 stops) wins over the weather.</summary>
        public void SetOverride(float centimetresPerHour) => Override = math.max(0f, centimetresPerHour);

        /// <summary>Back to the weather.</summary>
        public void UseWeather() => Override = null;
    }
}
