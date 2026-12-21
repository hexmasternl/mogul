using System;
using Mogul.Simulation.Saving;
using Unity.Mathematics;

namespace Mogul.Simulation.Rescue
{
    /// <summary>Saving and loading the ski patrol (design §10, ski-patrol "Saving ski patrol").</summary>
    public sealed partial class RescueSystem
    {
        public RescueSnapshot Capture()
        {
            var s = new RescueSnapshot
            {
                NextPatrollerId = State.NextPatrollerId, NextRescueId = State.NextRescueId, LastWageDay = State.LastWageDay,
                StatsDay = State.StatsDay, RescuesToday = State.RescuesToday, ResponseSecondsToday = State.ResponseSecondsToday,
            };
            foreach (var p in State.Patrollers)
            {
                s.Patrollers.Add(new PatrollerSnapshot
                {
                    Id = p.Id, StationId = p.StationId, Spot = p.Spot, Activity = p.Activity.ToString(), RescueId = p.RescueId,
                    PatientVisitorId = p.PatientVisitorId, DestinationId = p.DestinationId, Position = V(p.Position), Heading = p.Heading,
                    RouteStart = V(p.RouteStart), Target = V(p.Target), RemainingSeconds = p.RemainingSeconds,
                });
            }

            foreach (var r in State.Rescues)
            {
                s.Rescues.Add(new RescueRecordSnapshot
                {
                    Id = r.Id, VisitorId = r.VisitorId, PointX = r.Point.x, PointZ = r.Point.y, SlopeId = r.SlopeId, AlarmTime = r.AlarmTime,
                    ClaimedBy = r.ClaimedBy, Valley = r.Valley, Warned = r.Warned, Reached = r.Reached, ResponseSeconds = r.ResponseSeconds,
                });
            }

            foreach (var p in State.Pending)
            {
                s.Pending.Add(new PendingRescueSnapshot { Minutes = p.Minutes, Valley = p.Valley });
            }

            foreach (var c in State.Clinics)
            {
                s.Clinics.Add(new ClinicDaySnapshot { ClinicId = c.ClinicId, Patients = c.Patients, FeesTaler = c.FeesTaler });
            }

            return s;
        }

        /// <summary>Restores the patrol after the service buildings and visitors; an older save (null) has none.</summary>
        public void RestoreFrom(RescueSnapshot s)
        {
            State.Clear();
            if (s == null)
            {
                return;
            }

            State.NextPatrollerId = s.NextPatrollerId;
            State.NextRescueId = s.NextRescueId;
            State.LastWageDay = s.LastWageDay;
            State.StatsDay = s.StatsDay;
            State.RescuesToday = s.RescuesToday;
            State.ResponseSecondsToday = s.ResponseSecondsToday;
            foreach (var x in s.Patrollers ?? new System.Collections.Generic.List<PatrollerSnapshot>())
            {
                var station = _session.ServiceBuildings.Find(x.StationId);
                var heading = x.Heading;
                var home = station != null ? HomeOf(station, x.Spot, out heading) : F(x.Position);
                var p = new Patroller(x.Id, x.StationId, x.Spot, home, heading)
                {
                    Activity = Enum.TryParse<PatrollerActivity>(x.Activity, out var a) ? a : PatrollerActivity.Idle,
                    RescueId = x.RescueId, PatientVisitorId = x.PatientVisitorId, DestinationId = x.DestinationId,
                    Position = F(x.Position), Heading = x.Heading, RouteStart = F(x.RouteStart), Target = F(x.Target),
                    RemainingSeconds = x.RemainingSeconds,
                };
                State.Patrollers.Add(p);
                State.NextPatrollerId = Math.Max(State.NextPatrollerId, p.Id + 1);
            }

            foreach (var x in s.Rescues ?? new System.Collections.Generic.List<RescueRecordSnapshot>())
            {
                State.Rescues.Add(new Rescue
                {
                    Id = x.Id, VisitorId = x.VisitorId, Point = new float2(x.PointX, x.PointZ), SlopeId = x.SlopeId, AlarmTime = x.AlarmTime,
                    ClaimedBy = x.ClaimedBy, Valley = x.Valley, Warned = x.Warned, Reached = x.Reached, ResponseSeconds = x.ResponseSeconds,
                });
                State.NextRescueId = Math.Max(State.NextRescueId, x.Id + 1);
            }

            foreach (var x in s.Pending ?? new System.Collections.Generic.List<PendingRescueSnapshot>())
            {
                State.Pending.Add(new PendingRescue(x.Minutes, x.Valley));
            }

            foreach (var x in s.Clinics ?? new System.Collections.Generic.List<ClinicDaySnapshot>())
            {
                State.Clinics.Add(new ClinicDay { ClinicId = x.ClinicId, Patients = x.Patients, FeesTaler = x.FeesTaler });
            }
        }

        private static Vec3 V(float3 v) => new Vec3 { X = v.x, Y = v.y, Z = v.z };

        private static float3 F(Vec3 v) => v == null ? float3.zero : new float3(v.X, v.Y, v.Z);
    }
}
