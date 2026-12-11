using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Economy
{
    /// <summary>The price of one parking lot type (balance file <c>parking.types</c>, game-play-parking-lot-upgrade design D1).</summary>
    public sealed class ParkingTypePrice
    {
        public ParkingTypePrice(long baseTaler, long perSpaceTaler, double runningPerSpacePerHourTaler)
        {
            BaseTaler = baseTaler;
            PerSpaceTaler = perSpaceTaler;
            RunningPerSpacePerHourTaler = runningPerSpacePerHourTaler;
        }

        /// <summary>The fixed part of the build price.</summary>
        public long BaseTaler { get; }

        /// <summary>The build price per car space.</summary>
        public long PerSpaceTaler { get; }

        /// <summary>The snow clearing per space and game hour.</summary>
        public double RunningPerSpacePerHourTaler { get; }

        /// <summary>The build price of a lot with <paramref name="spaces"/> spaces, before rounding.</summary>
        public long BuildTaler(int spaces) => BaseTaler + PerSpaceTaler * spaces;
    }

    /// <summary>One willingness anchor: at <see cref="Lifts"/> built lifts visitors pay up to <see cref="Taler"/> for parking.</summary>
    public readonly struct ParkingWillingnessAnchor
    {
        public ParkingWillingnessAnchor(int lifts, double taler)
        {
            Lifts = lifts;
            Taler = taler;
        }

        public int Lifts { get; }

        public double Taler { get; }
    }

    /// <summary>
    /// The parking numbers of the balance file (section <c>parking</c>, game-play-parking-lot-upgrade design D1, D4, D8):
    /// per lot type its prices, the parking fee default and limits, the willingness anchors and the fee drive-on warning.
    /// </summary>
    public sealed class ParkingBalance
    {
        private readonly Dictionary<string, ParkingTypePrice> _types;

        public ParkingBalance(IDictionary<string, ParkingTypePrice> types, int defaultFeeTaler, int minFeeTaler, int maxFeeTaler,
            IReadOnlyList<ParkingWillingnessAnchor> willingness, int warningThreshold, int warningPeriodDays)
        {
            _types = new Dictionary<string, ParkingTypePrice>(types ?? throw new ArgumentNullException(nameof(types)), StringComparer.Ordinal);
            DefaultFeeTaler = defaultFeeTaler;
            MinFeeTaler = minFeeTaler;
            MaxFeeTaler = maxFeeTaler;
            Willingness = willingness ?? throw new ArgumentNullException(nameof(willingness));
            WarningThreshold = warningThreshold;
            WarningPeriodDays = warningPeriodDays;
        }

        /// <summary>The prices per lot type id.</summary>
        public IReadOnlyDictionary<string, ParkingTypePrice> Types => _types;

        public int DefaultFeeTaler { get; }

        public int MinFeeTaler { get; }

        public int MaxFeeTaler { get; }

        /// <summary>The willingness anchors in file order (rising lifts once valid).</summary>
        public IReadOnlyList<ParkingWillingnessAnchor> Willingness { get; }

        /// <summary>More fee drive-ons than this in one period raise the "Parking too expensive" warning.</summary>
        public int WarningThreshold { get; }

        /// <summary>The warning's period in game days.</summary>
        public int WarningPeriodDays { get; }

        /// <summary>The prices of lot type <paramref name="typeId"/>.</summary>
        public ParkingTypePrice Type(string typeId) =>
            typeId != null && _types.TryGetValue(typeId, out var t) ? t : throw new KeyNotFoundException($"No balance entry for parking lot type '{typeId}'.");

        /// <summary>A fee clamped to the limits and rounded to whole Taler.</summary>
        public int ClampFee(int taler) => Math.Max(MinFeeTaler, Math.Min(MaxFeeTaler, taler));

        /// <summary>
        /// What visitors at tolerance 1 pay for parking at <paramref name="lifts"/> built lifts: piecewise linear through the
        /// anchors, flat before the first and after the last.
        /// </summary>
        public double WillingnessTaler(int lifts)
        {
            if (Willingness.Count == 0)
            {
                return 0;
            }

            if (lifts <= Willingness[0].Lifts)
            {
                return Willingness[0].Taler;
            }

            for (var i = 1; i < Willingness.Count; i++)
            {
                var a = Willingness[i - 1];
                var b = Willingness[i];
                if (lifts <= b.Lifts)
                {
                    var span = b.Lifts - a.Lifts;
                    return span <= 0 ? b.Taler : a.Taler + (b.Taler - a.Taler) * (lifts - a.Lifts) / span;
                }
            }

            return Willingness[Willingness.Count - 1].Taler;
        }

        /// <summary>The balance problems of the parking section (balance-parameters "Parking values in the balance file").</summary>
        public List<string> Problems(string smallTypeId, string largeTypeId, int smallDefaultSpaces, int largeDefaultSpaces)
        {
            var problems = new List<string>();
            for (var i = 1; i < Willingness.Count; i++)
            {
                if (Willingness[i].Lifts <= Willingness[i - 1].Lifts)
                {
                    problems.Add("parking.willingness anchors are not in rising order of lifts.");
                }
                else if (Willingness[i].Taler < Willingness[i - 1].Taler)
                {
                    problems.Add($"parking.willingness falls with more lifts ({Willingness[i - 1].Lifts} lifts Tl {Willingness[i - 1].Taler} to {Willingness[i].Lifts} lifts Tl {Willingness[i].Taler}).");
                }
            }

            if (Willingness.Count == 0)
            {
                problems.Add("parking.willingness needs at least one anchor.");
            }

            if (MinFeeTaler < 0 || MinFeeTaler > MaxFeeTaler || DefaultFeeTaler < MinFeeTaler || DefaultFeeTaler > MaxFeeTaler)
            {
                problems.Add($"parking.fee.default lies outside its limits {MinFeeTaler}–{MaxFeeTaler}.");
            }

            if (WarningThreshold < 0 || WarningPeriodDays < 1)
            {
                problems.Add("parking.tooExpensiveWarning needs a threshold of 0 or more and a period of at least 1 day.");
            }

            if (!_types.TryGetValue(smallTypeId, out var small) || !_types.TryGetValue(largeTypeId, out var large))
            {
                problems.Add($"parking.types needs '{smallTypeId}' and '{largeTypeId}'.");
                return problems;
            }

            if (large.BuildTaler(largeDefaultSpaces) <= small.BuildTaler(smallDefaultSpaces))
            {
                problems.Add("parking lot price order: a default Large parking lot must cost more to build than a default Parking lot.");
            }

            if (large.RunningPerSpacePerHourTaler <= small.RunningPerSpacePerHourTaler)
            {
                problems.Add("parking lot price order: a Large parking lot must cost more to run per space than a Parking lot.");
            }

            return problems;
        }
    }
}
