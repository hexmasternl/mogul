using System;
using Unity.Mathematics;

namespace Mogul.Simulation.Snow
{
    /// <summary>
    /// Adds up the new snow that has fallen since the start of the game (or the last reset). There is no
    /// melting: when the rate returns to 0 the built-up snow stays as it is.
    /// </summary>
    public sealed class SnowAccumulator
    {
        private readonly ISnowfallSource _source;

        public SnowAccumulator(ISnowfallSource source) =>
            _source = source ?? throw new ArgumentNullException(nameof(source));

        /// <summary>New snow that has fallen, in centimetres.</summary>
        public float NewSnowCm { get; private set; }

        /// <summary>Whether snow is falling right now.</summary>
        public bool IsSnowing => _source.RateCmPerHour > 0f;

        /// <summary>Adds the snow that falls at the source's current rate over <paramref name="gameHours"/>.</summary>
        public void Advance(float gameHours)
        {
            if (gameHours <= 0f)
            {
                return;
            }

            NewSnowCm += math.max(0f, _source.RateCmPerHour) * gameHours;
        }

        /// <summary>Back to the standing cover a game starts with.</summary>
        public void Reset() => NewSnowCm = 0f;

        /// <summary>Puts back the new snow a saved game had (game-save-game).</summary>
        public void Restore(float newSnowCm) => NewSnowCm = math.max(0f, newSnowCm);
    }
}
