using System;
using System.Collections.Generic;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;

namespace Mogul.Simulation.Rescue
{
    /// <summary>
    /// The ski patrol (game-play-ski-patrol-rescue design §1–§7): patrollers hired at rescue stations, the alarm and claiming
    /// by ground distance, the ride, treatment and hand-over, the valley rescue without patrol, response statistics, the
    /// nightly reputation penalty and the "still waiting" warning. Pure and deterministic; owned by the
    /// <see cref="GameSession"/>, which steps it once per fixed step with the calendar time the step covered. Unlike the
    /// mechanics, patrollers work through the night until every open rescue is handed over.
    /// </summary>
    public sealed partial class RescueSystem
    {
        /// <summary>The most patrollers one rescue station holds.</summary>
        public const int MaxPatrollersPerStation = 2;

        /// <summary>Wage per patroller per game day (Taler) in the shipped balance file; a session pays <see cref="WagePerDayTaler"/>.</summary>
        public static long WageTalerPerDay => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Rescue.PatrollerWagePerDayTaler;

        /// <summary>Wage per patroller per game day (Taler) from the session's balance file.</summary>
        public long WagePerDayTaler => _session.Balance.Rescue.PatrollerWagePerDayTaler;

        /// <summary>Snowmobile speed along the ground: 30 km/h in m per game second (as the mechanics).</summary>
        public const double RideSpeed = MaintenanceSystem.RideSpeed;

        public const double StepOffSeconds = MaintenanceSystem.StepOffSeconds;

        /// <summary>Treating and loading the injured visitor on the spot (10 game minutes).</summary>
        public const double TreatmentSeconds = 10 * 60;

        /// <summary>Handing the patient over at a medical centre or to the valley ambulance (5 game minutes).</summary>
        public const double HandOverSeconds = 5 * 60;

        /// <summary>The valley rescue reaches the injured visitor 60 game minutes after the alarm.</summary>
        public const long ValleyRescueSeconds = 60 * 60;

        /// <summary>Waiting this long without a patroller on the way raises the warning (20 game minutes).</summary>
        public const long WaitingWarningSeconds = 20 * 60;

        public const string WaitingTitle = "Injured skier still waiting";

        public const string NoPatrolMessage = "No ski patrol is available: the valley rescue takes an hour. Hire patrollers at a rescue station.";

        /// <summary>The drop-off strip of a medical centre, in the building frame (catalogue: z 4 … 8).</summary>
        public static readonly float2 ClinicDropOff = new float2(0f, 6f);

        /// <summary>The order hired patrollers take the station's spots: the included sled's spot first, then the snowmobile's.</summary>
        public static readonly int[] SpotOrder = { 1, 0 };

        [Mogul.Simulation.Saving.NotSaved("The owning session, not state.")]
        private readonly GameSession _session;

        [Mogul.Simulation.Saving.NotSaved("A service wired to the calendar; the day last paid is saved in State.LastWageDay.")]
        private IDayClock _dayClock;

        [Mogul.Simulation.Saving.NotSaved("A service wired to the ledger, not state.")]
        private IWageSink _wages;

        [Mogul.Simulation.Saving.NotSaved("A per-step cache of the built medical centres.")]
        private readonly List<VisitorClinic> _clinics = new List<VisitorClinic>();

        public RescueSystem(GameSession session) => _session = session ?? throw new ArgumentNullException(nameof(session));

        public RescueState State { get; } = new RescueState();

        /// <summary>When a new game day starts: the calendar's date by default. Tests may replace it.</summary>
        public IDayClock DayClock
        {
            get => _dayClock ??= new CalendarDayClock(_session.Calendar);
            set => _dayClock = value;
        }

        /// <summary>Where wages go: the session's ledger by default.</summary>
        public IWageSink Wages
        {
            get => _wages ??= new LedgerWageSink(_session.Ledger);
            set => _wages = value;
        }

        public IReadOnlyList<Patroller> Patrollers => State.Patrollers;

        public IReadOnlyList<Rescue> Rescues => State.Rescues;

        /// <summary>Raised with the patroller id after a hire and after a dismissal.</summary>
        public event Action<int> PatrollerHired;

        public event Action<int> PatrollerDismissed;

        /// <summary>Raised with the rescue when its visitor was handed over or taken away by the valley rescue.</summary>
        public event Action<Rescue> RescueCompleted;

        // --- medical centres -----------------------------------------------------------------------------------------

        /// <summary>The built medical centres at their drop-off strips, in ascending id.</summary>
        public IReadOnlyList<VisitorClinic> Clinics
        {
            get
            {
                _clinics.Clear();
                foreach (var b in _session.ServiceBuildings.All)
                {
                    if (b.Design.Kind == ServiceBuildingKind.MedicalCentre)
                    {
                        _clinics.Add(new VisitorClinic(b.Id, ServiceBuildingPlacement.ToWorld(b.Centre, b.YawDegrees, ClinicDropOff)));
                    }
                }

                return _clinics;
            }
        }

        /// <summary>The patients in treatment at medical centre <paramref name="clinicId"/> now.</summary>
        public int PatientsAt(int clinicId)
        {
            var n = 0;
            foreach (var v in _session.Visitors.Registry.All)
            {
                if (v.State == VisitorState.InTreatment && v.ClinicId == clinicId)
                {
                    n++;
                }
            }

            return n;
        }

        /// <summary>Medical centre <paramref name="clinicId"/>'s patients treated today and the fees booked (from lift opening).</summary>
        public (int Patients, long FeesTaler) ClinicToday(int clinicId)
        {
            var day = State.Clinics.Find(c => c.ClinicId == clinicId);
            return day == null ? (0, 0) : (day.Patients, day.FeesTaler);
        }

        /// <summary>The visitor system finished a treatment and booked its fee.</summary>
        public void OnTreatmentFinished(Visitor v, int clinicId, InjurySeverity severity, long fee, long time)
        {
            RollStats(time);
            var day = State.ClinicDayOf(clinicId);
            day.Patients++;
            day.FeesTaler += fee;
        }

        // --- statistics ----------------------------------------------------------------------------------------------

        /// <summary>Today's rescues reached (by a patroller or the valley rescue), from lift opening.</summary>
        public int RescuesToday => State.RescuesToday;

        /// <summary>Today's average response time in whole minutes; null without a rescue today.</summary>
        public int? AverageResponseMinutesToday =>
            State.RescuesToday == 0 ? (int?)null : (int)Math.Round(State.ResponseSecondsToday / State.RescuesToday / 60.0, MidpointRounding.AwayFromZero);

        /// <summary>Rescues waiting for a patroller (none on the way), valley rescues not included.</summary>
        public int WaitingRescues
        {
            get
            {
                var n = 0;
                foreach (var r in State.Rescues)
                {
                    n += !r.Valley && r.ClaimedBy == 0 ? 1 : 0;
                }

                return n;
            }
        }

        /// <summary>Tonight's reputation loss of today's slow rescues, taken once (the night's update calls it).</summary>
        public double TakeNightPenalty()
        {
            var p = RescuePenalty.For(State.Pending);
            State.Pending.Clear();
            return p;
        }

        private double OpenHour => _session.Visitors.Tuning?.LiftHours?.OpenHour ?? 9.0;

        /// <summary>Today's statistics start again once the lifts have opened on a new day.</summary>
        private void RollStats(long now)
        {
            var day = VisitorSystem.DayOf(now);
            var opened = now >= VisitorSystem.At(day, OpenHour) ? day : day - 1;
            if (State.StatsDay == opened)
            {
                return;
            }

            State.StatsDay = opened;
            State.RescuesToday = 0;
            State.ResponseSecondsToday = 0;
            State.Clinics.Clear();
        }

        private void RecordResponse(Rescue r, double reachedAt)
        {
            r.Reached = true;
            r.ResponseSeconds = Math.Max(0.0, reachedAt - r.AlarmTime);
            RollStats((long)reachedAt);
            State.RescuesToday++;
            State.ResponseSecondsToday += r.ResponseSeconds;
            State.Pending.Add(new PendingRescue(r.ResponseSeconds / 60.0, r.Valley));
        }

        // --- the step ------------------------------------------------------------------------------------------------

        /// <summary>
        /// Advances the patrol over one fixed step from <paramref name="fromGameSeconds"/> to <paramref name="toGameSeconds"/>
        /// (calendar time, the night included): wages, patrollers, valley rescues and the waiting warnings.
        /// </summary>
        public void Step(long fromGameSeconds, long toGameSeconds)
        {
            PayWagesForNewDays();
            RollStats(toGameSeconds);
            RefreshHomes();
            DropLost();
            if (toGameSeconds <= fromGameSeconds)
            {
                return;
            }

            var dt = toGameSeconds - fromGameSeconds;
            var patrollers = State.Patrollers;
            for (var i = 0; i < patrollers.Count; i++)
            {
                Advance(patrollers[i], fromGameSeconds, dt);
            }

            AssignWaiting();
            StepValley(toGameSeconds);
            Warn(toGameSeconds);
            CarryPatients();
        }

        /// <summary>
        /// Homes follow a moved station; a patroller whose station is gone (demolished) is dismissed with it.
        /// </summary>
        private void RefreshHomes()
        {
            for (var i = State.Patrollers.Count - 1; i >= 0; i--)
            {
                var p = State.Patrollers[i];
                var station = _session.ServiceBuildings.Find(p.StationId);
                if (station == null || station.Design.Kind != ServiceBuildingKind.RescueStation)
                {
                    Dismiss(p.Id);
                    continue;
                }

                p.Home = HomeOf(station, p.Spot, out var heading);
                p.HomeHeading = heading;
                if (p.Activity == PatrollerActivity.Idle)
                {
                    p.Position = p.Home;
                    p.Heading = heading;
                }
            }
        }

        /// <summary>Rescues whose visitor is no longer lying out or on a sled (left with their group at night) are closed.</summary>
        private void DropLost()
        {
            for (var i = State.Rescues.Count - 1; i >= 0; i--)
            {
                var r = State.Rescues[i];
                var v = _session.Visitors.Registry.Find(r.VisitorId);
                if (v != null && (v.State == VisitorState.Injured || v.State == VisitorState.Carried))
                {
                    continue;
                }

                var p = r.ClaimedBy != 0 ? State.FindPatroller(r.ClaimedBy) : null;
                if (p != null && p.RescueId == r.Id && p.PatientVisitorId < 0)
                {
                    p.RescueId = 0;
                    if (p.Activity != PatrollerActivity.Idle && p.Activity != PatrollerActivity.Returning)
                    {
                        StartRide(p, p.Home.xz, PatrollerActivity.Returning);
                    }
                }

                if (p == null || p.PatientVisitorId < 0)
                {
                    State.Rescues.RemoveAt(i);
                }
            }
        }

        /// <summary>Free patrollers take the waiting rescues (a hire, a dismissal that reopened one), each the nearest to them.</summary>
        private void AssignWaiting()
        {
            foreach (var p in State.Patrollers)
            {
                if (p.IsFree && p.RescueId == 0)
                {
                    var r = NearestWaiting(p);
                    if (r == null)
                    {
                        return;
                    }

                    Claim(p, r);
                }
            }
        }

        private void StepValley(long now)
        {
            for (var i = 0; i < State.Rescues.Count; i++)
            {
                var r = State.Rescues[i];
                if (!r.Valley || now < r.AlarmTime + ValleyRescueSeconds)
                {
                    continue;
                }

                RecordResponse(r, r.AlarmTime + ValleyRescueSeconds);
                _session.Visitors.TakeAway(_session.Visitors.Registry.Find(r.VisitorId), r.AlarmTime + ValleyRescueSeconds);
                State.Rescues.RemoveAt(i--);
                RescueCompleted?.Invoke(r);
            }
        }

        private void Warn(long now)
        {
            foreach (var r in State.Rescues)
            {
                if (r.Valley || r.Warned || r.ClaimedBy != 0 || now - r.AlarmTime < WaitingWarningSeconds)
                {
                    continue;
                }

                r.Warned = true;
                _session.Visitors.RaiseFor(NotificationSeverity.Warning, WaitingTitle,
                    "Every patroller is busy. Hire another patroller at a rescue station.", now, r.Point);
            }
        }

        /// <summary>A visitor on a sled goes where the patroller goes.</summary>
        private void CarryPatients()
        {
            foreach (var p in State.Patrollers)
            {
                if (p.PatientVisitorId >= 0 && _session.Visitors.Registry.Find(p.PatientVisitorId) is { State: VisitorState.Carried } v)
                {
                    v.Position = p.Position.xz;
                }
            }
        }

        // --- the alarm -----------------------------------------------------------------------------------------------

        /// <summary>
        /// A visitor was moderately injured on slope <paramref name="slopeId"/> at <paramref name="time"/> (visitor-injuries
        /// "Moderate injury"): the nearest free patroller claims the rescue; with no patroller employed the valley rescue takes it.
        /// </summary>
        public void Alarm(Visitor v, int slopeId, long time)
        {
            if (v == null)
            {
                return;
            }

            var r = new Rescue { Id = State.NextRescueId++, VisitorId = v.Id, Point = v.Position, SlopeId = slopeId, AlarmTime = time };
            State.Rescues.Add(r);
            var title = "Skier injured on " + _session.Visitors.SlopeName(slopeId);
            if (State.Patrollers.Count == 0)
            {
                r.Valley = true;
                _session.Visitors.RaiseFor(NotificationSeverity.Warning, title, NoPatrolMessage, time, r.Point);
                return;
            }

            var p = NearestFree(r.Point);
            if (p != null)
            {
                Claim(p, r);
            }

            _session.Visitors.RaiseFor(NotificationSeverity.Info, title,
                p != null ? "The ski patrol is on its way." : "The ski patrol comes as soon as a patroller is free.", time, r.Point);
        }

        private double GroundDistance(float3 from, float2 to) => new TerrainRoute(_session.Field, from.xz, to).Length;

        private Patroller NearestFree(float2 point)
        {
            Patroller best = null;
            var bestD = double.MaxValue;
            foreach (var p in State.Patrollers)
            {
                if (!p.IsFree || p.RescueId != 0)
                {
                    continue;
                }

                var d = GroundDistance(p.Position, point);
                if (d < bestD)
                {
                    bestD = d;
                    best = p;
                }
            }

            return best;
        }

        /// <summary>The waiting (unclaimed, not valley) rescue nearest to <paramref name="p"/>; ties by alarm time, then id.</summary>
        private Rescue NearestWaiting(Patroller p)
        {
            Rescue best = null;
            var bestD = double.MaxValue;
            foreach (var r in State.Rescues)
            {
                if (r.Valley || r.ClaimedBy != 0)
                {
                    continue;
                }

                var d = GroundDistance(p.Position, r.Point);
                if (d < bestD - 1e-6 || (Math.Abs(d - bestD) <= 1e-6 && best != null && (r.AlarmTime < best.AlarmTime || (r.AlarmTime == best.AlarmTime && r.Id < best.Id))))
                {
                    bestD = d;
                    best = r;
                }
            }

            return best;
        }

        private void Claim(Patroller p, Rescue r)
        {
            r.ClaimedBy = p.Id;
            p.RescueId = r.Id;
            StartRide(p, StopNear(p.Position.xz, r.Point), PatrollerActivity.RidingToVictim);
        }

        /// <summary>How far short of the injured visitor the snowmobile stops (m), so the patient lies clear of it.</summary>
        public const float StopShort = 2.5f;

        /// <summary>How far to the left of its line the snowmobile stops (m): the patient lies ahead on its right.</summary>
        public const float StopLeft = 1.5f;

        /// <summary>
        /// Where a patroller riding from <paramref name="from"/> stops for a patient at <paramref name="point"/>:
        /// <see cref="StopShort"/> before and <see cref="StopLeft"/> to the left, so the medic steps off between the
        /// snowmobile and the patient (design review); right at the point for a ride shorter than that.
        /// </summary>
        public static float2 StopNear(float2 from, float2 point)
        {
            var delta = point - from;
            var length = math.length(delta);
            if (length < StopShort + 1f)
            {
                return point;
            }

            var forward = delta / length;
            var left = new float2(-forward.y, forward.x);
            return point - forward * StopShort + left * StopLeft;
        }

        // --- the round -----------------------------------------------------------------------------------------------

        private void Advance(Patroller p, long from, double dt)
        {
            var t = (double)from;
            var guard = 0;
            while (dt > 0 && guard++ < 32)
            {
                if (p.Activity == PatrollerActivity.Idle)
                {
                    return;
                }

                if (dt < p.RemainingSeconds)
                {
                    p.RemainingSeconds -= dt;
                    if (p.IsRiding)
                    {
                        var route = RouteOf(p);
                        p.Position = route.PointAt(route.Length - p.RemainingSeconds * RideSpeed);
                    }

                    return;
                }

                dt -= p.RemainingSeconds;
                t += p.RemainingSeconds;
                p.RemainingSeconds = 0;
                Finish(p, t);
            }
        }

        private void Finish(Patroller p, double t)
        {
            var r = p.RescueId != 0 ? State.FindRescue(p.RescueId) : null;
            switch (p.Activity)
            {
                case PatrollerActivity.RidingToVictim:
                    p.Position = RouteOf(p).End;
                    if (r != null && !r.Reached)
                    {
                        RecordResponse(r, t); // the response time ends when the patroller reaches the visitor
                    }

                    Begin(p, PatrollerActivity.SteppingOff, StepOffSeconds);
                    break;
                case PatrollerActivity.SteppingOff:
                    Begin(p, PatrollerActivity.Treating, TreatmentSeconds);
                    break;
                case PatrollerActivity.Treating:
                    var v = r != null ? _session.Visitors.Registry.Find(r.VisitorId) : null;
                    if (v != null && v.State == VisitorState.Injured)
                    {
                        _session.Visitors.PickUp(v);
                        p.PatientVisitorId = v.Id;
                    }

                    Begin(p, PatrollerActivity.SteppingOn, StepOffSeconds);
                    break;
                case PatrollerActivity.SteppingOn:
                    if (p.PatientVisitorId < 0)
                    {
                        Release(p);
                        if (r != null)
                        {
                            State.Rescues.Remove(r); // the visitor is gone (left with their group)
                        }

                        GoOnOrReturn(p);
                        break;
                    }

                    var dest = NearestClinic(p.Position, out var at);
                    p.DestinationId = dest;
                    StartRide(p, dest != 0 ? at : p.Home.xz, PatrollerActivity.RidingDown);
                    break;
                case PatrollerActivity.RidingDown:
                    p.Position = RouteOf(p).End;
                    Begin(p, PatrollerActivity.HandingOver, HandOverSeconds);
                    break;
                case PatrollerActivity.HandingOver:
                    HandOver(p, r, (long)Math.Floor(t));
                    GoOnOrReturn(p);
                    break;
                case PatrollerActivity.Returning:
                    p.Activity = PatrollerActivity.Idle;
                    p.Position = p.Home;
                    p.Heading = p.HomeHeading;
                    p.RouteStart = p.Home;
                    p.Target = p.Home;
                    p.Route = null;
                    p.RemainingSeconds = 0;
                    break;
            }
        }

        private static void Begin(Patroller p, PatrollerActivity activity, double seconds)
        {
            p.Activity = activity;
            p.RemainingSeconds = seconds;
        }

        private void HandOver(Patroller p, Rescue r, long now)
        {
            var v = _session.Visitors.Registry.Find(p.PatientVisitorId);
            var clinic = p.DestinationId != 0 ? _session.ServiceBuildings.Find(p.DestinationId) : null;
            if (v != null)
            {
                if (clinic != null)
                {
                    _session.Visitors.Admit(v, clinic.Id, ServiceBuildingPlacement.ToWorld(clinic.Centre, clinic.YawDegrees, ClinicDropOff), now);
                }
                else
                {
                    _session.Visitors.TakeAway(v, now); // the valley ambulance at the station
                }
            }

            p.PatientVisitorId = -1;
            p.DestinationId = 0;
            if (r != null)
            {
                State.Rescues.Remove(r);
                RescueCompleted?.Invoke(r);
            }

            p.RescueId = 0;
        }

        /// <summary>After a hand-over (or a lost patient): the nearest waiting rescue, else back to the station.</summary>
        private void GoOnOrReturn(Patroller p)
        {
            var next = NearestWaiting(p);
            if (next != null)
            {
                Claim(p, next);
            }
            else
            {
                StartRide(p, p.Home.xz, PatrollerActivity.Returning);
            }
        }

        /// <summary>The nearest built medical centre by ground distance from <paramref name="from"/>; 0 without one.</summary>
        private int NearestClinic(float3 from, out float2 at)
        {
            at = default;
            var best = 0;
            var bestD = double.MaxValue;
            foreach (var c in Clinics)
            {
                var d = GroundDistance(from, c.Position);
                if (d < bestD)
                {
                    bestD = d;
                    best = c.Id;
                    at = c.Position;
                }
            }

            return best;
        }

        private void StartRide(Patroller p, float2 target, PatrollerActivity activity)
        {
            var route = new TerrainRoute(_session.Field, p.Position.xz, target);
            p.Route = route;
            p.Position = route.Start;
            p.RouteStart = route.Start;
            p.Target = route.End;
            p.Heading = route.Heading;
            p.Activity = activity;
            p.RemainingSeconds = route.Length / RideSpeed;
        }

        private TerrainRoute RouteOf(Patroller p) => p.Route ??= new TerrainRoute(_session.Field, p.RouteStart.xz, p.Target.xz);

        /// <summary>Where <paramref name="p"/> will be <paramref name="seconds"/> further on (for drawing).</summary>
        public float3 PositionAhead(Patroller p, double seconds)
        {
            if (!p.IsRiding)
            {
                return p.Position;
            }

            var route = RouteOf(p);
            var left = Math.Max(0.0, p.RemainingSeconds - seconds);
            return route.PointAt(route.Length - left * RideSpeed);
        }

        /// <summary>"At the station", "Riding to &lt;slope&gt;", "Treating a skier on &lt;slope&gt;", "Bringing a skier to &lt;medical centre&gt;", "Handing over" or "Returning" (object-details-panel).</summary>
        public string ActivityText(Patroller p)
        {
            var slope = State.FindRescue(p.RescueId) is { } r ? _session.Visitors.SlopeName(r.SlopeId) : "a slope";
            var to = p.DestinationId != 0 ? _session.ServiceBuildings.Find(p.DestinationId)?.Design.Name ?? "the medical centre" : "the station";
            return p.Activity switch
            {
                PatrollerActivity.Idle => "At the station",
                PatrollerActivity.RidingToVictim => "Riding to " + slope,
                PatrollerActivity.SteppingOff or PatrollerActivity.Treating => "Treating a skier on " + slope,
                PatrollerActivity.SteppingOn when p.PatientVisitorId >= 0 => "Treating a skier on " + slope,
                PatrollerActivity.RidingDown => "Bringing a skier to " + to,
                PatrollerActivity.HandingOver => "Handing over",
                _ => "Returning",
            };
        }

        // --- hiring --------------------------------------------------------------------------------------------------

        /// <summary>The patrollers based at rescue station <paramref name="stationId"/>.</summary>
        public int PatrollersAt(int stationId)
        {
            var n = 0;
            foreach (var p in State.Patrollers)
            {
                n += p.StationId == stationId ? 1 : 0;
            }

            return n;
        }

        public bool CanHire(int stationId)
        {
            var station = _session.ServiceBuildings.Find(stationId);
            return station != null && station.Design.Kind == ServiceBuildingKind.RescueStation && PatrollersAt(stationId) < MaxPatrollersPerStation;
        }

        /// <summary>
        /// Hires a patroller at rescue station <paramref name="stationId"/> (ski-patrol "Hiring a patroller"): their sled takes
        /// the included sled's spot first, then the snowmobile's; the first day's wage is paid now. Null at a full station.
        /// </summary>
        public Patroller Hire(int stationId)
        {
            if (!CanHire(stationId))
            {
                return null;
            }

            var station = _session.ServiceBuildings.Find(stationId);
            var spot = -1;
            foreach (var s in SpotOrder)
            {
                if (State.Patrollers.Find(p => p.StationId == stationId && p.Spot == s) == null)
                {
                    spot = s;
                    break;
                }
            }

            var home = HomeOf(station, spot, out var heading);
            var patroller = new Patroller(State.NextPatrollerId++, stationId, spot, home, heading);
            State.Patrollers.Add(patroller);
            Wages.PayWages(WagePerDayTaler);
            PatrollerHired?.Invoke(patroller.Id);
            return patroller;
        }

        /// <summary>
        /// Dismisses patroller <paramref name="patrollerId"/> with their sled at once (ski-patrol "Dismissing a patroller"): the
        /// rescue they had opens again with its alarm time, and a patient on the sled is put down where the patroller is.
        /// </summary>
        public bool Dismiss(int patrollerId)
        {
            var p = State.FindPatroller(patrollerId);
            if (p == null)
            {
                return false;
            }

            if (p.PatientVisitorId >= 0)
            {
                var v = _session.Visitors.Registry.Find(p.PatientVisitorId);
                _session.Visitors.PutDown(v, p.Position.xz);
                if (State.FindRescue(p.RescueId) is { } carried && v != null)
                {
                    carried.Point = v.Position;
                }
            }

            Release(p);
            State.Patrollers.Remove(p);
            PatrollerDismissed?.Invoke(patrollerId);
            return true;
        }

        private void Release(Patroller p)
        {
            if (State.FindRescue(p.RescueId) is { } r && r.ClaimedBy == p.Id)
            {
                r.ClaimedBy = 0;
            }

            p.RescueId = 0;
            p.PatientVisitorId = -1;
            p.DestinationId = 0;
        }

        private static float3 HomeOf(BuiltServiceBuilding station, int spot, out float heading)
        {
            var p = station.SpotPosition(spot, out heading);
            return new float3(p.x, station.FloorAltitude, p.y);
        }

        /// <summary>Pays every employed patroller's wage once for each game day that started since the last step.</summary>
        private void PayWagesForNewDays()
        {
            var day = DayClock.DayIndex;
            if (State.LastWageDay < 0)
            {
                State.LastWageDay = day;
                return;
            }

            if (day <= State.LastWageDay)
            {
                return;
            }

            var days = day - State.LastWageDay;
            State.LastWageDay = day;
            if (State.Patrollers.Count > 0)
            {
                Wages.PayWages(days * State.Patrollers.Count * WagePerDayTaler);
            }
        }
    }
}
