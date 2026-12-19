using System;
using System.Collections.Generic;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Time;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>
    /// Lift inspections (game-play-lift-inspections design §1-§7): a safety certificate per lift that gates running,
    /// the acceptance inspection on build, the yearly round in October, expiry on 1 November, re-inspections after
    /// required work, major incidents and the fees. Pure and deterministic; owned by the <see cref="GameSession"/> next
    /// to <see cref="MaintenanceSystem"/>, which it asks for conditions and which tells it about breakdowns and
    /// finished work. Dates are the calendar's local dates; the daily step runs at 07:00 whatever the game speed.
    /// </summary>
    public sealed partial class InspectionSystem
    {
        /// <summary>The named random stream "lift-inspections".</summary>
        public const string StreamName = "lift-inspections";

        /// <summary>The fixed seed of a new game's inspection stream.</summary>
        public const uint InspectionSeed = 0x696E7370; // "insp"

        private const long Day = GameCalendar.SecondsPerDay;

        [Mogul.Simulation.Saving.NotSaved("The owning session, not state.")]
        private readonly GameSession _session;

        private readonly List<LiftCertificate> _certificates = new List<LiftCertificate>();
        private readonly Dictionary<int, LiftCertificate> _byId = new Dictionary<int, LiftCertificate>();

        /// <summary>The "lift-inspections" stream: one draw per inspection that is not failed outright.</summary>
        internal Unity.Mathematics.Random Stream = new Unity.Mathematics.Random(InspectionSeed);

        public InspectionSystem(GameSession session) => _session = session ?? throw new ArgumentNullException(nameof(session));

        /// <summary>The inspection stream's state, as saved in <c>RandomSnapshot.Streams</c>.</summary>
        public uint StreamState
        {
            get => Stream.state;
            set => Stream.state = value != 0 ? value : InspectionSeed;
        }

        /// <summary>The calendar year the 24 September reminder was last raised in; 0 before the first.</summary>
        public int ReminderYear { get; internal set; }

        /// <summary>
        /// How many riders are on a lift's line (a major incident needs at least one). The session's visitors by default;
        /// a hook for tests and scenarios without visitors.
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("A hook, the same in every game.")]
        public Func<int, int> RidersOnLine { get; set; }

        /// <summary>Raised with (lift id, kind) when a yearly, re-inspection or incident inspection passes.</summary>
        public event Action<int, InspectionKind> InspectionPassed;

        /// <summary>Raised with (lift id, required work) when an inspection fails.</summary>
        public event Action<int, RequiredWork> InspectionFailed;

        /// <summary>Raised with the lift id when a certificate expires on 1 November.</summary>
        public event Action<int> CertificateExpired;

        /// <summary>Raised with the lift id when a breakdown becomes a major incident.</summary>
        public event Action<int> MajorIncident;

        /// <summary>Raised once per season year on 24 September when a lift exists.</summary>
        public event Action ReminderDue;

        /// <summary>Every lift's certificate in ascending lift id, brought up to date with the built lifts.</summary>
        public IReadOnlyList<LiftCertificate> Certificates
        {
            get
            {
                Sync();
                return _certificates;
            }
        }

        /// <summary>The certificate of lift <paramref name="liftId"/>; null for an unknown id.</summary>
        public LiftCertificate CertificateOf(int liftId)
        {
            Sync();
            return _byId.TryGetValue(liftId, out var c) ? c : null;
        }

        /// <summary>Whether lift <paramref name="liftId"/> may run: a Valid certificate and no pending incident inspection.</summary>
        public bool MayRun(int liftId)
        {
            var c = CertificateOf(liftId);
            return c == null || c.State == CertificateState.Valid && !c.IncidentRaised;
        }

        /// <summary>Whether lift <paramref name="liftId"/>'s failed inspection still needs work that is not done.</summary>
        public bool HasOutstandingWork(int liftId) => CertificateOf(liftId)?.HasOutstandingWork ?? false;

        /// <summary>Drops lift <paramref name="liftId"/>'s certificate (a replaced lift: the next sync certifies the new one).</summary>
        public void Forget(int liftId)
        {
            if (_byId.TryGetValue(liftId, out var c))
            {
                _byId.Remove(liftId);
                _certificates.Remove(c);
            }
        }

        /// <summary>
        /// Certifies every lift that has no certificate: an acceptance inspection that passes, is free and is recorded,
        /// dated by the lift's build date (now when none is recorded); drops certificates of lifts that are gone.
        /// </summary>
        public void Sync()
        {
            var conditions = _session.Maintenance.Conditions;
            if (conditions.Count == _certificates.Count)
            {
                return;
            }

            for (var i = 0; i < conditions.Count; i++)
            {
                var id = conditions[i].LiftId;
                if (_byId.ContainsKey(id))
                {
                    continue;
                }

                var built = BuildDateOf(id) ?? _session.Calendar.GameSeconds;
                var c = new LiftCertificate(id) { State = CertificateState.Valid, BuiltAt = built, ExpiresAt = ExpiryAfterPass(built) };
                c.AddHistory(new InspectionRecord(built, InspectionKind.Acceptance, true, 0));
                Insert(c);
            }

            for (var i = _certificates.Count - 1; i >= 0; i--)
            {
                if (_session.Maintenance.State.Find(_certificates[i].LiftId) == null)
                {
                    _byId.Remove(_certificates[i].LiftId);
                    _certificates.RemoveAt(i);
                }
            }
        }

        internal void Insert(LiftCertificate c)
        {
            _byId[c.LiftId] = c;
            var at = 0;
            while (at < _certificates.Count && _certificates[at].LiftId < c.LiftId)
            {
                at++;
            }

            _certificates.Insert(at, c);
        }

        internal void Clear()
        {
            _certificates.Clear();
            _byId.Clear();
        }

        private long? BuildDateOf(int liftId) => _session.BuildDates.Of(new StructureRef(StructureKind.Lift, liftId));

        /// <summary>The build time used for the lift's age: the recorded build date, else when it was first certified.</summary>
        public long BuiltAtOf(LiftCertificate c) => BuildDateOf(c.LiftId) ?? c.BuiltAt;

        // ---- time helpers -------------------------------------------------------------------------------------

        private static long FloorDiv(long a, long b) => a >= 0 ? a / b : -((-a + b - 1) / b);

        private static long MarkerIndex(long gameSeconds, int hour) => FloorDiv(GameCalendar.LocalSeconds(gameSeconds) - hour * 3600L, Day);

        private static DateTime MarkerLocal(long index, int hour) => GameClockSettings.Epoch.AddSeconds(index * Day + hour * 3600L);

        /// <summary>The calendar game seconds of the local wall-clock time <paramref name="local"/> (not in the clock-change hour).</summary>
        public static long ToGameSeconds(DateTime local) =>
            (long)(local - GameClockSettings.Epoch).TotalSeconds - (GameCalendar.IsSummerTimeOn(local.Year, local.Month, local.Day) ? 3600L : 0L);

        /// <summary>
        /// When a certificate granted by a passed inspection at <paramref name="gameSeconds"/> ends (the first moment it no
        /// longer holds, 1 November 00:00): the 31 October of the season year, or of the next one for an inspection in October.
        /// </summary>
        public static long ExpiryAfterPass(long gameSeconds)
        {
            var d = GameCalendar.LocalDateTimeAt(gameSeconds);
            return ToGameSeconds(new DateTime(d.Month <= 9 ? d.Year : d.Year + 1, 11, 1));
        }

        /// <summary>The expiry an older save's lift gets: the 31 October that ends the season year of <paramref name="gameSeconds"/>.</summary>
        public static long ExpiryEndingSeasonYear(long gameSeconds)
        {
            var d = GameCalendar.LocalDateTimeAt(gameSeconds);
            return ToGameSeconds(new DateTime(d.Month <= 10 ? d.Year : d.Year + 1, 11, 1));
        }

        /// <summary>The first 07:00 that is at least <see cref="InspectionTable.BookingDelaySeconds"/> after <paramref name="triggerGameSeconds"/>.</summary>
        public static long NextBookingTime(long triggerGameSeconds)
        {
            var t = triggerGameSeconds + InspectionTable.BookingDelaySeconds;
            var local = GameCalendar.LocalSeconds(t);
            var index = MarkerIndex(t, InspectionTable.InspectionHour);
            if (local > index * Day + InspectionTable.InspectionHour * 3600L)
            {
                index++;
            }

            return ToGameSeconds(MarkerLocal(index, InspectionTable.InspectionHour));
        }

        // ---- stepping -----------------------------------------------------------------------------------------

        /// <summary>
        /// Advances inspections over one fixed step that took the calendar from <paramref name="fromGameSeconds"/> to
        /// <paramref name="toGameSeconds"/>: the major-incident check, expiry at 1 November 00:00, the 07:00 inspections
        /// and the 24 September 08:00 reminder.
        /// </summary>
        public void Step(long fromGameSeconds, long toGameSeconds)
        {
            Sync();
            if (toGameSeconds <= fromGameSeconds)
            {
                return;
            }

            CheckIncidents(toGameSeconds);
            for (var m = MarkerIndex(fromGameSeconds, 0) + 1; m <= MarkerIndex(toGameSeconds, 0); m++)
            {
                var date = MarkerLocal(m, 0);
                if (date.Month == 11 && date.Day == 1)
                {
                    ExpireAt(ToGameSeconds(date));
                }
            }

            const int hour = InspectionTable.InspectionHour;
            for (var m = MarkerIndex(fromGameSeconds, hour) + 1; m <= MarkerIndex(toGameSeconds, hour); m++)
            {
                RunDaily(ToGameSeconds(MarkerLocal(m, hour)), MarkerLocal(m, hour));
            }

            for (var m = MarkerIndex(fromGameSeconds, 8) + 1; m <= MarkerIndex(toGameSeconds, 8); m++)
            {
                var date = MarkerLocal(m, 8);
                if (date.Month == 9 && date.Day == 24 && ReminderYear != date.Year && _certificates.Count > 0)
                {
                    ReminderYear = date.Year;
                    ReminderDue?.Invoke();
                }
            }
        }

        /// <summary>Every certificate that ended on 31 October and was not renewed becomes Expired and its lift stops.</summary>
        private void ExpireAt(long now)
        {
            for (var i = 0; i < _certificates.Count; i++)
            {
                var c = _certificates[i];
                if (c.State == CertificateState.Expired || c.ExpiresAt > now)
                {
                    continue;
                }

                c.State = CertificateState.Expired;
                _session.Maintenance.ConditionOf(c.LiftId)?.Lift.Stop();
                Apply(c);
                CertificateExpired?.Invoke(c.LiftId);
            }
        }

        /// <summary>The 07:00 step: books the yearly inspections whose day is today, then runs what is due, in lift id order.</summary>
        private void RunDaily(long now, DateTime date)
        {
            if (date.Month == 10 && date.Day <= InspectionTable.YearlyDays)
            {
                var thisExpiry = ToGameSeconds(new DateTime(date.Year, 11, 1));
                for (var i = 0; i < _certificates.Count; i++)
                {
                    var c = _certificates[i];
                    if (c.State == CertificateState.Valid && !c.HasBooking && c.ExpiresAt == thisExpiry
                        && 1 + c.LiftId % InspectionTable.YearlyDays == date.Day)
                    {
                        Book(c, InspectionKind.Yearly, now);
                    }
                }
            }

            for (var i = 0; i < _certificates.Count; i++)
            {
                var c = _certificates[i];
                if (c.HasBooking && c.BookedAt <= now)
                {
                    RunInspection(c, c.BookedKind, now);
                }
            }
        }

        private static void Book(LiftCertificate c, InspectionKind kind, long at)
        {
            c.HasBooking = true;
            c.BookedKind = kind;
            c.BookedAt = at;
        }

        // ---- the inspection -----------------------------------------------------------------------------------

        /// <summary>
        /// What an inspection of lift <paramref name="liftId"/> would find at <paramref name="at"/> (default: now): the pass
        /// chance and each deduction as a finding (design §4). Null for an unknown lift.
        /// </summary>
        public InspectionAssessment Assess(int liftId, long? at = null)
        {
            var cert = CertificateOf(liftId);
            var c = _session.Maintenance.State.Find(liftId);
            if (cert == null || c == null)
            {
                return null;
            }

            var now = at ?? _session.Calendar.GameSeconds;
            var findings = new List<string>();
            var band = c.Band;
            if (band != ConditionBand.Good)
            {
                findings.Add("Condition " + (int)Math.Round(c.Percent) + " % (" + LiftWearTable.NameOf(band) + ")");
            }

            var broken = c.Status == LiftStatus.BrokenDown;
            if (broken)
            {
                findings.Add("Lift is broken down");
            }
            else if (c.Status == LiftStatus.ClosedForSafety)
            {
                findings.Add("Lift is closed for safety");
            }

            var built = BuiltAtOf(cert);
            var years = FullYears(built, now);
            var agePoints = Math.Min(InspectionTable.AgePointsMax, InspectionTable.AgePointsPerYear * years);
            if (agePoints > 0)
            {
                findings.Add("Lift is " + years + (years == 1 ? " year old" : " years old"));
            }

            var servicePoints = 0;
            var lastService = c.LastServicedAt ?? built;
            if (now - lastService > InspectionTable.NoServiceDays * Day)
            {
                servicePoints = InspectionTable.NoServicePoints;
                findings.Add("Not serviced in " + InspectionTable.NoServiceDays + " days");
            }

            var breakdowns = 0;
            for (var i = 0; i < cert.BreakdownTimes.Count; i++)
            {
                if (now - cert.BreakdownTimes[i] <= InspectionTable.BreakdownWindowDays * Day)
                {
                    breakdowns++;
                }
            }

            var breakdownPoints = Math.Min(InspectionTable.BreakdownPointsMax, InspectionTable.BreakdownPointsEach * breakdowns);
            if (breakdownPoints > 0)
            {
                findings.Add(breakdowns + (breakdowns == 1 ? " breakdown" : " breakdowns") + " in " + InspectionTable.BreakdownWindowDays + " days");
            }

            var chance = Math.Max(0, Math.Min(100, InspectionTable.BaseChance(band) - agePoints - servicePoints - breakdownPoints));
            var autoFail = band == ConditionBand.Critical || c.Status != LiftStatus.Running;
            return new InspectionAssessment(chance, autoFail, findings, broken ? RequiredWork.Repair : RequiredWork.FullService);
        }

        private static int FullYears(long from, long to)
        {
            var a = GameCalendar.LocalDateTimeAt(from);
            var b = GameCalendar.LocalDateTimeAt(to);
            var years = b.Year - a.Year;
            if (years > 0 && b < a.AddYears(years))
            {
                years--;
            }

            return Math.Max(0, years);
        }

        /// <summary>
        /// Runs an inspection of lift <paramref name="c"/> at <paramref name="now"/>: takes the fee, rolls (unless the lift
        /// fails outright), and passes or fails it. Returns whether it passed.
        /// </summary>
        public bool RunInspection(LiftCertificate c, InspectionKind kind, long now)
        {
            var condition = _session.Maintenance.State.Find(c.LiftId);
            var fee = kind == InspectionKind.Acceptance || condition == null ? 0L : InspectionTable.Fee(condition.Kind);
            if (fee > 0)
            {
                _session.Ledger.Book(fee, Mogul.Simulation.Economy.Finance.FinanceCategory.RunningCosts, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Lift, c.LiftId));
            }

            c.HasBooking = false;
            var a = Assess(c.LiftId, now);
            var passed = a != null && !a.AutoFail && Stream.NextFloat() * 100.0 < a.Chance;
            c.AddHistory(new InspectionRecord(now, kind, passed, fee));
            if (passed)
            {
                var wasBlocked = !MayRun(c.LiftId);
                c.State = CertificateState.Valid;
                c.ExpiresAt = ExpiryAfterPass(now);
                c.Findings.Clear();
                c.Work = RequiredWork.None;
                c.WorkDone = false;
                c.IncidentRaised = false;
                Apply(c);
                if (wasBlocked && condition != null && StartIfAllowed(condition))
                {
                    _session.Maintenance.NotifyBackInService(c.LiftId);
                }

                if (kind != InspectionKind.Acceptance)
                {
                    InspectionPassed?.Invoke(c.LiftId, kind);
                }

                return true;
            }

            Withdraw(c, a);
            InspectionFailed?.Invoke(c.LiftId, c.Work);
            return false;
        }

        private void Withdraw(LiftCertificate c, InspectionAssessment a)
        {
            c.State = CertificateState.Withdrawn;
            c.Findings.Clear();
            if (a != null)
            {
                c.Findings.AddRange(a.Findings);
            }

            if (c.Findings.Count == 0)
            {
                c.Findings.Add("Safety check not passed");
            }

            c.Work = a != null ? a.Work : RequiredWork.FullService;
            c.WorkDone = false;
            c.IncidentRaised = false;
            _session.Maintenance.State.Find(c.LiftId)?.Lift.Stop();
            Apply(c);
        }

        /// <summary>
        /// Withdraws lift <paramref name="liftId"/>'s certificate and books a re-inspection for the first 07:00 at least an
        /// hour from now, stopping the lift (the entry point lift upgrades and moves can call; design Risks). False when unknown.
        /// </summary>
        public bool WithdrawAndBook(int liftId)
        {
            var c = CertificateOf(liftId);
            if (c == null)
            {
                return false;
            }

            c.State = CertificateState.Withdrawn;
            c.Work = RequiredWork.None;
            c.WorkDone = true;
            c.IncidentRaised = false;
            Book(c, InspectionKind.Reinspection, NextBookingTime(_session.Calendar.GameSeconds));
            _session.Maintenance.State.Find(liftId)?.Lift.Stop();
            Apply(c);
            return true;
        }

        /// <summary>Starts the lift again when its status, certificate and works let it run; true when it was started.</summary>
        private bool StartIfAllowed(LiftCondition condition)
        {
            if (condition.Status != LiftStatus.Running || !MayRun(condition.LiftId) || _session.LiftWorks.HasWorks(condition.LiftId)
                || _session.IsClosedByPlayer(condition.LiftId) || condition.Lift.IsDriveOn)
            {
                return false;
            }

            condition.Lift.Start();
            return true;
        }

        /// <summary>Copies the certificate's outstanding work onto the lift's condition, which the mechanics read.</summary>
        internal void Apply(LiftCertificate c)
        {
            var condition = _session.Maintenance.State.Find(c.LiftId);
            if (condition != null)
            {
                condition.InspectionWorkOutstanding = c.HasOutstandingWork;
            }
        }

        // ---- breakdowns, major incidents and finished work ----------------------------------------------------

        /// <summary>Records a past breakdown of lift <paramref name="liftId"/> at <paramref name="gameSeconds"/> for the 90-day count: scenarios and tests.</summary>
        public void RecordBreakdown(int liftId, long gameSeconds) => CertificateOf(liftId)?.BreakdownTimes.Add(gameSeconds);

        /// <summary>A lift just broke down: remembers when, for the 90-day history and the major-incident check.</summary>
        internal void NoteBreakdown(int liftId)
        {
            var c = CertificateOf(liftId);
            if (c == null)
            {
                return;
            }

            var now = _session.Calendar.GameSeconds;
            c.BreakdownTimes.RemoveAll(t => now - t > InspectionTable.BreakdownWindowDays * Day);
            c.BreakdownTimes.Add(now);
            c.BreakdownStartedAt = now;
            c.IncidentChecked = false;
        }

        private void CheckIncidents(long now)
        {
            for (var i = 0; i < _certificates.Count; i++)
            {
                var c = _certificates[i];
                if (c.BreakdownStartedAt < 0 || c.IncidentChecked || now - c.BreakdownStartedAt < InspectionTable.IncidentHours * 3600L)
                {
                    continue;
                }

                c.IncidentChecked = true;
                var riders = RidersOnLine != null ? RidersOnLine(c.LiftId) : _session.RidersOn(c.LiftId);
                if (riders <= 0)
                {
                    continue;
                }

                c.IncidentRaised = true;
                _session.ResortValue.Reputation.ApplyPenalty(InspectionTable.IncidentReputationPenalty);
                MajorIncident?.Invoke(c.LiftId);
            }
        }

        /// <summary>
        /// A mechanic finished a service or repair on a lift: marks the required work done and books the re-inspection,
        /// or books the incident inspection after a major incident (design §5, §6).
        /// </summary>
        internal void OnWorkFinished(int liftId)
        {
            var c = CertificateOf(liftId);
            if (c == null)
            {
                return;
            }

            c.BreakdownStartedAt = -1;
            c.IncidentChecked = false;
            var now = _session.Calendar.GameSeconds;
            if (c.HasOutstandingWork)
            {
                c.WorkDone = true;
                Book(c, InspectionKind.Reinspection, NextBookingTime(now));
            }
            else if (c.IncidentRaised && !c.HasBooking)
            {
                Book(c, InspectionKind.Incident, NextBookingTime(now));
            }

            Apply(c);
        }
    }
}
