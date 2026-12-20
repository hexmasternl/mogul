using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>A built medical centre as the visitors see it: where minor injuries walk to (game-play-ski-patrol-rescue design §3).</summary>
    public readonly struct VisitorClinic
    {
        public VisitorClinic(int id, float2 position)
        {
            Id = id;
            Position = position;
        }

        public int Id { get; }

        public float2 Position { get; }
    }

    /// <summary>A world with medical centres (game-play-ski-patrol-rescue); a world without one sends the injured home.</summary>
    public interface IClinicWorld
    {
        IReadOnlyList<VisitorClinic> MedicalCentres { get; }
    }

    /// <summary>
    /// Injuries and treatment of the visitors (game-play-ski-patrol-rescue design §3, §4): one roll per slope run on its own
    /// random stream, the minor injury's slow run and walk to the medical centre, the moderate injury's stop at the injury
    /// point with the alarm, the treatment with its fee, and the early end of the stay. The ski patrol itself lives in
    /// <c>RescueSystem</c>, which moves injured visitors through <see cref="PickUp"/>, <see cref="Admit"/> and <see cref="TakeAway"/>.
    /// </summary>
    public sealed partial class VisitorSystem
    {
        public const uint DefaultInjurySeed = 0x5EED1A7Eu;

        /// <summary>Treatment of a moderate injury (2 game hours) and of a minor walk-in (30 game minutes).</summary>
        public const long ModerateTreatmentSeconds = 2 * 3600;

        public const long MinorTreatmentSeconds = 30 * 60;

        /// <summary>The insurance fee booked when a treatment ends (medical-treatment "Insurance fee").</summary>
        public static long ModerateFeeTaler => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Rescue.ModerateTreatmentFeeTaler;

        public static long MinorFeeTaler => Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Rescue.MinorTreatmentFeeTaler;

        /// <summary>The fees this run books (the session's balance file; the shipped numbers by default).</summary>
        [field: Mogul.Simulation.Saving.NotSaved("Set by the session from its balance file; not state.")]
        public Mogul.Simulation.Economy.RescueBalance TreatmentFees { get; set; } = Mogul.Simulation.Economy.RescueBalance.Default;

        private const byte ToClinic = 12;

        private Unity.Mathematics.Random _injuryRandom = new Unity.Mathematics.Random(DefaultInjurySeed);

        /// <summary>The injury numbers; a rule.</summary>
        [field: Mogul.Simulation.Saving.NotSaved("A rule (tuning), the same in every game.")]
        public InjuryTuning InjuryTuning { get; set; } = new InjuryTuning();

        /// <summary>Snowfall, avalanche danger and surface per slope; calm without a game.</summary>
        [field: Mogul.Simulation.Saving.NotSaved("Wired by the session to the weather; not state.")]
        public IInjuryConditions InjuryConditions { get; set; } = CalmInjuryConditions.Instance;

        /// <summary>
        /// Whether a ski patrol system answers the alarms (set by the session). Without one, visitors still lying injured at
        /// night are put home with the others.
        /// </summary>
        [field: Mogul.Simulation.Saving.NotSaved("Set by the session when it wires the rescue system.")]
        public bool RescueAttached { get; set; }

        /// <summary>Injury rolls made since this system was created (a diagnostic for tests and calibration).</summary>
        [field: Mogul.Simulation.Saving.NotSaved("A diagnostic count within one run.")]
        public long InjuryRolls { get; private set; }

        /// <summary>The sum of the chances of every roll made (the expected number of injuries; calibration).</summary>
        [field: Mogul.Simulation.Saving.NotSaved("A diagnostic sum within one run.")]
        public double InjuryChanceTotal { get; private set; }

        /// <summary>Today's minor injuries, from lift opening (visitor-injuries "Injury statistics").</summary>
        public int MinorInjuriesToday { get; set; }

        /// <summary>Today's moderate injuries, from lift opening.</summary>
        public int ModerateInjuriesToday { get; set; }

        /// <summary>Raised with (visitor, slope id, time) when a visitor is moderately injured: the alarm.</summary>
        public event Action<Visitor, int, long> ModerateInjury;

        /// <summary>Raised with (visitor, severity, slope id) when a visitor is injured, minor or moderate.</summary>
        public event Action<Visitor, InjurySeverity, int> InjuryHappened;

        /// <summary>Raised with (visitor, medical centre id, severity, fee, time) when a treatment ends and its fee is booked.</summary>
        public event Action<Visitor, int, InjurySeverity, long, long> TreatmentFinished;

        internal ref Unity.Mathematics.Random InjuryRandom => ref _injuryRandom;

        /// <summary>The name of slope <paramref name="slopeId"/> as the player knows it.</summary>
        public string SlopeName(int slopeId) => SubjectName(ThoughtSubjectKind.Slope, slopeId);

        /// <summary>The one roll at the start of a run (visitor-injuries "Injury roll per slope run").</summary>
        private void RollInjury(Visitor v, NetworkEdge e)
        {
            v.PendingInjury = InjurySeverity.None;
            v.InjuryAt = -1f;
            if (v.Injury != InjurySeverity.None || !_network.Slopes.TryGetValue(e.RefId, out var slope))
            {
                return; // already hurt today: no second injury
            }

            var chance = InjuryModel.Chance(v.Skill, e.Colour, e.RefId, InjuryConditions, InjuryTuning);
            InjuryRolls++;
            InjuryChanceTotal += chance;
            var severity = InjuryModel.Roll(chance, ref _injuryRandom, InjuryTuning, out var fraction);
            if (severity == InjurySeverity.None)
            {
                return;
            }

            v.PendingInjury = severity;
            v.InjuryAt = math.lerp(v.Along, slope.OfficialEnd, fraction);
        }

        /// <summary>
        /// The skier has reached their pending injury point on <paramref name="slope"/>: a minor injury slows them for the
        /// rest of the run; a moderate one stops them there. True when they stopped.
        /// </summary>
        private bool ReachInjury(Visitor v, SourceSlope slope, int slopeId, long t)
        {
            var severity = v.PendingInjury;
            v.PendingInjury = InjurySeverity.None;
            if (severity == InjurySeverity.Minor)
            {
                v.Injury = InjurySeverity.Minor;
                v.InjuryAt = -1f;
                MinorInjuriesToday++;
                InjuryHappened?.Invoke(v, InjurySeverity.Minor, slopeId);
                return false;
            }

            v.Along = v.InjuryAt;
            var p = slope.PointAt(v.Along, out var dir);
            v.Position = p + new float2(-dir.y, dir.x) * (v.Offset * slope.HalfWidth * Tuning.SkiSpread);
            Injure(v, slopeId, t);
            return true;
        }

        /// <summary>A moderate injury where the visitor is now: they lie there, the group stops for the day, the alarm goes off.</summary>
        private void Injure(Visitor v, int slopeId, long t)
        {
            LeaveCarrier(v);
            LeaveQueue(v);
            ClearStuck(v);
            v.Injury = InjurySeverity.Moderate;
            v.PendingInjury = InjurySeverity.None;
            v.InjuryAt = -1f;
            v.InjurySlopeId = slopeId;
            v.State = VisitorState.Injured;
            v.Edge = v.Node = -1;
            v.Route.Clear();
            v.NoWaySince = double.NaN;
            ModerateInjuriesToday++;
            StopGroupForToday(v, t);
            InjuryHappened?.Invoke(v, InjurySeverity.Moderate, slopeId);
            ModerateInjury?.Invoke(v, slopeId, t);
        }

        /// <summary>
        /// "Injure a visitor" (debug): a moderate injury for a random skier where they are now. False when nobody skis.
        /// </summary>
        public bool InjureRandomSkier(long now)
        {
            var skiers = new List<Visitor>();
            foreach (var v in Registry.All)
            {
                if (v.State == VisitorState.Skiing && _network.Edge(v.Edge) != null)
                {
                    skiers.Add(v);
                }
            }

            if (skiers.Count == 0)
            {
                return false;
            }

            var pick = skiers[_injuryRandom.NextInt(skiers.Count)];
            Injure(pick, _network.Edge(pick.Edge).RefId, now);
            return true;
        }

        /// <summary>Gives visitor <paramref name="visitorId"/>, skiing now, a moderate injury where they are (tests and tools). False otherwise.</summary>
        public bool InjureNow(int visitorId, long now)
        {
            var v = Registry.Find(visitorId);
            var e = v != null && v.State == VisitorState.Skiing ? _network.Edge(v.Edge) : null;
            if (e == null)
            {
                return false;
            }

            Injure(v, e.RefId, now);
            return true;
        }

        /// <summary>The other members stop joining lift queues and head home as at the end of the ski day (visitor-injuries "Group stops").</summary>
        private void StopGroupForToday(Visitor v, long t)
        {
            var day = DayOf(t);
            var group = Registry.FindGroup(v.GroupId);
            if (group == null)
            {
                v.DayEndedDay = day;
                return;
            }

            foreach (var id in group.Members)
            {
                var m = Registry.Find(id);
                if (m != null)
                {
                    m.DayEndedDay = day;
                }
            }
        }

        /// <summary>The minor-injured skier reached the end of the slope: to the nearest medical centre, else home. No more skiing today.</summary>
        private void LeaveSlopeInjured(IVisitorWorld world, Visitor v, long t)
        {
            v.DayEndedDay = DayOf(t);
            v.Route.Clear();
            if (!WalkToClinic(world, v))
            {
                WalkHome(world, v);
            }
        }

        private bool WalkToClinic(IVisitorWorld world, Visitor v)
        {
            if (!(world is IClinicWorld clinics) || clinics.MedicalCentres == null || clinics.MedicalCentres.Count == 0)
            {
                return false;
            }

            var best = -1;
            var bestD = float.MaxValue;
            var list = clinics.MedicalCentres;
            for (var i = 0; i < list.Count; i++)
            {
                var d = math.distancesq(v.Position, list[i].Position);
                if (d < bestD)
                {
                    bestD = d;
                    best = i;
                }
            }

            v.VenueId = -1;
            v.ClinicId = list[best].Id;
            v.State = VisitorState.Walking;
            v.WalkPurpose = ToClinic;
            v.WalkTarget = list[best].Position;
            v.Node = v.Edge = -1;
            return true;
        }

        // --- the ski patrol's hand-offs ------------------------------------------------------------------------------

        /// <summary>The patroller loaded the injured visitor on the sled.</summary>
        internal void PickUp(Visitor v)
        {
            if (v != null && v.State == VisitorState.Injured)
            {
                v.State = VisitorState.Carried;
            }
        }

        /// <summary>A carried visitor is put down again (the patroller was dismissed): they lie at <paramref name="at"/>.</summary>
        internal void PutDown(Visitor v, float2 at)
        {
            if (v != null && v.State == VisitorState.Carried)
            {
                v.State = VisitorState.Injured;
                v.Position = v.PreviousPosition = at;
            }
        }

        /// <summary>
        /// Visitor <paramref name="v"/> enters medical centre <paramref name="clinicId"/> at <paramref name="at"/>: treated for
        /// 2 h (moderate) or 30 min (minor), not drawn (medical-treatment "Treatment time").
        /// </summary>
        public void Admit(Visitor v, int clinicId, float2 at, long now)
        {
            if (v == null)
            {
                return;
            }

            LeaveCarrier(v);
            LeaveQueue(v);
            v.State = VisitorState.InTreatment;
            v.ClinicId = clinicId;
            v.Position = v.PreviousPosition = at;
            v.Node = v.Edge = -1;
            v.Route.Clear();
            v.TreatmentUntil = now + (v.Injury == InjurySeverity.Moderate ? ModerateTreatmentSeconds : MinorTreatmentSeconds);
        }

        /// <summary>
        /// The valley ambulance or the valley rescue takes the visitor away: they leave the resort today, and their group's
        /// stay ends early (ski-patrol "Valley rescue", "Taking the patient down").
        /// </summary>
        internal void TakeAway(Visitor v, long now)
        {
            if (v == null)
            {
                return;
            }

            v.DayEndedDay = DayOf(now);
            if (_world != null)
            {
                SendHome(_world, v);
            }
            else
            {
                v.State = VisitorState.InAccommodation;
                v.Node = v.Edge = -1;
            }

            EndStayEarly(Registry.FindGroup(v.GroupId), now);
        }

        /// <summary>Ends treatments that are due: the fee is booked, the visitor walks home and skis no more today.</summary>
        private void StepTreatments(IVisitorWorld world, long now)
        {
            List<Visitor> done = null;
            foreach (var v in Registry.All)
            {
                if (v.State == VisitorState.InTreatment && now >= v.TreatmentUntil)
                {
                    (done ??= new List<Visitor>()).Add(v);
                }
            }

            if (done == null)
            {
                return;
            }

            foreach (var v in done)
            {
                var clinic = v.ClinicId;
                var severity = v.Injury == InjurySeverity.Moderate ? InjurySeverity.Moderate : InjurySeverity.Minor;
                var fee = severity == InjurySeverity.Moderate ? TreatmentFees.ModerateTreatmentFeeTaler : TreatmentFees.MinorTreatmentFeeTaler;
                world.Receive(fee, Mogul.Simulation.Economy.Finance.FinanceCategory.OtherIncome); // "Medical care" once the finance panel has it
                v.ClinicId = -1;
                v.DayEndedDay = DayOf(now);
                WalkHome(world, v);
                if (severity == InjurySeverity.Moderate)
                {
                    EndStayEarly(Registry.FindGroup(v.GroupId), now);
                }

                TreatmentFinished?.Invoke(v, clinic, severity, fee, now);
            }
        }

        /// <summary>
        /// A moderate injury ends the group's stay: a stay guest's group leaves the next morning as on a departure day (their
        /// beds are free from then), a day visitor's group leaves today.
        /// </summary>
        private void EndStayEarly(VisitorGroup group, long now)
        {
            if (group == null)
            {
                return;
            }

            group.EndsStayEarly = true;
            var day = DayOf(now);
            foreach (var id in group.Members)
            {
                var m = Registry.Find(id);
                if (m != null)
                {
                    m.DayEndedDay = day;
                }
            }

            if (group.Kind == VisitorKind.DayVisitor)
            {
                group.LeaveAt = double.IsNaN(group.LeaveAt) ? now : Math.Min(group.LeaveAt, now);
                return;
            }

            var nights = (int)(day + 1 - group.StayStartDay);
            if (nights >= group.StayDays)
            {
                return;
            }

            group.StayDays = Math.Max(1, nights);
            foreach (var id in group.Members)
            {
                var m = Registry.Find(id);
                if (m != null)
                {
                    m.StayDays = group.StayDays;
                }
            }
        }

        /// <summary>At lift opening today's injury counts start again at zero.</summary>
        private void OpenInjuryDay()
        {
            MinorInjuriesToday = 0;
            ModerateInjuriesToday = 0;
        }

        /// <summary>The night: a minor injury is healed, a pending one forgotten.</summary>
        private static void HealOvernight(Visitor v)
        {
            if (v.Injury == InjurySeverity.Minor && v.State != VisitorState.InTreatment)
            {
                v.Injury = InjurySeverity.None;
            }

            v.PendingInjury = InjurySeverity.None;
            v.InjuryAt = -1f;
        }

        /// <summary>Treatments go on at night and the patrol finishes its rescues; without a ski patrol, anyone still lying out is put home.</summary>
        private bool KeepOutAtNight(Visitor v) =>
            v.State == VisitorState.InTreatment || (RescueAttached && (v.State == VisitorState.Injured || v.State == VisitorState.Carried));
    }
}
