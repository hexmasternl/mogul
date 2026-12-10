using System.Collections.Generic;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Time;
using Unity.Mathematics;

namespace Mogul.Simulation.Grooming
{
    /// <summary>Saving and loading grooming (format 32, design §8).</summary>
    public sealed partial class GroomingSystem
    {
        private const string WinchKindId = "winch";
        private const string StandardKindId = "standard";

        public GroomingSnapshot Capture()
        {
            var s = new GroomingSnapshot();
            foreach (var g in Slopes)
            {
                s.Slopes.Add(new SlopeGroomingSnapshot
                {
                    SlopeId = g.SlopeId, BuiltOnDay = g.BuiltOnDay, GroomingOn = g.GroomingOn, LastGroomedDay = g.LastGroomedDay,
                    EverGroomed = g.EverGroomed, GroomedAtSeconds = g.GroomedAtSeconds,
                });
            }

            var keys = new List<(int GarageId, int Index)>(_kinds.Keys);
            keys.Sort();
            foreach (var key in keys)
            {
                s.Groomers.Add(new GroomerKindSnapshot { GarageId = key.GarageId, Index = key.Index, Kind = KindId(_kinds[key]) });
            }

            if (CurrentRun != null)
            {
                var r = CurrentRun;
                var run = new NightRunSnapshot { NightDay = r.NightDay, StartSeconds = r.StartSeconds, EndSeconds = r.EndSeconds, Skipped = new List<int>(r.SkippedSlopeIds) };
                foreach (var route in r.Routes)
                {
                    var g = route.Groomer;
                    var rs = new GroomerRouteSnapshot
                    {
                        GarageId = g.GarageId, Index = g.Index, Kind = KindId(g.Kind), Home = A(g.Home), ReadyAt = g.ReadyAtSeconds,
                        HomeBy = g.HomeBySeconds, ReturnStart = route.ReturnStartSeconds, HomeAt = route.HomeAtSeconds,
                    };
                    foreach (var leg in route.Legs)
                    {
                        rs.Legs.Add(new GroomingLegSnapshot
                        {
                            SlopeId = leg.SlopeId, Depart = leg.DepartSeconds, From = A(leg.From), Arrive = leg.ArriveSeconds,
                            End = leg.GroomEndSeconds, Start = A(leg.Start), Finish = A(leg.End),
                        });
                    }

                    run.Routes.Add(rs);
                }

                s.Run = run;
            }

            return s;
        }

        /// <summary>
        /// Restores grooming after the slopes and the calendar. <paramref name="s"/> null (a save from before format 32):
        /// every slope has grooming on, an unknown build date and last groomed on the loaded date; every groomer is standard.
        /// </summary>
        public void Restore(GroomingSnapshot s)
        {
            _slopes.Clear();
            _kinds.Clear();
            CurrentRun = null;
            var today = GameCalendar.DayIndexAt(_session.Calendar.GameSeconds);
            var records = new Dictionary<int, SlopeGroomingSnapshot>();
            if (s?.Slopes != null)
            {
                foreach (var r in s.Slopes)
                {
                    records[r.SlopeId] = r;
                }
            }

            foreach (var slope in _session.SlopeNetwork.Slopes)
            {
                if (records.TryGetValue(slope.Id, out var r))
                {
                    if (r.BuiltOnDay.HasValue)
                    {
                        slope.RecordBuiltOn(r.BuiltOnDay.Value);
                    }

                    _slopes[slope.Id] = new SlopeGrooming(slope.Id, r.BuiltOnDay, r.LastGroomedDay, r.GroomingOn)
                    {
                        EverGroomed = r.EverGroomed, GroomedAtSeconds = r.GroomedAtSeconds,
                    };
                }
                else
                {
                    _slopes[slope.Id] = new SlopeGrooming(slope.Id, slope.BuiltOnDay, today);
                }
            }

            if (s?.Groomers != null)
            {
                foreach (var g in s.Groomers)
                {
                    _kinds[(g.GarageId, g.Index)] = ParseKind(g.Kind);
                }
            }

            if (s?.Run != null)
            {
                var run = new NightGroomingRun(s.Run.NightDay, s.Run.StartSeconds, s.Run.EndSeconds);
                run.SkippedSlopeIds.AddRange(s.Run.Skipped ?? new List<int>());
                foreach (var rs in s.Run.Routes)
                {
                    var route = new GroomerRoute(new GroomerSlot(rs.GarageId, rs.Index, ParseKind(rs.Kind), F(rs.Home), rs.ReadyAt, rs.HomeBy))
                    {
                        ReturnStartSeconds = rs.ReturnStart, HomeAtSeconds = rs.HomeAt,
                    };
                    foreach (var l in rs.Legs)
                    {
                        route.Legs.Add(new GroomingLeg(l.SlopeId, l.Depart, F(l.From), l.Arrive, l.End, F(l.Start), F(l.Finish)));
                    }

                    run.Routes.Add(route);
                }

                CurrentRun = run;
            }
        }

        private static string KindId(GroomerKind kind) => kind == GroomerKind.Winch ? WinchKindId : StandardKindId;

        private static GroomerKind ParseKind(string id) => id == WinchKindId ? GroomerKind.Winch : GroomerKind.Standard;

        private static float[] A(float2 p) => new[] { p.x, p.y };

        private static float2 F(float[] a) => a != null && a.Length >= 2 ? new float2(a[0], a[1]) : float2.zero;
    }
}
