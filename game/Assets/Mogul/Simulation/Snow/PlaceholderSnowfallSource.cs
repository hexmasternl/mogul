using Unity.Mathematics;

namespace Mogul.Simulation.Snow
{
    /// <summary>Stands in for the weather service. Not snowing at the start; the Debug controls set the rate.</summary>
    public sealed class PlaceholderSnowfallSource : ISnowfallSource
    {
        private float _rate;

        public float RateCmPerHour
        {
            get => _rate;
            set => _rate = math.max(0f, value);
        }
    }
}
