namespace Mogul.Simulation.Lifts
{
    /// <summary>
    /// A lift whose line speed the player sets (lift-speed-control spec): detachable chairlifts and gondolas. The speed
    /// command, the − / + buttons, the running cost and the wear all go through this, so both families follow the same
    /// rules.
    /// </summary>
    public interface ISpeedControlledLift
    {
        int Id { get; }

        /// <summary>The type's maximum line speed (m/s).</summary>
        float MaxSpeed { get; }

        /// <summary>The set line speed (m/s).</summary>
        float TargetSpeed { get; }

        /// <summary>People per hour at the set speed.</summary>
        float Capacity { get; }

        void SetTargetSpeed(float speed);
    }
}
