using System;
using Mogul.Simulation.Time;

namespace Mogul.Simulation.Grooming
{
    /// <summary>Stepping the night run through game time (design §4): start at 19:00, groom as legs end, done by 08:00.</summary>
    public sealed partial class GroomingSystem
    {
        /// <summary>The run of the current night (from 19:00 until 08:00); null in between.</summary>
        public NightGroomingRun CurrentRun { get; private set; }

        /// <summary>Raised with the run when it starts at 19:00.</summary>
        public event Action<NightGroomingRun> RunStarted;

        /// <summary>Raised with a slope's id when a groomer finished it.</summary>
        public event Action<int> SlopeGroomed;

        /// <summary>
        /// Advances grooming over one fixed step from <paramref name="fromGameSeconds"/> to <paramref name="toGameSeconds"/>:
        /// plans the run when 19:00 is passed, marks slopes groomed whose grooming ended by then and closes the run at
        /// 08:00. Only the step's end matters for what is done, so results don't depend on game speed or step size.
        /// </summary>
        public void Step(long fromGameSeconds, long toGameSeconds)
        {
            if (toGameSeconds <= fromGameSeconds)
            {
                return;
            }

            var day = GroomingRules.GroomingDayAt(toGameSeconds);
            var start = GroomingRules.AtLocal(day, GroomingRules.RunStartHour);
            if (CurrentRun == null && fromGameSeconds < start && start <= toGameSeconds)
            {
                CurrentRun = PlanRun(day);
                RunStarted?.Invoke(CurrentRun);
            }

            if (CurrentRun != null)
            {
                ApplyFinished(toGameSeconds);
                if (toGameSeconds >= CurrentRun.EndSeconds)
                {
                    CurrentRun = null;
                }
            }

            var morning = GroomingRules.AtLocal(GameCalendar.DayIndexAt(toGameSeconds), GroomingRules.RunEndHour);
            if (fromGameSeconds < morning && morning <= toGameSeconds)
            {
                OnMorning(toGameSeconds);
            }
        }

        /// <summary>Marks every slope of the current run groomed whose grooming ended by <paramref name="nowSeconds"/>.</summary>
        private void ApplyFinished(long nowSeconds)
        {
            var run = CurrentRun;
            foreach (var route in run.Routes)
            {
                foreach (var leg in route.Legs)
                {
                    if (leg.GroomEndSeconds > nowSeconds)
                    {
                        break;
                    }

                    var g = Of(leg.SlopeId);
                    var endedAt = (long)Math.Ceiling(leg.GroomEndSeconds);
                    if (g == null || g.GroomedAtSeconds == endedAt)
                    {
                        continue;
                    }

                    g.LastGroomedDay = run.NightDay;
                    g.EverGroomed = true;
                    g.GroomedAtSeconds = endedAt;
                    SlopeGroomed?.Invoke(leg.SlopeId);
                }
            }
        }

        /// <summary>Restores a run in progress (loading a save made during the night).</summary>
        internal void RestoreRun(NightGroomingRun run) => CurrentRun = run;

        /// <summary>08:00, after the night run: the mogul warning (design §5).</summary>
        private void OnMorning(long nowSeconds)
        {
        }
    }
}
