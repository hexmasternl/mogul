using System.Collections.Generic;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Time;
using Unity.Mathematics;

namespace Mogul.Simulation.Grooming
{
    /// <summary>Saving and loading grooming (format 32, design §8; drivers and shortfall flags from game-play-mechanic-pool; night results and shared lanes from format 42, game-play-grooming-order; the run report, candidate order and notified pairs from format 45, game-ui-grooming-run-report; defaults in older saves).</summary>
    public sealed partial class GroomingSystem
    {
        private const string WinchKindId = "winch";
        private const string StandardKindId = "standard";

        public GroomingSnapshot Capture()
        {
            var s = new GroomingSnapshot { GroomersLastNight = GroomersLastNight, DriversLastNight = DriversLastNight };
            foreach (var g in Slopes)
            {
                s.Slopes.Add(new SlopeGroomingSnapshot
                {
                    SlopeId = g.SlopeId, BuiltOnDay = g.BuiltOnDay, GroomingOn = g.GroomingOn, LastGroomedDay = g.LastGroomedDay,
                    EverGroomed = g.EverGroomed, GroomedAtSeconds = g.GroomedAtSeconds, MissedForLackOfDriver = g.LastNightResult == GroomingNightResult.NoDriver,
                    LastNightResult = g.LastNightResult == GroomingNightResult.None ? null : g.LastNightResult.ToString(),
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
                            End = leg.GroomEndSeconds, Start = A(leg.Start), Finish = A(leg.End), Lane = leg.Lane, LaneCount = leg.LaneCount,
                        });
                    }

                    run.Routes.Add(rs);
                }

                foreach (var d in _drivers)
                {
                    run.Drivers.Add(new GroomerDriverSnapshot
                    {
                        MechanicId = d.MechanicId, HomeGarageId = d.HomeGarageId, GarageId = d.GarageId, Index = d.Index, From = A(d.From),
                        GroomerHome = A(d.GroomerHome), MechanicHome = A(d.MechanicHome), RideIn = d.RideInSeconds, RideBack = d.RideBackSeconds,
                    });
                }

                run.Candidates = _pendingReport == null ? null : new List<int>(_pendingReport);
                s.Run = run;
            }

            var report = LastRunReport;
            if (report != null)
            {
                s.LastRunReport = new List<GroomingRunReportEntrySnapshot>(report.Entries.Count);
                foreach (var e in report.Entries)
                {
                    s.LastRunReport.Add(new GroomingRunReportEntrySnapshot { SlopeId = e.SlopeId, Result = e.Result.ToString() });
                }
            }

            foreach (var (slopeId, reason) in NotifiedFailures())
            {
                s.NotifiedFailures.Add(new NotifiedFailureSnapshot { SlopeId = slopeId, Reason = reason.ToString() });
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
            _syncedVersion = null;
            _kinds.Clear();
            CurrentRun = null;
            _drivers.Clear();
            _pendingReport = null;
            _lastRunReport = null;
            _notifiedFailures.Clear();
            GroomersLastNight = s?.GroomersLastNight ?? 0;
            DriversLastNight = s?.DriversLastNight ?? 0;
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
                        EverGroomed = r.EverGroomed, GroomedAtSeconds = r.GroomedAtSeconds, LastNightResult = ParseNightResult(r.LastNightResult, r.MissedForLackOfDriver),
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
                        route.Legs.Add(new GroomingLeg(l.SlopeId, l.Depart, F(l.From), l.Arrive, l.End, F(l.Start), F(l.Finish), l.Lane, l.LaneCount));
                    }

                    run.Routes.Add(route);
                }

                foreach (var d in s.Run.Drivers ?? new List<GroomerDriverSnapshot>())
                {
                    _drivers.Add(new GroomerDriver(d.MechanicId, d.HomeGarageId, d.GarageId, d.Index, F(d.From), F(d.GroomerHome), F(d.MechanicHome), d.RideIn, d.RideBack));
                }

                CurrentRun = run;
                _pendingReport = s.Run.Candidates == null ? null : new List<int>(s.Run.Candidates);
            }

            if (s?.LastRunReport != null)
            {
                var entries = new List<GroomingRunReportEntry>(s.LastRunReport.Count);
                foreach (var e in s.LastRunReport)
                {
                    entries.Add(new GroomingRunReportEntry(e.SlopeId, ParseNightResult(e.Result, false)));
                }

                _lastRunReport = new GroomingRunReport(entries);
            }

            foreach (var n in s?.NotifiedFailures ?? new List<NotifiedFailureSnapshot>())
            {
                var reason = ParseNightResult(n.Reason, false);
                if (IsNotifiable(reason))
                {
                    _notifiedFailures.Add((n.SlopeId, reason));
                }
            }
        }

        /// <summary>
        /// A saved night result by name; a save before format 42 has none, and a slope flagged missed for lack of a driver
        /// then loads with NoDriver (game-play-grooming-order design D7).
        /// </summary>
        private static GroomingNightResult ParseNightResult(string name, bool missedForLackOfDriver)
        {
            if (!string.IsNullOrEmpty(name) && System.Enum.TryParse<GroomingNightResult>(name, out var result) && System.Enum.IsDefined(typeof(GroomingNightResult), result))
            {
                return result;
            }

            return missedForLackOfDriver ? GroomingNightResult.NoDriver : GroomingNightResult.None;
        }

        private static string KindId(GroomerKind kind) => kind == GroomerKind.Winch ? WinchKindId : StandardKindId;

        private static GroomerKind ParseKind(string id) => id == WinchKindId ? GroomerKind.Winch : GroomerKind.Standard;

        private static float[] A(float2 p) => new[] { p.x, p.y };

        private static float2 F(float[] a) => a != null && a.Length >= 2 ? new float2(a[0], a[1]) : float2.zero;
    }
}
