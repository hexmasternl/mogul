using System;

namespace Mogul.Simulation.Session
{
    /// <summary>The four game speeds the player can pick (time-controls spec).</summary>
    public enum GameSpeed
    {
        Paused = 0,
        Play = 1,
        FastForward = 2,
        Hyper = 3,
    }

    /// <summary>
    /// The player's game speed (game-hud-time-controls design §1): the selected <see cref="GameSpeed"/>, its factor
    /// on the game time that passes per real second, and the last running speed for the pause toggle. Plain C#, so
    /// the runner, the HUD and other features read the same source of truth from the session.
    /// </summary>
    public sealed class GameSpeedControl
    {
        /// <summary>The default factors: Pause 0, Play 1, Fast forward 3, Hyper speed 10 (tunable).</summary>
        public static readonly float[] DefaultFactors = { 0f, 1f, 3f, 10f };

        private readonly float[] _factors;

        public GameSpeedControl(GameSpeed start = GameSpeed.Paused, float[] factors = null)
        {
            _factors = (float[])(factors ?? DefaultFactors).Clone();
            if (_factors.Length != 4)
            {
                throw new ArgumentException("One factor per speed: Paused, Play, FastForward, Hyper.", nameof(factors));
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
