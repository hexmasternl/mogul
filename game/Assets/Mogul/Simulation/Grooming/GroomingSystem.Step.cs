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
                var drivers = AssignDrivers(); // before planning (game-play-mechanic-pool design §2)
                StartDriving(drivers, Fleet().Count);
                CurrentRun = PlanRun(day, drivers);
                MarkMissedForLackOfDriver(CurrentRun);
                RunStarted?.Invoke(CurrentRun);
            }

            if (CurrentRun != null)
            {
                ApplyFinished(toGameSeconds);
                if (toGameSeconds >= CurrentRun.EndSeconds)
                {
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
                    g.MissedForLackOfDriver = false;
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
            var fleet = Fleet();
            var reason = MogulReason.Missed;
            if (fleet.Count == 0)
            {
                reason = MogulReason.NoGarage;
            }
            else if (first.Colour == Mogul.Simulation.Economy.ResortValue.PisteColour.Black && !fleet.Exists(g => g.Kind == GroomerKind.Winch))
            {
                reason = MogulReason.WinchNeeded;
            }
            else if (Of(first.SlopeId)?.MissedForLackOfDriver == true)
            {
                reason = MogulReason.ShortOfMechanics;
            }

            var slope = _session.SlopeNetwork.FindSlope(first.SlopeId);
            var location = slope != null ? slope.Profile.PointAt(slope.Length * 0.5f) : first.Start;
            MogulWarningRaised.Invoke(new MogulWarning(first.SlopeId, reached.Count - 1, reason, location, WinchInvented,
                GroomersLastNight - DriversLastNight, GroomersLastNight));
        }

        /// <summary>
        /// Flags every slope the run skipped while a groomer able to groom it stood parked without a driver
        /// (game-play-mechanic-pool design §3).
        /// </summary>
        private void MarkMissedForLackOfDriver(NightGroomingRun run)
        {
            var parked = Fleet().FindAll(g => DriverOf(g.GarageId, g.Index) == null);
            if (parked.Count == 0 || run.SkippedSlopeIds.Count == 0)
            {
                return;
            }

            foreach (var id in run.SkippedSlopeIds)
            {
                var slope = _session.SlopeNetwork.FindSlope(id);
                var g = Of(id);
                if (slope != null && g != null && parked.Exists(p => p.CanGroom(slope.Colour)))
                {
                    g.MissedForLackOfDriver = true;
                }
            }
        }

        /// <summary>Raised at 08:00 when slopes with grooming on reached mogul level 1 that morning (one per morning).</summary>
        public event Action<MogulWarning> MogulWarningRaised;
    }
}
