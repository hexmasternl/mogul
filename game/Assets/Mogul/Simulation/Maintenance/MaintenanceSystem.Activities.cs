using System;
using Unity.Mathematics;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>
    /// The mechanic's round (design §3): ride to the top station at 30 km/h along the ground, step off (10 s), work
    /// for the table's service or repair time, step on (10 s), then go on to the next job or ride home.
    /// </summary>
    public sealed partial class MaintenanceSystem
    {
        /// <summary>Snowmobile speed along the ground: 30 km/h in m per game second.</summary>
        public const double RideSpeed = 30.0 / 3.6;

        /// <summary>Game seconds to get off or on the snowmobile.</summary>
        public const double StepOffSeconds = 10.0;

        /// <summary>Raised with the lift id when a broken-down or closed lift runs again after a mechanic's work.</summary>
        public event Action<int> LiftBackInService;

        /// <summary>Raises <see cref="LiftBackInService"/> for a lift an inspection just started again.</summary>
        internal void NotifyBackInService(int liftId) => LiftBackInService?.Invoke(liftId);

        /// <summary>Raised with (mechanic id, lift id) when a mechanic finishes a service or repair.</summary>
        public event Action<int, int> WorkFinished;

        /// <summary>Moves every mechanic on by <paramref name="seconds"/> game seconds, in ascending id.</summary>
        public void AdvanceMechanics(double seconds)
        {
            var mechanics = State.Mechanics;
            for (var i = 0; i < mechanics.Count; i++)
            {
                Advance(mechanics[i], seconds);
            }
        }

        private void Advance(Mechanic m, double dt)
        {
            var guard = 0;
            while (dt > 0 && guard++ < 16)
            {
                if (m.Activity == MechanicActivity.Idle || m.Activity == MechanicActivity.DrivingGroomer)
                {
                    return;
                }

                if (dt < m.RemainingSeconds)
                {
                    m.RemainingSeconds -= dt;
                    if (m.IsRiding)
                    {
                        m.Position = RouteOf(m).PointAt(RouteOf(m).Length - m.RemainingSeconds * RideSpeed);
                    }

                    return;
                }

                dt -= m.RemainingSeconds;
                m.RemainingSeconds = 0;
                Finish(m);
            }
        }

        /// <summary>Ends <paramref name="m"/>'s current activity and starts the next.</summary>
        private void Finish(Mechanic m)
        {
            switch (m.Activity)
            {
                case MechanicActivity.Riding:
                    m.Position = RouteOf(m).End;
                    m.Activity = MechanicActivity.SteppingOff;
                    m.RemainingSeconds = StepOffSeconds;
                    break;
                case MechanicActivity.SteppingOff:
                    var c = State.Find(m.ClaimedLiftId);
                    m.Job = c != null && c.NeedsRepair ? MechanicJob.Repair : MechanicJob.Service;
                    m.Activity = MechanicActivity.Working;
                    m.RemainingSeconds = c == null ? 0
                        : 60.0 * (m.Job == MechanicJob.Repair ? LiftWearTable.RepairMinutes(c.Kind) : LiftWearTable.ServiceMinutes(c.Kind))
                            * _session.Research.Effects.MechanicWorkTime; // read when the work starts (game-research-tree design §6)
                    break;
                case MechanicActivity.Working:
                    FinishWork(m);
                    m.Activity = MechanicActivity.SteppingOn;
                    m.RemainingSeconds = StepOffSeconds;
                    break;
                case MechanicActivity.SteppingOn:
                    GoOnOrReturn(m);
                    break;
                case MechanicActivity.Returning:
                    m.Activity = MechanicActivity.Idle;
                    m.Position = m.Home;
                    m.Heading = m.HomeHeading;
                    m.RouteStart = m.Home;
                    m.Target = m.Home;
                    m.Route = null;
                    m.RemainingSeconds = 0;
                    break;
            }
        }

        /// <summary>
        /// <paramref name="m"/> drives a groomer tonight (game-play-mechanic-pool design §2): busy all night, takes no
        /// lift jobs. Their place stays where they were at 19:00; the night ride is drawn from the driver record.
        /// </summary>
        internal void BeginDriving(Mechanic m)
        {
            Release(m);
            m.Activity = MechanicActivity.DrivingGroomer;
            m.RemainingSeconds = 0;
            m.Route = null;
            m.RouteStart = m.Position;
            m.Target = m.Position;
        }

        /// <summary>The night run is over: <paramref name="m"/> is idle at their home garage.</summary>
        internal void EndDriving(Mechanic m)
        {
            m.Activity = MechanicActivity.Idle;
            m.Position = m.Home;
            m.Heading = m.HomeHeading;
            m.RouteStart = m.Home;
            m.Target = m.Home;
            m.Route = null;
            m.RemainingSeconds = 0;
        }

        /// <summary>Restores the claimed lift to 100% and, when it was stopped, starts it again.</summary>
        private void FinishWork(Mechanic m)
        {
            var liftId = m.ClaimedLiftId;
            var c = State.Find(liftId);
            Release(m);
            if (c == null)
            {
                return;
            }

            c.Percent = LiftCondition.Full;
            c.LastServicedAt = _session.Calendar.GameSeconds;
            var wasStopped = c.Status != LiftStatus.Running;
            c.Status = LiftStatus.Running;
            if (wasStopped && _session.Inspections.MayRun(liftId))
            {
                if (!_session.LiftWorks.HasWorks(liftId) && !_session.IsClosedByPlayer(liftId))
                {
                    c.Lift.Start(); // a lift under works stays stopped until its works reopen it, a closed one until opened
                }

                LiftBackInService?.Invoke(liftId);
            }

            // Without a valid certificate (or with an incident inspection pending) the lift stays stopped: the passed
            // inspection starts it and raises "running again" then (game-play-lift-inspections design §5).
            WorkFinished?.Invoke(m.Id, liftId);
            _session.Inspections.OnWorkFinished(liftId);
        }

        /// <summary>After stepping on: the nearest free repair, else service, else lift below 90%; or ride home.</summary>
        private void GoOnOrReturn(Mechanic m)
        {
            var c = SelectJob(m.Position.xz, true, out var job);
            if (c != null)
            {
                Claim(m, c, job);
            }
            else
            {
                StartRide(m, m.Home.xz, MechanicActivity.Returning);
            }
        }

        /// <summary>
        /// Cancels every mechanic job on lift <paramref name="liftId"/> (lift-works "Nothing runs during works": the lift
        /// is being replaced): the claim is freed and a mechanic on the way or at work rides back to the garage. Returns
        /// how many mechanics were sent back.
        /// </summary>
        public int CancelJobsFor(int liftId)
        {
            var sent = 0;
            var mechanics = State.Mechanics;
            for (var i = 0; i < mechanics.Count; i++)
            {
                var m = mechanics[i];
                if (m.ClaimedLiftId != liftId)
                {
                    continue;
                }

                Release(m);
                StartRide(m, m.Home.xz, MechanicActivity.Returning);
                sent++;
            }

            return sent;
        }

        /// <summary>Starts a straight ride over the terrain from where <paramref name="m"/> is to <paramref name="target"/>.</summary>
        private void StartRide(Mechanic m, float2 target, MechanicActivity activity)
        {
            var route = new TerrainRoute(_session.Field, m.Position.xz, target);
            m.Route = route;
            m.Position = route.Start; // on the ground the ride follows (a garage forecourt can sit above or below it)
            m.RouteStart = route.Start;
            m.Target = route.End;
            m.Heading = route.Heading;
            m.Activity = activity;
            m.RemainingSeconds = route.Length / RideSpeed;
        }

        /// <summary>The mechanic's route, rebuilt from its endpoints when needed (after a load).</summary>
        private TerrainRoute RouteOf(Mechanic m) =>
            m.Route ??= new TerrainRoute(_session.Field, m.RouteStart.xz, m.Target.xz);

        /// <summary>Where <paramref name="m"/> will be <paramref name="alpha"/> of a step of <paramref name="seconds"/> further on (for drawing).</summary>
        public float3 PositionAhead(Mechanic m, double seconds)
        {
            if (!m.IsRiding)
            {
                return m.Position;
            }

            var route = RouteOf(m);
            var left = Math.Max(0.0, m.RemainingSeconds - seconds);
            return route.PointAt(route.Length - left * RideSpeed);
        }
    }
}
