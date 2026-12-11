using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Economy
{
    /// <summary>What one labelled part of a quote pays for (game-play-economy design §3).</summary>
    public enum QuotePartKind
    {
        /// <summary>A lift's two stations.</summary>
        Stations,

        /// <summary>A lift's line, per whole metre.</summary>
        Line,

        /// <summary>A hotel's or apartment's design.</summary>
        Building,

        /// <summary>A terrain edit's earth moved and ground reshaped.</summary>
        Earthworks,

        /// <summary>Trees and rocks removed.</summary>
        Clearing,

        /// <summary>An accommodation option (sauna, pool, ski room, ...).</summary>
        Option,

        /// <summary>A slope's preparation and markers, per whole metre of centre line.</summary>
        Slope,

        /// <summary>A mountain area's land and permit price (game-play-area-unlocks).</summary>
        Land,

        /// <summary>A lift station's levelling: earth moved, ground reshaped and the trees and rocks it clears (lift-station-levelling).</summary>
        TerrainWork,

        /// <summary>Moving a built building: a share of its build value (building-relocation "Move price").</summary>
        Move,
    }

    /// <summary>One labelled part of a <see cref="Quote"/>.</summary>
    public readonly struct QuotePart : IEquatable<QuotePart>
    {
        public QuotePart(QuotePartKind kind, long taler)
            : this(kind, taler, taler)
        {
        }

        /// <summary>A part shown as <paramref name="taler"/>, worked out unrounded as <paramref name="rawTaler"/> (price-rounding).</summary>
        public QuotePart(QuotePartKind kind, long taler, long rawTaler)
        {
            Kind = kind;
            Taler = taler;
            RawTaler = rawTaler;
        }

        public QuotePartKind Kind { get; }

        /// <summary>The amount shown and charged: rounded to the step of the quote's total (price-rounding).</summary>
        public long Taler { get; }

        /// <summary>The amount before rounding.</summary>
        public long RawTaler { get; }

        /// <summary>A part that costs something but rounds to Tl 0: shown as <c>included</c>.</summary>
        public bool IsIncluded => Taler == 0 && RawTaler > 0;

        public bool Equals(QuotePart other) => Kind == other.Kind && Taler == other.Taler;

        public override bool Equals(object obj) => obj is QuotePart other && Equals(other);

        public override int GetHashCode() => ((int)Kind * 397) ^ Taler.GetHashCode();
    }

    /// <summary>
    /// The price of one build preview (build-costs spec): a total in whole Taler and the labelled parts it is made of,
    /// plus the trees and rocks it clears. A tool shows it; the session charges exactly its total on confirm.
    /// </summary>
    public sealed class Quote : IEquatable<Quote>
    {
        public static readonly Quote Free = new Quote(Array.Empty<QuotePart>(), 0, 0);

        public Quote(IReadOnlyList<QuotePart> parts, int trees, int rocks)
        {
            Parts = parts ?? throw new ArgumentNullException(nameof(parts));
            Trees = trees;
            Rocks = rocks;
            long total = 0;
            long raw = 0;
            foreach (var part in parts)
            {
                total += part.Taler;
                raw += part.RawTaler;
            }

            TotalTaler = total;
            RawTotalTaler = raw;
        }

        /// <summary>The price shown and charged: the rounded total (price-rounding), the sum of the parts.</summary>
        public long TotalTaler { get; }

        /// <summary>The unrounded sum of the parts (tests and diagnostics).</summary>
        public long RawTotalTaler { get; }

        public IReadOnlyList<QuotePart> Parts { get; }

        /// <summary>Trees the build removes (priced in the clearing part).</summary>
        public int Trees { get; }

        /// <summary>Boulders and rock outcrops the build removes (priced in the clearing part).</summary>
        public int Rocks { get; }

        /// <summary>The unrounded amount of one part, 0 when the quote has none of that kind.</summary>
        public long RawPartTaler(QuotePartKind kind)
        {
            long sum = 0;
            foreach (var part in Parts)
            {
                if (part.Kind == kind)
                {
                    sum += part.RawTaler;
                }
            }

            return sum;
        }

        /// <summary>The amount of one part, 0 when the quote has none of that kind.</summary>
        public long PartTaler(QuotePartKind kind)
        {
            long sum = 0;
            foreach (var part in Parts)
            {
                if (part.Kind == kind)
                {
                    sum += part.Taler;
                }
            }

            return sum;
        }

        public bool Equals(Quote other)
        {
            if (other is null || other.TotalTaler != TotalTaler || other.Parts.Count != Parts.Count || other.Trees != Trees || other.Rocks != Rocks)
            {
                return false;
            }

            for (var i = 0; i < Parts.Count; i++)
            {
                if (!Parts[i].Equals(other.Parts[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj) => obj is Quote other && Equals(other);

        public override int GetHashCode() => TotalTaler.GetHashCode();

        public override string ToString() => $"Tl {TotalTaler} ({string.Join(", ", Parts)})";
    }
}
