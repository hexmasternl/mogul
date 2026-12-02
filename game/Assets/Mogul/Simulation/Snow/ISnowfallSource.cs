namespace Mogul.Simulation.Snow
{
    /// <summary>
    /// The single snowfall input: centimetres of new snow per game hour, 0 when it is not snowing.
    /// The weather service will implement this later; until then <see cref="PlaceholderSnowfallSource"/> does.
    /// </summary>
    public interface ISnowfallSource
    {
        float RateCmPerHour { get; }
    }
}
