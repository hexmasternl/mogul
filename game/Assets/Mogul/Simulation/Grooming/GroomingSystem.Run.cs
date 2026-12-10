using System.Collections.Generic;

namespace Mogul.Simulation.Grooming
{
    /// <summary>The night grooming run (design §4): planned once at 19:00 from the state at that moment.</summary>
    public sealed partial class GroomingSystem
    {
        /// <summary>The groomer speed multiplier from research (1 without it).</summary>
        public double SpeedMultiplier => _session.Research.Effects.GroomerSpeed;

        /// <summary>
        /// The run planned for the night starting at 19:00 on <paramref name="nightDay"/>, from the current state and the
        /// drivers the free mechanics would give now; changes nothing.
        /// </summary>
        public NightGroomingRun PlanRun(long nightDay) => PlanRun(nightDay, AssignDrivers());

        /// <summary>The run for the night of <paramref name="nightDay"/> with <paramref name="drivers"/>; changes nothing.</summary>
        public NightGroomingRun PlanRun(long nightDay, IReadOnlyList<GroomerDriver> drivers)
        {
            var start = GroomingRules.AtLocal(nightDay, GroomingRules.RunStartHour);
            var end = GroomingRules.AtLocal(nightDay + 1, GroomingRules.RunEndHour);
            return NightGroomingPlanner.Plan(nightDay, start, end, Candidates(), Slots(start, end, drivers), SpeedMultiplier);
        }

        /// <summary>
        /// The groomers taking part in a run from <paramref name="start"/> to <paramref name="end"/>: only groomers with
        /// a driver (game-play-mechanic-pool design §2), ready after the driver's ride in and home in time for the ride back.
        /// </summary>
        private List<GroomerSlot> Slots(long start, long end, IReadOnlyList<GroomerDriver> drivers)
        {
            var slots = new List<GroomerSlot>();
            foreach (var g in Fleet())
            {
                foreach (var d in drivers)
                {
                    if (d.GarageId == g.GarageId && d.Index == g.Index)
                    {
                        slots.Add(d.SlotFor(g, start, end));
                        break;
                    }
                }
            }

            return slots;
        }
    }
}
