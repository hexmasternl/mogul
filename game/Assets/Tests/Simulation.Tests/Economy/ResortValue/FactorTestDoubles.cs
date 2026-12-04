using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>Fixed inputs for the factor providers (game-resort-value tasks 3–4).</summary>
    internal sealed class FixedLifts : ILiftSupplySource
    {
        public float Pph;
        public float Comfort;

        public FixedLifts(float pph, float comfort)
        {
            Pph = pph;
            Comfort = comfort;
        }

        public LiftSupply Supply(ResortValueTuning tuning) => new LiftSupply(Pph, Pph > 0f ? Comfort : 0f, Pph > 0f ? 1 : 0);
    }

    internal sealed class FixedBeds : IBedSource
    {
        public int Regular;
        public int Luxurious;

        public FixedBeds(int regular, int luxurious)
        {
            Regular = regular;
            Luxurious = luxurious;
        }

        public BedSupply Beds() => new BedSupply(Regular, Luxurious);
    }

    internal sealed class FixedPistes : IPisteSource
    {
        public readonly List<PisteInfo> List = new List<PisteInfo>();

        public FixedPistes(params PisteInfo[] pistes) => List.AddRange(pistes);

        public IReadOnlyList<PisteInfo> Pistes => List;
    }

    internal sealed class FixedSeats : ISeatSource
    {
        private readonly SeatSupply _seats;

        public FixedSeats(int seats, int mountain) => _seats = new SeatSupply(seats, mountain);

        public SeatSupply Seats() => _seats;
    }

    internal sealed class FixedServices : IServiceSource
    {
        public ServiceChecklist List;

        public FixedServices(ServiceChecklist list) => List = list;

        public ServiceChecklist Checklist() => List;
    }

    internal sealed class FixedPrice : IPassPriceSource
    {
        public FixedPrice(int price) => DayPassPrice = price;

        public int DayPassPrice { get; set; }
    }

    internal static class Factors
    {
        public static readonly ResortValueTuning Tuning = ResortValueTuning.CreateDefault();
        public static readonly SegmentTable Table = new SegmentTable(Tuning);

        /// <summary>The first segment with this skill and budget.</summary>
        public static VisitorSegment Segment(SkillProfile skill, VisitorBudget budget = VisitorBudget.Standard)
        {
            foreach (var s in Table.Segments)
            {
                if (s.Skill == skill && (s.IsFreerider || s.Budget == budget))
                {
                    return s;
                }
            }

            throw new System.ArgumentException(skill + " " + budget);
        }

        public static float Score(IResortFactorProvider provider, float peakDemand, VisitorSegment segment)
        {
            provider.Prepare(new FactorContext(Tuning, peakDemand));
            return provider.Score(segment);
        }
    }
}
