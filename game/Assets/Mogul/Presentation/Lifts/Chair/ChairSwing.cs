using Mogul.Simulation.Lifts.Cable;
using Unity.Mathematics;

namespace Mogul.Presentation.Lifts.Chair
{
    /// <summary>
    /// The swing of a fixed-grip chairlift's chairs (chair design §5): one damped pendulum per lift, since all chairs
    /// share the cable's acceleration. θ'' = −(g/L) sin θ − (a/L) cos θ − c θ', L = grip to seat, θ clamped to ±10°.
    /// Positive θ swings the seats forward (the direction of travel), as on a stop. Presentation only: it never
    /// feeds back into the simulation.
    /// </summary>
    public sealed class ChairSwing
    {
        public const float Gravity = 9.81f;

        /// <summary>Damping (1/s): a swing from a 3.2 m/s stop is still within 10 s (amplitude ÷ ~50).</summary>
        public const float Damping = 0.8f;

        public static readonly float MaxAngle = math.radians(10f);

        /// <summary>Largest integration step (s); longer frames are split.</summary>
        public const float MaxSubstep = 1f / 120f;

        private readonly float _length;

        public ChairSwing(float length = 2.7f) => _length = length;

        /// <summary>Swing angle (radians).</summary>
        public float Theta { get; private set; }

        /// <summary>Angular velocity (radians per second).</summary>
        public float Omega { get; private set; }

        /// <summary>
        /// The cable's acceleration as the drive applies it: ±<see cref="CableDrive.MaxAcceleration"/> while the speed
        /// is easing towards its target (0 when stopping), else 0.
        /// </summary>
        public static float CableAcceleration(in CableDrive drive)
        {
            var target = drive.Running ? drive.TargetSpeed : 0f;
            var gap = target - drive.Speed;
            return math.abs(gap) < 1e-4f ? 0f : math.sign(gap) * CableDrive.MaxAcceleration;
        }

        /// <summary>Advances the pendulum by <paramref name="dt"/> under cable acceleration <paramref name="acceleration"/>.</summary>
        public void Step(float acceleration, float dt)
        {
            if (dt <= 0f)
            {
                return;
            }

            var steps = (int)math.ceil(dt / MaxSubstep);
            var h = dt / steps;
            var theta = Theta;
            var omega = Omega;
            for (var i = 0; i < steps; i++)
            {
                var alpha = -(Gravity / _length) * math.sin(theta) - (acceleration / _length) * math.cos(theta) - Damping * omega;
                omega += alpha * h;
                theta += omega * h;
                if (math.abs(theta) > MaxAngle)
                {
                    theta = math.clamp(theta, -MaxAngle, MaxAngle);
                    omega = 0f;
                }
            }

            Theta = theta;
            Omega = omega;
        }

        public void Reset()
        {
            Theta = 0f;
            Omega = 0f;
        }
    }
}
