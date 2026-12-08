namespace Mogul.Simulation.Snow
{
    /// <summary>
    /// What the development snow controls (design §14) may do to the snowfall in the running game. The snow
    /// presenter implements it and registers itself in <see cref="SnowControls.Current"/>, so the UI layer can
    /// drive it without referencing the presentation layer.
    /// </summary>
    public interface ISnowControls
    {
        float RateCmPerHour { get; }

        float NewSnowCm { get; }

        /// <summary>Starts (rate &gt; 0) or stops (0) the snowfall; snow already on the ground stays.</summary>
        void SetRate(float centimetresPerHour);

        /// <summary>Back to the standing cover of a new game, and no snowfall.</summary>
        void ResetSnow();

        /// <summary>Ends the Debug override: the weather decides the snowfall again (game-play-weather design §5).</summary>
        void UseWeather()
        {
        }
    }

    /// <summary>The snow controls of the running game, or null outside a game.</summary>
    public static class SnowControls
    {
        public static ISnowControls Current { get; set; }
    }
}
