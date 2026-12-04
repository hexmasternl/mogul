namespace Mogul.Simulation.Maintenance
{
    /// <summary>
    /// One lift's condition and status (design §1), keyed by lift id in <see cref="MaintenanceState"/>. Lifts start at
    /// 100% and Running; <see cref="ClaimedBy"/> is the mechanic who has claimed the lift's job (0: nobody).
    /// </summary>
    public sealed class LiftCondition
    {
        public const double Full = 100.0;

        public LiftCondition(MaintainedLift lift)
        {
            Lift = lift;
            LiftId = lift.Id;
        }

        public int LiftId { get; }

        /// <summary>The lift this record belongs to.</summary>
        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the lift registry by id.")]
        public MaintainedLift Lift { get; }

        public LiftKind Kind => Lift.Kind;

        /// <summary>Condition, 0–100 %.</summary>
        public double Percent { get; internal set; } = Full;

        public LiftStatus Status { get; internal set; } = LiftStatus.Running;

        /// <summary>Id of the mechanic who claimed this lift's job; 0 when unclaimed.</summary>
        public int ClaimedBy { get; internal set; }

        /// <summary>Calendar game seconds of the last completed service or repair; null: never serviced.</summary>
        public long? LastServicedAt { get; internal set; }

        public ConditionBand Band => LiftWearTable.BandOf(Percent);

        /// <summary>A repair is due: the lift broke down.</summary>
        public bool NeedsRepair => Status == LiftStatus.BrokenDown;

        /// <summary>A service is due: closed for safety, or below Good (and not broken down, which is a repair).</summary>
        public bool NeedsService => !NeedsRepair && (Status == LiftStatus.ClosedForSafety || Percent < LiftWearTable.GoodFrom);

        /// <summary>A repair or service is due.</summary>
        public bool NeedsWork => NeedsRepair || NeedsService;
    }
}
