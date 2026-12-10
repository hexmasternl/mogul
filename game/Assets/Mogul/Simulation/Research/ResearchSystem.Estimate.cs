using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Research
{
    /// <summary>The estimated finish date (game-play-research-parallel-projects design §4, research-projects "Estimated finish date").</summary>
    public sealed partial class ResearchSystem
    {
        /// <summary>How far ahead the estimate looks before it gives up ("No estimate").</summary>
        public const int EstimateHorizonDays = 3 * 366;

        /// <summary>
        /// The day at whose end <paramref name="projectId"/> is expected to be invented: stepping day by day from
        /// <paramref name="today"/> with the current budget's instalments (real month lengths), splitting each day's points
        /// evenly over the switched-on projects not yet finished and passing a finished project's extra to the others;
        /// the unassigned points count on the first day. Null at budget None, for a project that is not switched on, or
        /// beyond <see cref="EstimateHorizonDays"/>. Assumes the money is there.
        /// </summary>
        public DateTime? EstimatedFinish(string projectId, DateTime today)
        {
            if (Budget == ResearchBudget.None || !IsOn(projectId))
            {
                return null;
            }

            var on = SwitchedOn;
            var remaining = new double[on.Count];
            var target = -1;
            for (var i = 0; i < on.Count; i++)
            {
                remaining[i] = Remaining(on[i]);
                if (on[i] == projectId)
                {
                    target = i;
                }
            }

            var start = today.Date;
            var days = FinishDays(remaining, UnassignedPoints, d => ResearchBudgetPresets.PointsFor(InstalmentTaler(start.AddDays(d))), EstimateHorizonDays);
            return days[target] < 0 ? (DateTime?)null : start.AddDays(days[target]);
        }

        /// <summary>
        /// The even-split simulation behind the estimate (design §4): for each project, given the points it still needs
        /// (in catalogue order), the 0-based day at whose end it finishes, or −1 when it doesn't within
        /// <paramref name="horizonDays"/>. <paramref name="pointsOnDay"/> gives each day's points; <paramref name="unassigned"/>
        /// is added to the first day's.
        /// </summary>
        public static int[] FinishDays(IReadOnlyList<double> remaining, double unassigned, Func<int, double> pointsOnDay, int horizonDays)
        {
            var count = remaining.Count;
            var left = new double[count];
            var days = new int[count];
            var open = 0;
            for (var i = 0; i < count; i++)
            {
                left[i] = remaining[i];
                days[i] = -1;
                open++;
            }

            var pool = unassigned;
            for (var day = 0; day < horizonDays && open > 0; day++)
            {
                pool += pointsOnDay(day);
                while (pool > Epsilon && open > 0)
                {
                    var share = pool / open;
                    pool = 0;
                    for (var i = 0; i < count; i++)
                    {
                        if (days[i] < 0)
                        {
                            left[i] -= share;
                        }
                    }

                    for (var i = 0; i < count; i++)
                    {
                        if (days[i] < 0 && left[i] <= Epsilon)
                        {
                            days[i] = day;
                            open--;
                            pool += Math.Max(0, -left[i]);
                        }
                    }
                }
            }

            return days;
        }

        private double Remaining(string projectId)
        {
            var project = Find(projectId);
            return project == null ? 0 : Math.Max(0, project.Points - PointsOf(projectId));
        }
    }
}
