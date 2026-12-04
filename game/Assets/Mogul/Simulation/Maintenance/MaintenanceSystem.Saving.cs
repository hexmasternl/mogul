using System;
using Mogul.Simulation.Saving;
using Unity.Mathematics;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>Saving and loading maintenance (design §8, maintenance-mechanics spec "Saving mechanics").</summary>
    public sealed partial class MaintenanceSystem
    {
        /// <summary>Writes the conditions, mechanics, bookkeeping and the breakdown stream into <paramref name="s"/>.</summary>
        public void CaptureInto(SaveSnapshot s)
        {
            State.Sync(_session.Lifts);
            foreach (var c in State.Conditions)
            {
                s.LiftConditions.Add(new LiftConditionSnapshot
                {
                    LiftId = c.LiftId, Percent = c.Percent, Status = c.Status.ToString(), ClaimedBy = c.ClaimedBy, LastServicedAt = c.LastServicedAt,
                });
            }

            foreach (var m in State.Mechanics)
            {
                s.Mechanics.Add(new MechanicSnapshot
                {
                    Id = m.Id,
                    GarageId = m.GarageId,
                    SnowmobileVehicleId = m.SnowmobileVehicleId,
                    Activity = m.Activity.ToString(),
                    ClaimedLiftId = m.ClaimedLiftId,
                    Job = m.Job.ToString(),
                    Position = V(m.Position),
                    Heading = m.Heading,
                    RouteStart = V(m.RouteStart),
                    Target = V(m.Target),
                    RemainingSeconds = m.RemainingSeconds,
                });
            }

            s.Maintenance = new MaintenanceSnapshot
            {
                NoMechanicsWarned = State.NoMechanicsWarned,
                NextMechanicId = State.NextMechanicId,
                LastWageDay = State.LastWageDay,
                Minutes = State.Minutes,
                SecondsIntoMinute = State.SecondsIntoMinute,
            };
            s.Random.Streams[MaintenanceState.BreakdownStreamName] = State.BreakdownStreamState;
        }

        /// <summary>
        /// Restores maintenance after the lifts and service buildings are back. Lifts without a saved record (an older
        /// save) stay at 100% and Running; no mechanics; a missing stream starts from the fixed seed.
        /// </summary>
        public void RestoreFrom(SaveSnapshot s)
        {
            State.Sync(_session.Lifts);
            foreach (var saved in s.LiftConditions ?? new System.Collections.Generic.List<LiftConditionSnapshot>())
            {
                var c = State.Find(saved.LiftId);
                if (c == null)
                {
                    continue;
                }

                c.Percent = Math.Max(0.0, Math.Min(LiftCondition.Full, saved.Percent));
                c.Status = Enum.TryParse<LiftStatus>(saved.Status, out var status) ? status : LiftStatus.Running;
                c.ClaimedBy = saved.ClaimedBy;
                c.LastServicedAt = saved.LastServicedAt;
            }

            foreach (var saved in s.Mechanics ?? new System.Collections.Generic.List<MechanicSnapshot>())
            {
                var m = new Mechanic(saved.Id, saved.GarageId, saved.SnowmobileVehicleId, F(saved.Position), saved.Heading);
                RefreshHome(m);
                m.Activity = Enum.TryParse<MechanicActivity>(saved.Activity, out var activity) ? activity : MechanicActivity.Idle;
                m.Job = Enum.TryParse<MechanicJob>(saved.Job, out var job) ? job : MechanicJob.None;
                m.ClaimedLiftId = saved.ClaimedLiftId;
                m.Position = F(saved.Position);
                m.Heading = saved.Heading;
                m.RouteStart = F(saved.RouteStart);
                m.Target = F(saved.Target);
                m.RemainingSeconds = saved.RemainingSeconds;
                State.AddMechanic(m);
            }

            var book = s.Maintenance ?? new MaintenanceSnapshot();
            State.NoMechanicsWarned = book.NoMechanicsWarned;
            State.NextMechanicId = book.NextMechanicId;
            foreach (var m in State.Mechanics)
            {
                State.NextMechanicId = Math.Max(State.NextMechanicId, m.Id + 1);
            }

            State.LastWageDay = book.LastWageDay;
            State.Minutes = book.Minutes;
            State.SecondsIntoMinute = book.SecondsIntoMinute;
            State.BreakdownStreamState = s.Random != null && s.Random.Streams.TryGetValue(MaintenanceState.BreakdownStreamName, out var stream)
                ? (uint)stream
                : MaintenanceState.BreakdownSeed;
        }

        private static Vec3 V(float3 v) => new Vec3 { X = v.x, Y = v.y, Z = v.z };

        private static float3 F(Vec3 v) => v == null ? float3.zero : new float3(v.X, v.Y, v.Z);
    }
}
