using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Tow
{
    /// <summary>
    /// Advances tow lifts by one fixed simulation step (design §5): the speed eases towards the setting (or 0 when
    /// stopped) by at most 0.5 m/s², the cable moves by speed × dt, and carriers that reach the top wheel drop
    /// their riders.
    /// </summary>
    public static class TowLiftSystem
    {
        /// <summary>Most the cable speed changes per second (m/s²).</summary>
        public const float MaxAcceleration = CableDrive.MaxAcceleration;

        public static void Step(IReadOnlyList<TowLift> lifts, float dt)
        {
            for (var i = 0; i < lifts.Count; i++)
            {
                Step(lifts[i], dt);
            }
        }

        public static void Step(TowLift lift, float dt)
        {
            ref var state = ref lift.State;
            var moved = state.StepSpeed(dt);
            lift.PreviousOffset = state.CableOffset;
            if (moved <= 0.0)
            {
                return;
            }

            // A ridden carrier whose distance to the top wheel entry is covered in this step reaches the top.
            var path = lift.Path;
            for (var i = 0; i < lift.CarrierCount; i++)
            {
                if (lift.IsRidden(i) && path.Wrap(path.UpEnd - lift.CarrierArcLength(i)) <= moved)
                {
                    lift.ClearRidden(i);
                }
            }

            state.CableOffset = path.Wrap(state.CableOffset + moved);
        }
    }
}
