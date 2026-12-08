using System;
using Mogul.Simulation.Session;

namespace Mogul.Simulation.Lifts.Detachable
{
    /// <summary>What a speed command did.</summary>
    public enum LiftSpeedChangeKind
    {
        Set,

        /// <summary>No lift with that id.</summary>
        NotFound,

        /// <summary>Only detachable chairlifts and gondolas have a speed control (lift-speed-control spec).</summary>
        NotDetachable,
    }

    /// <summary>The result of <see cref="SetLiftSpeedCommand"/>: what happened and the line speed set (m/s).</summary>
    public readonly struct LiftSpeedChange
    {
        public LiftSpeedChange(LiftSpeedChangeKind kind, float speed)
        {
            Kind = kind;
            Speed = speed;
        }

        public LiftSpeedChangeKind Kind { get; }

        public float Speed { get; }
    }

    /// <summary>
    /// Sets a detachable chairlift's or gondola's line speed (lift-speed-control spec, design §6): clamped to [1.0, type maximum] and
    /// snapped to 0.5 m/s, then handed to the existing line speed setting, so the smooth change, chair swing and station
    /// speeds apply unchanged. Refused for other lift kinds.
    /// </summary>
    public sealed class SetLiftSpeedCommand
    {
        public const float Step = 0.5f;
        public const float Lowest = 1.0f;

        public SetLiftSpeedCommand(int liftId, float speed)
        {
            LiftId = liftId;
            Speed = speed;
        }

        public int LiftId { get; }

        public float Speed { get; }

        public LiftSpeedChange Execute(GameSession session)
        {
            var lift = session.Lifts.FindSpeedControlled(LiftId);
            if (lift == null)
            {
                var exists = session.Lifts.Find(LiftId) != null || session.Lifts.FindChairLift(LiftId) != null;
                return new LiftSpeedChange(exists ? LiftSpeedChangeKind.NotDetachable : LiftSpeedChangeKind.NotFound, 0f);
            }

            var speed = Snap(Speed, lift.MaxSpeed);
            lift.SetTargetSpeed(speed);
            return new LiftSpeedChange(LiftSpeedChangeKind.Set, lift.TargetSpeed);
        }

        /// <summary><paramref name="speed"/> snapped to 0.5 m/s and clamped to [1.0, <paramref name="max"/>].</summary>
        public static float Snap(float speed, float max)
        {
            var snapped = (float)Math.Round(speed / Step, MidpointRounding.AwayFromZero) * Step;
            return Math.Max(Lowest, Math.Min(max, snapped));
        }
    }

    /// <summary>How the set line speed scales a detachable lift's or gondola's running cost and wear (lift-speed-control spec, design §6).</summary>
    public static class LiftSpeedFactors
    {
        /// <summary>0.6 + 0.4 × speed ÷ max: 1 at the maximum.</summary>
        public static double RunningCost(float speed, float max) => max > 0f ? 0.6 + 0.4 * speed / max : 1.0;

        /// <summary>0.85 + 0.15 × speed ÷ max: 1 at the maximum.</summary>
        public static double Wear(float speed, float max) => max > 0f ? 0.85 + 0.15 * speed / max : 1.0;

        public static double RunningCost(ISpeedControlledLift lift) => RunningCost(lift.TargetSpeed, lift.MaxSpeed);

        public static double Wear(ISpeedControlledLift lift) => Wear(lift.TargetSpeed, lift.MaxSpeed);
    }
}
