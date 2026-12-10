using System;

namespace Mogul.Simulation.Session
{
    /// <summary>The five game speeds the player can pick (time-controls spec, game-play-game-speeds).</summary>
    public enum GameSpeed
    {
        Paused = 0,
        Play = 1,
        Fast = 2,
        Faster = 3,
        Fastest = 4,
    }

    /// <summary>
    /// The player's game speed (game-hud-time-controls design §1): the selected <see cref="GameSpeed"/>, its factor
    /// on the game time that passes per real second, and the last running speed for the pause toggle. Plain C#, so
    /// the runner, the HUD and other features read the same source of truth from the session.
    /// </summary>
    public sealed class GameSpeedControl
    {
        /// <summary>
        /// The default factors relative to Play: Pause 0, Play 1, Fast 4, Faster 8, Fastest 20 (tunable). With the 15×
        /// daytime clock rate they give 15, 60, 120 and 300 game seconds per real second by day.
        /// </summary>
        public static readonly float[] DefaultFactors = { 0f, 1f, 4f, 8f, 20f };

        /// <summary>The number of speeds, Pause included.</summary>
        public const int SpeedCount = 5;

        private readonly float[] _factors;

        public GameSpeedControl(GameSpeed start = GameSpeed.Paused, float[] factors = null)
        {
            _factors = (float[])(factors ?? DefaultFactors).Clone();
            if (_factors.Length != SpeedCount)
            {
                throw new ArgumentException("One factor per speed: Paused, Play, Fast, Faster, Fastest.", nameof(factors));
            }

            Current = start;
        }

        /// <summary>The selected speed.</summary>
        public GameSpeed Current { get; private set; }

        /// <summary>The last speed other than <see cref="GameSpeed.Paused"/> (Play until one was picked).</summary>
        public GameSpeed LastRunning { get; private set; } = GameSpeed.Play;

        public bool IsPaused => Current == GameSpeed.Paused;

        /// <summary>The factor of the selected speed on the game time per real second.</summary>
        public float Factor => FactorOf(Current);

        /// <summary>Raised synchronously, only when the selected speed actually changes.</summary>
        public event Action<GameSpeed> Changed;

        public float FactorOf(GameSpeed speed) => _factors[(int)speed];

        /// <summary>
        /// Game seconds per real second by day at <paramref name="speed"/>: its factor times the daytime clock rate
        /// (15, 60, 120 and 300 with the defaults), for the HUD's factor labels.
        /// </summary>
        public float GameTimeFactorOf(GameSpeed speed, int dayRate = Mogul.Simulation.Time.GameClockSettings.DayRate) =>
            FactorOf(speed) * dayRate;

        /// <summary>Sets the factor of <paramref name="speed"/> (tuning; Paused stays 0).</summary>
        public void SetFactor(GameSpeed speed, float factor)
        {
            if (speed == GameSpeed.Paused)
            {
                return;
            }

            _factors[(int)speed] = Math.Max(0f, factor);
        }

        /// <summary>Selects <paramref name="speed"/>; does nothing when it is already selected.</summary>
        public void Select(GameSpeed speed)
        {
            if (speed == Current)
            {
                return;
            }

            Current = speed;
            if (speed != GameSpeed.Paused)
            {
                LastRunning = speed;
            }

            Changed?.Invoke(speed);
        }

        /// <summary>Pause when running, else the last running speed (the Space shortcut).</summary>
        public void TogglePause() => Select(IsPaused ? LastRunning : GameSpeed.Paused);
    }
}
