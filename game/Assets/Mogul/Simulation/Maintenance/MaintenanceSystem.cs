using System;
using System.Collections.Generic;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>
    /// Lift maintenance (game-play-lift-maintenance design §2–§5): wear, breakdowns, closing at Critical and the
    /// mechanics who service and repair lifts. Pure and deterministic; owned by the <see cref="GameSession"/>, which
    /// steps it once per fixed step with the calendar time the step covered.
    /// <para>
    /// Time base: everything here runs in <b>calendar game seconds of the day</b> (08:00–21:00). The design's numbers
    /// are game time (10 game hours of running wear 4% off a Button lift, a T-bar repair takes 75 game minutes,
    /// 1,000 m of snowmobile travel takes 2 game minutes), and by day one 0.1 s step is 6 game seconds. The night
    /// fast-forward (about 66 game minutes per step) counts as no operating time: lifts neither wear nor break down
    /// at night and mechanics pause until 08:00, so nothing jumps or piles up overnight. Wages follow the calendar's
    /// date change through <see cref="IDayClock"/>.
    /// </para>
    /// </summary>
    public sealed partial class MaintenanceSystem
    {
        public const int SecondsPerMinute = 60;

        [Mogul.Simulation.Saving.NotSaved("The owning session, not state.")]
        private readonly GameSession _session;

        public MaintenanceSystem(GameSession session) => _session = session ?? throw new ArgumentNullException(nameof(session));

        /// <summary>The conditions and mechanics of this game.</summary>
        public MaintenanceState State { get; } = new MaintenanceState();

        /// <summary>
        /// Multiplies every lift's wear per game minute (1 by default). The hook for later wear modifiers (weather,
        /// load, research); a rule, not saved.
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("A rule (tuning hook), the same in every game.")]
        public double WearScale { get; set; } = 1.0;

        /// <summary>Multiplies every breakdown chance (1 by default; 0 turns breakdowns off for tests and scenarios). A rule, not saved.</summary>
        [Mogul.Simulation.Saving.NotSaved("A rule (tuning hook), the same in every game.")]
        public double BreakdownScale { get; set; } = 1.0;

        /// <summary>Puts lift <paramref name="liftId"/> at <paramref name="percent"/> (clamped to 0–100) without events: scenarios and tests.</summary>
        public void SetCondition(int liftId, double percent)
        {
            var c = ConditionOf(liftId) ?? throw new ArgumentException("No lift " + liftId, nameof(liftId));
            c.Percent = Math.Max(0.0, Math.Min(LiftCondition.Full, percent));
        }

        /// <summary>Sets when lift <paramref name="liftId"/> was last serviced (calendar game seconds; null: never) without events: scenarios and tests.</summary>
        public void SetLastServiced(int liftId, long? gameSeconds)
        {
            var c = ConditionOf(liftId) ?? throw new ArgumentException("No lift " + liftId, nameof(liftId));
            c.LastServicedAt = gameSeconds;
        }

        /// <summary>The condition of lift <paramref name="liftId"/> (a 100% record for a newly built lift); null for an unknown id.</summary>
        public LiftCondition ConditionOf(int liftId)
        {
            State.Sync(_session.Lifts);
            return State.Find(liftId);
        }

        /// <summary>Every lift's condition in ascending lift id, brought up to date with the built lifts.</summary>
        public IReadOnlyList<LiftCondition> Conditions
        {
            get
            {
                State.Sync(_session.Lifts);
                return State.Conditions;
            }
        }

        /// <summary>
        /// Advances maintenance over one fixed step that took the calendar from <paramref name="fromGameSeconds"/> to
        /// <paramref name="toGameSeconds"/>: runs <see cref="Tick"/> for every whole game minute of daytime passed.
        /// </summary>
        public void Step(long fromGameSeconds, long toGameSeconds)
        {
            State.Sync(_session.Lifts);
            PayWagesForNewDays();
            var operating = GameCalendar.DaytimeSecondsBetween(fromGameSeconds, toGameSeconds);
            if (operating <= 0)
            {
                return;
            }

            AdvanceMechanics(operating);
            State.SecondsIntoMinute += operating;
            while (State.SecondsIntoMinute >= SecondsPerMinute)
            {
                State.SecondsIntoMinute -= SecondsPerMinute;
                Tick();
            }
        }

        /// <summary>
        /// One game minute of lift maintenance (design §2), lifts in ascending id: every lift whose cable moves wears
        /// by its hourly rate / 60 (never below 0%); a stopped lift does not change.
        /// </summary>
        public void Tick()
        {
            State.Sync(_session.Lifts);
            var conditions = State.Conditions;
            for (var i = 0; i < conditions.Count; i++)
            {
                var c = conditions[i];
                if (!c.Lift.IsCableMoving || _session.LiftWorks.HasWorks(c.LiftId))
                {
                    continue; // a lift under works neither wears nor rolls for breakdowns (lift-works spec)
                }

                var before = c.Percent;
                c.Percent = Math.Max(0.0, before - LiftWearTable.WearPerHour(c.Kind) / 60.0 * WearScale * c.Lift.WearFactor * _session.Research.Effects.LiftWearRate);
                if (before >= LiftWearTable.GoodFrom && c.Percent < LiftWearTable.GoodFrom && State.MechanicCount == 0 && !State.NoMechanicsWarned)
                {
                    State.NoMechanicsWarned = true;
                    LiftsNeedMechanics?.Invoke();
                }

                if (c.Status != LiftStatus.Running)
                {
                    continue;
                }

                var band = c.Band;
                if (band == ConditionBand.Critical)
                {
                    c.Status = LiftStatus.ClosedForSafety;
                    c.Lift.Stop();
                    LiftClosedForSafety?.Invoke(c.LiftId);
                    continue;
                }

                if (band != ConditionBand.Critical && RollBreakdown(ref State.BreakdownStream, band, BreakdownScale * _session.Difficulty.BreakdownRate)) // × the game's breakdown rate (lift-condition)
                {
                    c.Status = LiftStatus.BrokenDown;
                    c.Lift.Stop();
                    LiftBrokeDown?.Invoke(c.LiftId);
                    _session.Inspections.NoteBreakdown(c.LiftId);
                    OnLiftBrokeDown(c);
                }
            }

            AfterMinute();
        }

        /// <summary>
        /// Breaks lift <paramref name="liftId"/> down now, as a breakdown roll would (scenarios, tests, debug tools).
        /// False when it is unknown or not running.
        /// </summary>
        public bool BreakDown(int liftId)
        {
            var c = ConditionOf(liftId);
            if (c == null || c.Status != LiftStatus.Running)
            {
                return false;
            }

            c.Status = LiftStatus.BrokenDown;
            c.Lift.Stop();
            LiftBrokeDown?.Invoke(c.LiftId);
            _session.Inspections.NoteBreakdown(c.LiftId);
            OnLiftBrokeDown(c);
            return true;
        }

        /// <summary>
        /// One game minute's breakdown roll for a running lift in <paramref name="band"/>: one draw from
        /// <paramref name="stream"/> against the hourly chance / 60 (× <paramref name="scale"/>).
        /// </summary>
        public static bool RollBreakdown(ref Unity.Mathematics.Random stream, ConditionBand band, double scale = 1.0) =>
            stream.NextFloat() < LiftWearTable.BreakdownChancePerHour(band) / 60.0 * scale;

        /// <summary>Raised with the lift id when a running lift breaks down (it is stopping with its normal smooth stop).</summary>
        public event Action<int> LiftBrokeDown;

        /// <summary>Raised with the lift id when a running lift drops below 25% and closes for safety (smooth stop).</summary>
        public event Action<int> LiftClosedForSafety;

        /// <summary>
        /// Raised the first time a lift turns Worn while no mechanic is employed; not again until mechanics were
        /// employed and then all dismissed (a saved latch).
        /// </summary>
        public event Action LiftsNeedMechanics;

        /// <summary>Hook for the mechanics: a repair just became due.</summary>
        partial void OnLiftBrokeDown(LiftCondition condition);
    }
}
