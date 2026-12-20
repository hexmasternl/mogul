using System;
using System.Collections.Generic;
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
                var drivers = AssignDrivers(); // before planning (game-play-mechanic-pool design §2)
                StartDriving(drivers, Fleet().Count);
                CurrentRun = PlanRun(day, drivers);
                RecordNightResults(CurrentRun);
                var candidates = Candidates();
                StartReport(candidates);
                RaiseFirstFailures(CurrentRun, candidates);
                RunStarted?.Invoke(CurrentRun);
            }

            if (CurrentRun != null)
            {
                ApplyFinished(toGameSeconds);
                if (toGameSeconds >= CurrentRun.EndSeconds)
                {
                    CloseReport();
                    CurrentRun = null;
                    StopDriving();
                }
            }

            var morning = GroomingRules.AtLocal(GameCalendar.DayIndexAt(toGameSeconds), GroomingRules.RunEndHour);
            if (fromGameSeconds < morning && morning <= toGameSeconds)
            {
                OnMorning(toGameSeconds);
            }
        }

        /// <summary>
        /// Marks every slope of the current run groomed whose grooming ended by <paramref name="nowSeconds"/>: for a
        /// shared slope, when the last of its lanes ended (game-play-grooming-order design D2).
        /// </summary>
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

                    var slopeEnd = leg.Shared ? run.GroomEndOf(leg.SlopeId) : leg.GroomEndSeconds;
                    if (slopeEnd > nowSeconds)
                    {
                        continue;
                    }

                    var g = Of(leg.SlopeId);
                    var endedAt = (long)Math.Ceiling(slopeEnd);
                    if (g == null || g.GroomedAtSeconds == endedAt)
                    {
                        continue;
                    }

                    g.LastGroomedDay = run.NightDay;
                    g.EverGroomed = true;
                    g.GroomedAtSeconds = endedAt;
                    g.LastNightResult = GroomingNightResult.Groomed;
                    SlopeGroomed?.Invoke(leg.SlopeId);
                }
            }
        }

        /// <summary>Restores a run in progress (loading a save made during the night, or a test setting up a run).</summary>
        public void RestoreRun(NightGroomingRun run) => CurrentRun = run;

        /// <summary>08:00, after the night run: the mogul warning (design §5).</summary>
        private void OnMorning(long nowSeconds)
        {
            if (MogulWarningRaised == null)
            {
                return;
            }

            var reached = new System.Collections.Generic.List<GroomingCandidate>();
            foreach (var c in Candidates())
            {
                if (GroomingRules.DaysUngroomed(c.LastGroomedDay, nowSeconds) == GroomingRules.Level1Days)
                {
                    reached.Add(c);
                }
            }

            if (reached.Count == 0)
            {
                return;
            }

            var first = reached[0];
            var reason = ReasonOf(Of(first.SlopeId)?.LastNightResult ?? GroomingNightResult.None, first.Colour);

            var slope = _session.SlopeNetwork.FindSlope(first.SlopeId);
            var location = slope != null ? slope.Profile.PointAt(slope.Length * 0.5f) : first.Start;
            MogulWarningRaised.Invoke(new MogulWarning(first.SlopeId, reached.Count - 1, reason, location, WinchInvented,
                GroomersLastNight - DriversLastNight, GroomersLastNight));
        }

        /// <summary>
        /// The mogul warning's reason (design §5): from the slope's night result when it says why it was skipped, else
        /// worked out from the fleet as it stands (a slope that has not been through a night run).
        /// </summary>
        private MogulReason ReasonOf(GroomingNightResult result, Mogul.Simulation.Economy.ResortValue.PisteColour colour)
        {
            switch (result)
            {
                case GroomingNightResult.NoGarage:
                    return MogulReason.NoGarage;
                case GroomingNightResult.NeedsWinch:
                    return MogulReason.WinchNeeded;
                case GroomingNightResult.NoDriver:
                    return MogulReason.ShortOfMechanics;
                case GroomingNightResult.NoTimeLeft:
                    return MogulReason.Missed;
            }

            var fleet = Fleet();
            return SkipReason(colour, fleet, new List<Groomer>()) switch
            {
                GroomingNightResult.NoGarage => MogulReason.NoGarage,
                GroomingNightResult.NeedsWinch => MogulReason.WinchNeeded,
                _ => MogulReason.Missed,
            };
        }

        /// <summary>
        /// Gives every slope its night result as the run <paramref name="run"/> is planned (game-play-grooming-order
        /// design D4): grooming off, or the reason it was skipped. A planned slope gets Groomed when its grooming ends.
        /// </summary>
        private void RecordNightResults(NightGroomingRun run)
        {
            var fleet = Fleet();
            var parked = fleet.FindAll(g => DriverOf(g.GarageId, g.Index) == null);
            var skipped = new HashSet<int>(run.SkippedSlopeIds);
            foreach (var g in Slopes)
            {
                if (!g.GroomingOn)
                {
                    g.LastNightResult = GroomingNightResult.GroomingOff;
                    continue;
                }

                var slope = _session.SlopeNetwork.FindSlope(g.SlopeId);
                if (slope != null && skipped.Contains(g.SlopeId))
                {
                    g.LastNightResult = SkipReason(slope.SteepnessColour, fleet, parked);
                }
            }
        }

        /// <summary>
        /// Why a slope of <paramref name="colour"/> with grooming on was skipped, the first that applies: no garage, needs
        /// a winch groomer, an able groomer stood <paramref name="parked"/> without a driver, else no time left.
        /// </summary>
        public static GroomingNightResult SkipReason(Mogul.Simulation.Economy.ResortValue.PisteColour colour, List<Groomer> fleet, List<Groomer> parked)
        {
            if (fleet.Count == 0)
            {
                return GroomingNightResult.NoGarage;
            }

            if (!fleet.Exists(g => g.CanGroom(colour)))
            {
                return GroomingNightResult.NeedsWinch;
            }

            return parked.Exists(p => p.CanGroom(colour)) ? GroomingNightResult.NoDriver : GroomingNightResult.NoTimeLeft;
        }

        /// <summary>Raised at 08:00 when slopes with grooming on reached mogul level 1 that morning (one per morning).</summary>
        public event Action<MogulWarning> MogulWarningRaised;
    }
}
