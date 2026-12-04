namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Turns frame times into whole fixed simulation steps (engine.md §6), so the simulation never sees the frame
    /// rate. The remainder carries over; <see cref="Alpha"/> is how far the next step has come, for drawing.
    /// </summary>
    public sealed class FixedStepClock
    {
        /// <summary>Simulation step (s).</summary>
        public const float DefaultStepSeconds = 0.1f;

        /// <summary>Rounding allowance, so frame times that add up to a whole step make exactly that step.</summary>
        private const double Epsilon = 1e-9;

        private readonly double _step;
        private double _accumulated;

        public FixedStepClock(float stepSeconds = DefaultStepSeconds)
        {
            StepSeconds = stepSeconds;

            // 0.1f is 0.1000000015 as a double; round to the decimal step so 600 steps make exactly 60 s.
            _step = System.Math.Round(stepSeconds, 6);
        }

        public float StepSeconds { get; }

        /// <summary>Steps made since the start.</summary>
        public long Steps { get; private set; }

        public double SimulatedSeconds => Steps * _step;

        /// <summary>Progress towards the next step, 0..1.</summary>
        public float Alpha => (float)(_accumulated / _step);

        /// <summary>Game time carried towards the next step (s); saved with the clock.</summary>
        internal double Accumulated => _accumulated;

        /// <summary>Puts the clock back where a save left it (game-save-game).</summary>
        internal void Restore(long steps, double accumulated)
        {
            Steps = steps;
            _accumulated = accumulated;
        }

        /// <summary>Adds <paramref name="seconds"/> of game time and returns how many whole steps are now due.</summary>
        public int Advance(double seconds)
        {
            if (seconds > 0)
            {
                _accumulated += seconds;
            }

            var due = 0;
            while (_accumulated + Epsilon >= _step)
            {
                _accumulated = System.Math.Max(0.0, _accumulated - _step);
                due++;
            }

            Steps += due;
            return due;
        }
    }
}
