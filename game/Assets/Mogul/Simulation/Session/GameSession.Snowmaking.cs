using Mogul.Simulation.Snowmaking;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Snowmaking in the session (game-play-snowmaking): the temperature it reads.
    /// </summary>
    public sealed partial class GameSession
    {
        [Mogul.Simulation.Saving.NotSaved("Reads the saved weather seed; a Debug override is development-only and never saved.")]
        private ITemperatureSource _temperature;

        /// <summary>
        /// The temperature snowmaking reads (design §3): the weather service unless replaced (tests set a
        /// <see cref="PlaceholderTemperatureSource"/>).
        /// </summary>
        public ITemperatureSource Temperature
        {
            get => _temperature ??= new WeatherTemperatureSource(() => Weather);
            set => _temperature = value ?? new WeatherTemperatureSource(() => Weather);
        }
    }
}
