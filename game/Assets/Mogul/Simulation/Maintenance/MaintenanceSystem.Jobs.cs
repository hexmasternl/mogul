using Unity.Mathematics;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>Choosing and claiming jobs (design §3, maintenance-mechanics spec "Jobs", "Looking for work").</summary>
    public sealed partial class MaintenanceSystem
    {
        /// <summary>Idle mechanics look for work every this many game minutes (and at once when a lift breaks down).</summary>
        public const int SearchEveryMinutes = 15;

        /// <summary>
        /// The free job nearest to <paramref name="origin"/> (by top station): a repair if any, else a service (below
        /// 80% or closed for safety), else, only when <paramref name="chaining"/>, a lift below 90%. Ties go to the
        /// lowest lift id. Null when there is nothing to claim.
        /// </summary>
        public LiftCondition SelectJob(float2 origin, bool chaining, out MechanicJob job)
        {
            LiftCondition repair = null, service = null, due = null;
            float repairD = float.MaxValue, serviceD = float.MaxValue, dueD = float.MaxValue;
            var conditions = State.Conditions;
            for (var i = 0; i < conditions.Count; i++)
            {
                var c = conditions[i];
                if (c.ClaimedBy != 0 || _session.LiftWorks.Find(c.LiftId)?.Kind == Mogul.Simulation.Lifts.LiftWorksKind.Replacement)
                {
                    continue; // claimed, or being replaced: the new lift comes at 100 %
                }

                var d = math.distancesq(origin, c.Lift.Top);
                if (c.NeedsRepair)
                {
                    if (d < repairD)
                    {
                        repair = c;
                        repairD = d;
                    }
                }
                else if (c.NeedsService)
                {
                    if (d < serviceD)
                    {
                        service = c;
                        serviceD = d;
                    }
                }
                else if (chaining && c.Percent < LiftWearTable.ChainBelow && d < dueD)
                {
                    due = c;
                    dueD = d;
                }
            }

            job = repair != null ? MechanicJob.Repair : MechanicJob.Service;
            return repair ?? service ?? due;
        }

        /// <summary>Every idle mechanic, in ascending id, claims the free job nearest to their garage, if any.</summary>
        public void FindWorkForIdleMechanics()
        {
            State.Sync(_session.Lifts);
            var mechanics = State.Mechanics;
            for (var i = 0; i < mechanics.Count; i++)
            {
                var m = mechanics[i];
                if (m.Activity != MechanicActivity.Idle)
                {
                    continue;
                }

                var garage = _session.ServiceBuildings.Find(m.GarageId);
                var origin = garage != null ? garage.Centre : m.Position.xz;
                var c = SelectJob(origin, false, out var job);
                if (c != null)
                {
                    Claim(m, c, job);
                }
            }
        }

        /// <summary>Claims <paramref name="c"/>'s job for <paramref name="m"/> and sends them riding to its top station.</summary>
        private void Claim(Mechanic m, LiftCondition c, MechanicJob job)
        {
            c.ClaimedBy = m.Id;
            m.ClaimedLiftId = c.LiftId;
            m.Job = job;
            StartRide(m, c.Lift.StandingPoint, MechanicActivity.Riding);
        }

        partial void OnLiftBrokeDown(LiftCondition condition) => FindWorkForIdleMechanics();

        /// <summary>Called after every game-minute tick: idle mechanics look for work every <see cref="SearchEveryMinutes"/> minutes.</summary>
        private void AfterMinute()
        {
            State.Minutes++;
            if (State.Minutes % SearchEveryMinutes == 0)
            {
                FindWorkForIdleMechanics();
            }
        }
    }
}
