using System;

namespace Mogul.Simulation.Research
{
    /// <summary>The estimated finish date (game-play-research-panel design §6, research-projects "Estimated finish date").</summary>
    public sealed partial class ResearchSystem
    {
        /// <summary>How far ahead the estimate looks before it gives up ("No estimate").</summary>
        public const int EstimateHorizonDays = 3 * 366;

        /// <summary>
        /// The day at whose end <paramref name="projectId"/> is expected to be invented, stepping day by day from
        /// <paramref name="today"/> with the current budget's instalments (real month lengths) through the remaining
        /// points of the active project and the queued projects ahead of it. Null at budget None, for a project
        /// that is neither active nor queued, or beyond <see cref="EstimateHorizonDays"/>. Assumes the money is there.
        /// </summary>
        public DateTime? EstimatedFinish(string projectId, DateTime today)
        {
            if (Budget == ResearchBudget.None || projectId == null)
            {
                return null;
            }

            double target;
            if (projectId == ActiveId)
            {
                target = Remaining(ActiveId);
            }
            else
            {
                var index = _queue.IndexOf(projectId);
                if (index < 0)
                {
                    return null;
                }

                target = ActiveId != null ? Remaining(ActiveId) : 0;
                for (var i = 0; i <= index; i++)
                {
                    target += Remaining(_queue[i]);
                }
            }

            return DayReaching(target - UnassignedPoints, today);
        }

        /// <summary>
        /// The finish day of <paramref name="projectId"/> if it were started now as the active project (the research
        /// tree's details card): its remaining points at the current budget. Null at budget None, for an unknown or
        /// invented project, or beyond <see cref="EstimateHorizonDays"/>.
        /// </summary>
        public DateTime? EstimatedFinishIfStarted(string projectId, DateTime today)
        {
            if (Budget == ResearchBudget.None || Find(projectId) == null || IsInvented(projectId))
            {
                return null;
            }

            return DayReaching(Remaining(projectId) - (ActiveId == null ? UnassignedPoints : 0), today);
        }

        private DateTime? DayReaching(double target, DateTime today)
        {
            var day = today.Date;
            double sum = 0;
            for (var i = 0; i < EstimateHorizonDays; i++, day = day.AddDays(1))
            {
                sum += ResearchBudgetPresets.PointsFor(InstalmentTaler(day));
                if (sum >= target - Epsilon)
                {
                    return day;
                }
            }

            return null;
        }

        private double Remaining(string projectId)
        {
            var project = Find(projectId);
            return project == null ? 0 : Math.Max(0, project.Points - PointsOf(projectId));
        }
    }
}
